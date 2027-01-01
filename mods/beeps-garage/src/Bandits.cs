using System.Numerics;
using Meitou.Content;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.World;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carriers;
using Meitou.Simulation.Navigation;
using Meitou.Simulation.Population;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

enum RaidStage : byte
{
    /// <summary>The thieves gave up: this vehicle is left alone till <see cref="Raid.Hours"/>.</summary>
    GivenUp,
    /// <summary>One of them walks up to it and takes it.</summary>
    Coming,
    /// <summary>Theirs, still where they took it.</summary>
    Away,
    /// <summary>At the lair, where its parts come out.</summary>
    AtLair,
}

/// <summary>
/// What thieves are doing with one vehicle: their faction (string id), the one who takes it (lasting id), the lair, the ticks since he set out
/// and those he has been at it (at the lair: those it has lain still there with its ground loaded), the game hour they gave up till or took it
/// at, and the way to the lair. Once moved: where it was taken from, the spots tried, and whether it has been left for good.
/// </summary>
sealed record Raid(RaidStage Stage, string Thief, ulong Bandit, Vector2 Lair, int Ticks, int Working, double Hours, float Distance)
{
    public Vector2 From { get; init; }
    public int Tries { get; init; }
    public bool Settled { get; init; }
}

/// <summary>
/// Bandits of the world taking what is left unguarded, on a server: one of a bandit squad nearby walks up to a player clan's vehicle, takes it
/// as a player would, and later, with nobody looking, it stands at their lair and loses its parts. Nobody drives it, and nobody is spawned.
/// </summary>
sealed class BanditSystem(ModContext context, WorldSettings settings) : ITickSystem, IModSaveData, IStateHashed
{
    const int LookTicks = 30;
    /// <summary>Of every this many looks, one at each vehicle for a new theft and one for a part to take out.</summary>
    const int Slow = 10;
    const byte Format = 2;

    /// <summary>The bandit factions that steal, by their records' names.</summary>
    static readonly string[] Thieves =
        ["Dust Bandits", "Starving Bandits", "Black Dragon Ninjas", "Red Sabres", "Band of Bones", "Sand Ninjas", "Reavers"];

    /// <summary>How near one must be to set out (60 m), and to work at it (3 m past its body), in units.</summary>
    const float Notice = 600, Reach = 30;
    /// <summary>The seconds to take one that needs no breaking in, and the most one keeps trying.</summary>
    const float TakeSeconds = 20, GiveUpSeconds = 90;
    /// <summary>The game hours a vehicle they gave up on is left alone.</summary>
    const float LeftAlone = 2;
    /// <summary>A player's character this near watches it (150 m).</summary>
    const float Watched = 1500;
    /// <summary>The spots tried at a lair for one vehicle before it goes back to where it was taken.</summary>
    const int LairSpots = 4;
    /// <summary>How long it must lie still on loaded ground before it is looked at (seconds), and the speed that counts as still.</summary>
    const float LookAfter = 10, Still = 5;
    /// <summary>Nobody of a player's within this (60 m) sees it moved again.</summary>
    const float Seen = 600;
    /// <summary>
    /// A badly lying vehicle: its lean (degrees); how far over or under the terrain its middle is; how far past its body the ground round it is
    /// asked for, how far off the terrain that may be, and how many of 8 points may be shut.
    /// </summary>
    const float Tipped = 30, Above = 30, Below = 10, Round = 15, Step = 15;
    const int Shut = 3;
    /// <summary>Buildings this far from a lair are kept clear of (500 m), and the reach taken for one when the game's files can't be asked.</summary>
    const float Neighbours = 5000, UnknownReach = 300;

    const string Breaking = "Breaking in", Taking = "Taking the cart";

    readonly SortedDictionary<int, Raid> _raids = [];
    bool _failed, _unsized;
    BuildingFootprints? _footprints;

    /// <summary>For the test probe.</summary>
    internal IReadOnlyDictionary<int, Raid> Raids => _raids;

