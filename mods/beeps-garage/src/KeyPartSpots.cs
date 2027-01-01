using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Population;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

enum SpotStage : byte { Never, Present, Missing }

/// <summary>One placement of a ruin with a key part: how many were laid there, and since what game hour the last is gone.</summary>
readonly record struct SpotState(SpotStage Stage, int Generation, double Since);

/// <summary>
/// What one look at a loaded ruin saw: every stock container registered, one of them open in a seat, the last part laid there in one of them.
/// </summary>
readonly record struct SpotLook(bool Registered, bool Open, bool Found);

/// <summary>The parts that are only found in ruins: never made, sold or listed.</summary>
static class KeyParts
{
    /// <summary>Which ruins (TOWN records, every placement of each) hold which part: one part a placement.</summary>
    public static readonly (string Town, string Part)[] Table =
    [
        ("95726-rebirth.mod", Parts.AncientEngine.Id),     // Tower of Abuse
        ("1533507-rebirth.mod", Parts.HoverUnit.Id),       // Ashland Dome IV
    ];

    /// <summary>Whether an item is one of them, whole or damaged.</summary>
    public static bool Is(string item) => Parts.Key.Any(part => item == part.Id || item == Parts.BrokenId(part));

    /// <summary>
    /// What a look at a loaded ruin makes of its spot, and whether a part is to be laid there now; the state after laying it is
    /// <see cref="Laid"/>, and stays as it is while it can't be. A part once taken is missing for good: putting it back changes nothing.
    /// </summary>
    public static (SpotState Next, bool Lay) Step(SpotState spot, SpotLook look, double now, double returnHours)
    {
        // A container that isn't there yet, or one somebody is going through, says nothing.
        if (!look.Registered || look.Open) return (spot, false);

        return spot.Stage switch
        {
            SpotStage.Never => (spot, true),
            SpotStage.Present when !look.Found => (spot with { Stage = SpotStage.Missing, Since = now }, false),
            SpotStage.Missing => (spot, now - spot.Since >= returnHours),
            _ => (spot, false),
        };
    }

    public static SpotState Laid(SpotState spot) => new(SpotStage.Present, spot.Generation + 1, 0);
}

/// <summary>
/// Keeps one key part in each ruin of <see cref="KeyParts.Table"/>, in single player and on a server, whatever was looted there before: a look at
/// one placement every <see cref="LookTicks"/> ticks, while its residents are loaded. The part lies in one of the ruin's own stock containers.
/// </summary>
sealed class KeyPartSystem(ModContext context, WorldSettings settings) : ITickSystem, IModSaveData, IStateHashed
{
    const int LookTicks = 60;
    const byte Format = 1;

    /// <summary>One placement: its site in this world, the key its state is kept under and its part.</summary>
    internal readonly record struct Spot(int Site, string Key, string Part);

    /// <summary>By key, only of spots that were laid once: a key no placement has now is kept and ignored.</summary>
    readonly SortedDictionary<string, SpotState> _states = new(StringComparer.Ordinal);

    Spot[]? _spots;
    readonly HashSet<string> _told = new(StringComparer.Ordinal);
    bool _failed;

    /// <summary>For the test probe: every placement and its state.</summary>
    internal IEnumerable<(Spot Spot, SpotState State)> Spots => (_spots ?? []).Select(s => (s, _states.GetValueOrDefault(s.Key)));

    public void SlowWorld(World world)
    {
        if (world.Tick % LookTicks != 0 || world.SystemOf<PopulationSystem>() is not { } population) return;

        try
        {
            var spots = _spots ??= Find(population);
            if (spots.Length > 0) Look(world, population, spots[(int)(world.Tick / LookTicks % spots.Length)]);
        }
        catch (Exception e)
        {
            if (!_failed) context.LogError($"a ruin's key part could not be looked after: {e}");
            _failed = true;
        }
    }