    public static bool OnTheList(string? faction) => faction is not null && Thieves.Contains(faction, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Whether thieves who stand like this to a clan steal from it: anything below neutral, not only an enemy. Dust and Starving Bandits stand at
    /// -10 to a new clan, which is no enmity (-30), and hold its people up on the road all the same.
    /// </summary>
    public static bool Dislikes(float relation) => relation < 0;

    public void Removed(World world, VehicleId vehicle) => Drop(world, vehicle.Value);

    /// <summary>Forgets a vehicle's raid, whoever was at it let go of first.</summary>
    void Drop(World world, int vehicle)
    {
        if (_raids.Remove(vehicle, out var raid) && raid.Stage == RaidStage.Coming) Let(world, raid);
    }

    void Let(World world, Raid raid)
    {
        if (world.Characters.TryResolveNext(world.LastingIds.Find(new LastingId(raid.Bandit)), out int slot) && world.Characters.Cold(slot) is { } cold)
            Clear(cold);
    }

    public void SlowWorld(World world)
    {
        if (world.Settings.Server is null || world.Tick % LookTicks != 0) return;
        if (_raids.Count == 0 && !settings.BanditsSteal) return;

        try { Look(world); }
        catch (Exception e)
        {
            if (!_failed) context.LogError($"the bandits' thefts could not be carried on: {e}");
            _failed = true;
        }
    }

    void Look(World world)
    {
        if (world.SystemOf<VehicleSystem>() is not { } vehicles || world.SystemOf<PopulationSystem>() is not { Data.Relations: { } relations } population)
            return;

        var there = People.Vehicles(world, vehicles);
        foreach (var id in _raids.Keys.Where(id => !there.ContainsKey(id)).ToArray()) Drop(world, id);

        long look = world.Tick / LookTicks;
        List<Person>? people = null;
        foreach (var (id, v) in there.OrderBy(v => v.Key))
        {
            bool turn = (look + id) % Slow == 0;
            if (!_raids.TryGetValue(id, out var raid))
            {
                if (turn && settings.BanditsSteal && Open(world, v)) Start(world, population, v);
                continue;
            }

            switch (raid.Stage)
            {
                case RaidStage.GivenUp:
                    if (world.GameHours >= raid.Hours) _raids.Remove(id);
                    break;
                case RaidStage.Coming:
                    Come(world, vehicles, relations, v, raid);
                    break;
                default:
                    // Taken back, or the thieves' hold of it ended some other way.
                    if (vehicles.HolderOf(world, v.Id) != relations.IndexOf(raid.Thief))
                    {
                        _raids.Remove(id);
                        break;
                    }

                    people ??= People.Standing(world);
                    if (raid.Stage == RaidStage.Away) Move(world, vehicles, population.Data, people, v, raid);
                    else
                    {
                        if (!raid.Settled) Settle(world, vehicles, population.Data, people, v, raid);
                        if (turn && !Near(people, People.Ground(v.Position))) Strip(world, vehicles, v);
                    }

                    break;
            }
        }
    }

    /// <summary>Whether thieves may have <paramref name="v"/>: a player clan's, whole, standing, with nobody looking after it.</summary>
    bool Open(World world, VehicleSnapshot v) =>
        !v.Destroyed && MathF.Abs(v.Speed) < 1 && world.Players.Of(v.Owner) is { Dissolved: false }
        && (v.Theft & (VehicleTheft.Unguarded | VehicleTheft.Safe)) == VehicleTheft.Unguarded
        && v.Riders.All(r => r.IsNone);

    /// <summary>The nearest of a bandit squad that will have it and has somewhere to take it sets out.</summary>
    void Start(World world, PopulationSystem population, VehicleSnapshot v)
    {
        var data = population.Data;
        var relations = data.Relations!;
        var table = world.Characters;
        var at = People.Ground(v.Position);
        var near = new List<(float Away, int Slot)>();
        for (int slot = 0; slot < table.HighWater; slot++)
        {
            if (!table.Next[slot].Alive || table.Cold(slot) is not { IsPlayer: false } cold || cold.SquadId < 0) continue;

            float away = Vector2.DistanceSquared(People.Ground(table.Next[slot].Position), at);
            if (away > Notice * Notice || !Fit(cold) || cold.ModHold is not null || CharacterFacts.Animal(cold) || !OnTheList(relations.FactionOf(cold.Faction)?.Name)
                || !Dislikes(relations.Get(cold.Faction, v.Owner))) continue;

            near.Add((away, slot));
        }

        foreach (var (_, slot) in near.OrderBy(n => n.Away).ThenBy(n => n.Slot))
        {
            int thief = table.Cold(slot)!.Faction;
            // Somewhere to take it, before anybody sets out.
            if (Lairs.Choose(Places(data), at, thief) is not { } lair) continue;

            var bandit = table.IdOf(slot);
            ulong lasting = world.LastingIds.GetOrGive(bandit).Value;
            if (_raids.Values.Any(r => r.Stage == RaidStage.Coming && r.Bandit == lasting) || !Walk(world, bandit, v)) continue;

            _raids[v.Id.Value] = new(RaidStage.Coming, relations.FactionOf(thief)!.Id, lasting, lair.At, 0, 0, 0, Vector2.Distance(at, lair.At));
            return;
        }
    }

    static IEnumerable<Lairs.Place> Places(PopulationData data) => data.Sites.Select(s =>
        new Lairs.Place(s.Index, People.Ground(s.Position), data.FactionOfSite(s.Index), s.Town.Type == TownType.Ruins));

    static bool Fit(CharacterCold cold) =>
        !CharacterFacts.Down(cold) && !cold.InCombat && !cold.IsImprisoned && cold.CarriedBy.IsNone && cold.Medical is not { Dead: true };

    /// <summary>Orders him to the vehicle's side nearest him.</summary>
    static bool Walk(World world, CharacterId bandit, VehicleSnapshot v)
    {
        if (!world.Characters.TryResolveNext(bandit, out int slot)) return false;

        var from = world.Characters.Next[slot].Position;
        var side = new Vector2(from.X - v.Position.X, from.Z - v.Position.Z);
        side = side.LengthSquared() > 1 ? Vector2.Normalize(side) * (v.Definition.Radius + 5) : Vector2.Zero;
        var point = new Vector3(v.Position.X + side.X, from.Y, v.Position.Z + side.Y);
        return world.GiveOrder(bandit, TaskType.MoveCusOrdered, point: point).Verdict == Meitou.Simulation.Player.OrderVerdict.Run;
    }

    void Come(World world, VehicleSystem vehicles, FactionRelations relations, VehicleSnapshot v, Raid raid)
    {
        int id = v.Id.Value;
        var bandit = world.LastingIds.Find(new LastingId(raid.Bandit));
        if (!world.Characters.TryResolveNext(bandit, out int slot) || world.Characters.Cold(slot) is not { } cold || !world.Characters.Next[slot].Alive
            || !Fit(cold) || !Open(world, v) || cold.ModHold is { } other && other.By.Owner != context.Carrier(0).Owner)
        {
            Drop(world, id);
            return;
        }

        raid = raid with { Ticks = raid.Ticks + LookTicks };
        if (raid.Ticks * world.TickSeconds > GiveUpSeconds)
        {
            Clear(cold);
            _raids[id] = raid with { Stage = RaidStage.GivenUp, Hours = world.GameHours + LeftAlone, Working = 0 };
            return;
        }

        float away = Vector2.Distance(People.Ground(world.Characters.Next[slot].Position), People.Ground(v.Position));
        if (away > v.Definition.Radius + Reach)
        {
            Clear(cold);
            _raids[id] = raid with { Working = 0 };
            // His own mind or a failed walk may have dropped the order.
            if (cold.Running?.Row != TaskType.MoveCusOrdered) Walk(world, bandit, v);
            return;
        }

        // There: held where he stands while he is at it, or he is off after his squad leader as soon as his walk ends.
        cold.ModHold ??= new CharacterHold(context.Carrier(id));

        var d = v.Definition;
        float breaking = d.BreakInSeconds ?? (d.Power.Source == PowerSource.Engine ? 30 : 0);
        float needed = breaking > 0 ? breaking : TakeSeconds;
        raid = raid with { Working = raid.Working + LookTicks };
        float done = raid.Working * world.TickSeconds / needed;
        if (done < 1)
        {
            cold.ModTaskBar = new TaskBar(context.Tr(breaking > 0 ? Breaking : Taking), done);
            _raids[id] = raid;
            return;
        }

        Clear(cold);
        // The framework tells the owners.
        if (vehicles.Take(world, v.Id, relations.IndexOf(raid.Thief), bandit))
            _raids[id] = raid with { Stage = RaidStage.Away, Hours = world.GameHours, Working = 0 };
        else _raids.Remove(id);
    }

    /// <summary>Takes off our own bar and hold, and nobody else's.</summary>
    void Clear(CharacterCold cold)
    {
        if (cold.ModHold?.By.Owner == context.Carrier(0).Owner) cold.ModHold = null;
        if (cold.ModTaskBar?.Text is { } text && (text == context.Tr(Breaking) || text == context.Tr(Taking))) cold.ModTaskBar = null;
    }

    static bool Near(List<Person> people, Vector2 at, float within = Watched) =>
        people.Exists(p => Vector2.DistanceSquared(p.At, at) <= within * within);

    /// <summary>Once the way has passed with nobody looking, the vehicle stands at the lair.</summary>
    void Move(World world, VehicleSystem vehicles, PopulationData data, List<Person> people, VehicleSnapshot v, Raid raid)
    {
        int id = v.Id.Value;
        var bandit = world.LastingIds.Find(new LastingId(raid.Bandit));
        // One out of the world with his zone is on his way for all anybody knows.
        var cold = world.Characters.TryResolveNext(bandit, out int slot) ? world.Characters.Cold(slot) : null;
        bool dead = cold is not null && (!world.Characters.Next[slot].Alive || cold.Medical is { Dead: true });
        if (dead)
        {
            _raids.Remove(id);
            return;
        }

        if (!Lairs.MayMove(world.GameHours, raid.Hours, raid.Distance, Near(people, People.Ground(v.Position)) || Near(people, raid.Lair))) return;

        // Down when it was time to go: it stays where it is.
        if (cold is not null && CharacterFacts.Down(cold))
        {
            _raids.Remove(id);
            return;
        }

        // The buildings there are not built yet, so the spot is chosen from where the level has them and from the terrain.
        var from = People.Ground(v.Position);
        var spots = Spots(world, data, id, v.Definition.Size, raid, from);
        if (spots.Count == 0)
        {
            context.Log($"vehicle {id}: no open ground at the lair, so the thieves keep it where they took it");
            _raids[id] = raid with { Stage = RaidStage.AtLair, Settled = true };
            return;
        }

        for (int i = 0; i < spots.Count; i++)
        {
            if (!Put(world, vehicles, v.Id, spots[i], raid.Lair)) continue;

            _raids[id] = raid with { Stage = RaidStage.AtLair, From = from, Tries = i + 1, Working = 0 };
            return;
        }
    }

    /// <summary>
    /// Once the ground there is built and it has come to rest, a look at how it lies: badly, and with nobody there to see, it goes to the next
    /// spot, and with no spot left back to where it was taken.
    /// </summary>
    void Settle(World world, VehicleSystem vehicles, PopulationData data, List<Person> people, VehicleSnapshot v, Raid raid)
    {
        int id = v.Id.Value;
        var at = People.Ground(v.Position);
        if (world.Walkability.AwaitsMesh(at.X, at.Y) || MathF.Abs(v.Speed) >= Still)
        {
            if (raid.Working != 0) _raids[id] = raid with { Working = 0 };
            return;
        }

        if (raid.Working * world.TickSeconds < LookAfter)
        {
            _raids[id] = raid with { Working = raid.Working + LookTicks };
            return;
        }

        if (Wrong(world.Walkability, v) is not { } wrong)
        {
            _raids[id] = raid with { Settled = true, Working = 0 };
            return;
        }

        if (Near(people, at, Seen)) return;

        if (raid.Tries < LairSpots)
        {
            var spots = Spots(world, data, id, v.Definition.Size, raid, raid.From);
            for (int i = raid.Tries; i < spots.Count; i++)
            {
                if (!Put(world, vehicles, v.Id, spots[i], raid.Lair)) continue;

                context.Log($"vehicle {id} lay {wrong} at the lair: moved again, to spot {i + 1}");
                _raids[id] = raid with { Tries = i + 1, Working = 0 };
                return;
            }
        }

        if (!Put(world, vehicles, v.Id, raid.From, raid.Lair)) return;

        context.Log($"vehicle {id} lay {wrong} at the lair, with no spot left: back where it was taken");
        _raids[id] = raid with { Settled = true, Working = 0 };
    }

    /// <summary>Puts it there, its nose away from the lair: the way it is driven off. False when the framework won't.</summary>
    static bool Put(World world, VehicleSystem vehicles, VehicleId id, Vector2 at, Vector2 lair) =>
        vehicles.MoveTo(world, id, new Vector3(at.X, world.Walkability.TerrainHeight(at.X, at.Y), at.Y),
            MathF.Atan2(at.X - lair.X, at.Y - lair.Y));

    /// <summary>What is wrong with how it lies, on ground that is built; null: nothing.</summary>
    static string? Wrong(IWalkability ground, VehicleSnapshot v)
    {
        if (Vector3.Transform(Vector3.UnitY, v.Rotation).Y < MathF.Cos(Tipped * MathF.PI / 180)) return "tipped over";

        var at = v.Position;
        float under = ground.TerrainHeight(at.X, at.Z);
        if (at.Y - under > Above || under - at.Y > Below) return "off the ground";

        int shut = 0;
        float reach = v.Definition.Radius + Round;
        for (int k = 0; k < 8; k++)
        {
            var (sin, cos) = MathF.SinCos(k * MathF.Tau / 8);
            float x = at.X + cos * reach, z = at.Z + sin * reach, terrain = ground.TerrainHeight(x, z);
            if (!ground.TryStand(x, z, terrain, out float y) || MathF.Abs(y - terrain) > Step) shut++;
        }

        return shut >= Shut ? "against something" : null;
    }

    /// <summary>The spots at a raid's lair for a vehicle, the same each time they are asked for (<see cref="Lairs.Spots"/>).</summary>
    internal List<Vector2> Spots(World world, PopulationData data, int vehicle, Vector3 size, Raid raid, Vector2 from)
    {
        List<Lairs.Block> place = [], blocks = [];
        foreach (var site in data.Sites)
        {
            float away = Vector2.Distance(People.Ground(site.Position), raid.Lair);
            if (away > Neighbours) continue;

            foreach (var building in site.Buildings)
            {
                var all = building.LayoutBuildings.Where(l => l.Outdoors).Select(l => (l.RecordId, l.Position))
                    .Prepend((RecordId: building.BuildingId, building.Position));
                foreach (var (record, position) in all)
                {
                    var block = new Lairs.Block(People.Ground(position), SizeOf(record));
                    blocks.Add(block);
                    // The lair is a site's own position.
                    if (away < 50) place.Add(block);
                }
            }
        }

        ulong roll = Rng.Hash(world.Seed, (ulong)vehicle, context.RngPurpose, (ulong)(raid.Hours * 100));
        return Lairs.Spots(raid.Lair, place, blocks, world.Walkability.TerrainHeight, WorldWater.Height, size.X, size.Z, from,
            Rng.Float(roll), Rng.Float(Rng.Mix(roll)), LairSpots);
    }

    /// <summary>
    /// How far a BUILDING's collision reaches from its position on the ground, by the game's own files (Meitou's footprints); 0 for one without.
    /// </summary>
    float SizeOf(string record)
    {
        try
        {
            if (_footprints is null && !_unsized && context.KenshiDataDir is { } folder)
                _footprints = new(GameInstall.Open(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(folder))!), context.Data, null);
            if (_footprints is { } footprints)
                return footprints.Wait(record) is { } footprint ? footprint.Hull.Select(p => p.Length()).DefaultIfEmpty().Max() : 0;
        }
        catch (Exception e)
        {
            context.LogError($"the buildings' sizes can't be read, so they are guessed: {e.Message}");
            _footprints = null;
        }

        _unsized = true;
        return UnknownReach;
    }

    /// <summary>
    /// A part out, when the framework's hours allow one: to be sold. A key part can't be: it is left lying by the vehicle.
    /// </summary>
    void Strip(World world, VehicleSystem vehicles, VehicleSnapshot v)
    {
        if (vehicles.Strip(world, v.Id) is not { } part) return;

        if (KeyParts.Is(part.Record))
        {
            part.Unique = true;
            var beside = v.Position + new Vector3(v.Definition.Radius + 5, 0, 0);
            beside.Y = world.Walkability.GroundHeight(beside.X, beside.Z, v.Position.Y);
            // Placed, not dropped: a dropped item on a server is cleared away after a day.
            world.GroundItems.Place(part, beside, 0, null, -1);
        }
        else world.SystemOf<SoldPartSystem>()?.Pool.Add(part.Record);
    }

    public void Write(Stream stream)
    {
        if (_raids.Count == 0) return;

        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(Format);
        writer.Write(_raids.Count);
        foreach (var (id, raid) in _raids)
        {
            writer.Write(id);
            writer.Write((byte)raid.Stage);
            writer.Write(raid.Thief);
            writer.Write(raid.Bandit);
            writer.Write(raid.Lair.X);
            writer.Write(raid.Lair.Y);
            writer.Write(raid.Ticks);
            writer.Write(raid.Working);
            writer.Write(raid.Hours);
            writer.Write(raid.Distance);
            writer.Write(raid.From.X);
            writer.Write(raid.From.Y);
            writer.Write(raid.Tries);
            writer.Write(raid.Settled);
        }
    }