    /// <summary>Every placement of the table's ruins whose part this game has.</summary>
    Spot[] Find(PopulationSystem population)
    {
        var data = population.Data;
        var spots = new List<Spot>();
        var seen = data.Sites.GroupBy(s => s.InstanceId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        foreach (var (town, part) in KeyParts.Table)
        {
            if (data.Db.Find(part) is null)
            {
                context.Log($"{part} is not in the game data: the ruin {town} gets no part.");
                continue;
            }

            // The placement's own record, not what a world state made of the town.
            foreach (var site in data.Sites.Where(s => s.Record.Id == town))
            {
                // The level data's instance id where it names the placement alone, else the record and the place.
                string key = site.InstanceId.Length > 0 && seen[site.InstanceId] == 1
                    ? site.InstanceId
                    : FormattableString.Invariant($"{town}@{MathF.Round(site.Position.X / 1000)},{MathF.Round(site.Position.Z / 1000)}");
                spots.Add(new(site.Index, key, part));
            }
        }

        return [.. spots];
    }

    void Look(World world, PopulationSystem population, Spot spot)
    {
        if (population.StatusOf(spot.Site) != SiteStatus.Loaded) return;

        var fixtures = population.Data.Sites[spot.Site].Buildings.SelectMany(b => b.Fixtures).Where(f => f.HoldsShopStock)
            .Select(f => f.Id).Order(StringComparer.Ordinal).ToArray();
        var boxes = fixtures.Select(world.Fixtures.Find).ToArray();
        var state = _states.GetValueOrDefault(spot.Key);
        string tag = Tag(spot.Key, state.Generation);
        var look = new SpotLook(
            fixtures.Length > 0 && boxes.All(b => b is not null),
            world.Players.Seats.Any(s => fixtures.Any(f => s.OpenContainer == f || s.OpeningContainer == f)),
            boxes.Any(b => b?.Contents?.Items.Any(i => i.TagOf(context.Id) == tag) == true));

        var (next, lay) = KeyParts.Step(state, look, world.GameHours, settings.KeyPartDays * 24.0);
        if (lay && Lay(world, population, spot, boxes!, state.Generation + 1)) next = KeyParts.Laid(state);
        if (next != state) _states[spot.Key] = next;
    }

    /// <summary>
    /// A new part into one of the ruin's containers that takes it, locked again where it has a lock; false when none does now.
    /// </summary>
    bool Lay(World world, PopulationSystem population, Spot spot, Fixture?[] all, int generation)
    {
        var boxes = all.Where(b => b is { Contents: not null } && world.Players.Of(b.Owner) is null).ToArray();
        if (boxes.Length == 0 || population.Data.Items.Create(spot.Part, 1) is not { } item)
        {
            Once(spot.Key, $"no container of the ruin {spot.Key} can take {spot.Part}.");
            return false;
        }

        item.Unique = true;    // a ruin's restocking spares it
        item.SetTag(context.Id, Tag(spot.Key, generation));
        int start = (int)(Rng.StableHash($"{spot.Key}:{generation}") % (ulong)boxes.Length);
        for (int k = 0; k < boxes.Length; k++)
        {
            var box = boxes[(start + k) % boxes.Length]!;
            if (!ContainerAccess.Takes(population.Data.Db, box, item) || !box.Contents!.AddTo("main", item)) continue;

            if (box.Lock is { } held) held.Locked = true;
            world.Fixtures.Touch(box);
            context.Log($"{spot.Part} {generation} laid in the ruin {spot.Key}, container {box.Id}.");
            return true;
        }

        Once(spot.Key, $"no container of the ruin {spot.Key} has room for {spot.Part}.");
        return false;
    }

    static string Tag(string key, int generation) => $"spot:{key}:{generation}";

    void Once(string key, string line)
    {
        if (_told.Add(key)) context.Log(line);
    }

    public void Write(Stream stream)
    {
        if (_states.Count == 0) return;

        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(Format);
        writer.Write(_states.Count);
        foreach (var (key, state) in _states)
        {
            writer.Write(key);
            writer.Write((byte)state.Stage);
            writer.Write(state.Generation);
            writer.Write(state.Since);
        }
    }

    public void Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        _states.Clear();
        try
        {
            if (reader.ReadByte() != Format) return;

            for (int n = reader.ReadInt32(); n > 0; n--)
            {
                string key = reader.ReadString();
                _states[key] = new((SpotStage)reader.ReadByte(), reader.ReadInt32(), reader.ReadDouble());
            }
        }
        catch (EndOfStreamException) { }
    }

    public void Hash(ref StateHasher hasher)
    {
        if (_states.Count == 0) return;

        hasher.Add(_states.Count);
        foreach (var (key, state) in _states)
        {
            hasher.Add(Rng.StableHash(key));
            hasher.Add((int)state.Stage);
            hasher.Add(state.Generation);
            hasher.Add(BitConverter.DoubleToInt64Bits(state.Since));
        }
    }
}