    public void Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        _raids.Clear();
        try
        {
            if (reader.ReadByte() != Format) return;

            for (int n = reader.ReadInt32(); n > 0; n--)
            {
                int id = reader.ReadInt32();
                _raids[id] = new((RaidStage)reader.ReadByte(), reader.ReadString(), reader.ReadUInt64(), new(reader.ReadSingle(), reader.ReadSingle()),
                    reader.ReadInt32(), reader.ReadInt32(), reader.ReadDouble(), reader.ReadSingle())
                {
                    From = new(reader.ReadSingle(), reader.ReadSingle()), Tries = reader.ReadInt32(), Settled = reader.ReadBoolean(),
                };
            }
        }
        catch (EndOfStreamException) { }
    }

    public void Hash(ref StateHasher hasher)
    {
        if (_raids.Count == 0) return;

        hasher.Add(_raids.Count);
        foreach (var (id, raid) in _raids)
        {
            hasher.Add(id);
            hasher.Add((int)raid.Stage);
            hasher.Add(Rng.StableHash(raid.Thief));
            hasher.Add(raid.Bandit);
            hasher.Add(BitConverter.SingleToInt32Bits(raid.Lair.X));
            hasher.Add(BitConverter.SingleToInt32Bits(raid.Lair.Y));
            hasher.Add(raid.Ticks);
            hasher.Add(raid.Working);
            hasher.Add(BitConverter.DoubleToInt64Bits(raid.Hours));
            hasher.Add(BitConverter.SingleToInt32Bits(raid.Distance));
            hasher.Add(BitConverter.SingleToInt32Bits(raid.From.X));
            hasher.Add(BitConverter.SingleToInt32Bits(raid.From.Y));
            hasher.Add(raid.Tries);
            hasher.Add(raid.Settled ? 1 : 0);
        }
    }
}
