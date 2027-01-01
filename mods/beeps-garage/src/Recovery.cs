using System.Numerics;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Population;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// A stolen vehicle of a player clan's: whose (faction string id), what, where its owners last saw it, the game hours it has been gone while
/// they played, the rumours that came in and the newest one's place.
/// </summary>
sealed record Loss(string Owner, string Definition, Vector2 Seen, double Held, int Rumours, Vector2 Rumour);

/// <summary>A standing character of a player clan.</summary>
readonly record struct Person(int Faction, Vector2 At);

/// <summary>Where the player clans' people are, for the marks and the bandits.</summary>
static class People
{
    /// <summary>Every player character on its feet: not down, not carried off, not locked up.</summary>
    public static List<Person> Standing(World world)
    {
        var table = world.Characters;
        var people = new List<Person>();
        for (int slot = 0; slot < table.HighWater; slot++)
        {
            if (!table.Next[slot].Alive || table.Cold(slot) is not { IsPlayer: true } cold || CharacterFacts.Down(cold) || cold.IsImprisoned
                || CharacterFacts.Animal(cold)) continue;

            var at = table.Next[slot].Position;
            people.Add(new(cold.Faction, new(at.X, at.Z)));
        }

        return people;
    }

    /// <summary>Every vehicle in the world as published, by its number.</summary>
    public static Dictionary<int, VehicleSnapshot> Vehicles(World world, VehicleSystem vehicles) =>
        vehicles.Publish(world) is VehicleViews views ? views.All.ToDictionary(v => v.Id.Value) : [];

    public static Vector2 Ground(Vector3 at) => new(at.X, at.Z);
}

/// <summary>
/// The marks of stolen vehicles, a server's: made when the framework says a player clan's vehicle was taken, gone when it is the clan's again,
/// the thief's for good or no more. The last-seen place follows the vehicle while one of the clan stands near it; every so many hours the
/// clan's players are on, a rumour puts a second mark within 1 km of where it really is.
/// </summary>
sealed class RecoverySystem(ModContext context, WorldSettings settings) : ITickSystem, IModSaveData, IStateHashed, ISnapshotSource
{
    const int LookTicks = 30;
    const byte Format = 1;

    /// <summary>One of the clan this near sees where it is (units).</summary>
    public const float Sight = 1500;

    /// <summary>How far from the truth a rumour can be (units): 1 km.</summary>
    public const float RumourReach = 10000;

    readonly SortedDictionary<int, Loss> _losses = [];
    RecoveryView? _view;
    bool _failed;

    /// <summary>For the test probe.</summary>
    internal IReadOnlyDictionary<int, Loss> Losses => _losses;

    /// <summary>Whether a rumour is due after <paramref name="held"/> hours, <paramref name="had"/> come in already.</summary>
    public static bool RumourDue(double held, int had, double every) => every > 0 && held >= every * (had + 1);

    public void Taken(World world, VehicleSystem vehicles, VehicleId vehicle, int from, int to)
    {
        int id = vehicle.Value;
        int owner = vehicles.OwnerOf(world, vehicle);
        // Back with its owners, or nobody of a player's clan to tell.
        if (to == owner || world.Players.Of(owner) is null || IdOf(world, owner) is not { } clan)
        {
            if (_losses.Remove(id)) _view = null;
            return;
        }

        if (!People.Vehicles(world, vehicles).TryGetValue(id, out var v)) return;

        // A third party's taking starts it over, as the framework's own hours do.
        _losses[id] = new(clan, v.Definition.Id, People.Ground(v.Position), 0, 0, default);
        _view = null;
    }

    public void Removed(VehicleId vehicle)
    {
        if (_losses.Remove(vehicle.Value)) _view = null;
    }

    public void SlowWorld(World world)
    {
        if (world.Settings.Server is null || _losses.Count == 0 || world.Tick % LookTicks != 0) return;

        try { Look(world); }
        catch (Exception e)
        {
            if (!_failed) context.LogError($"the stolen vehicles' marks could not be kept: {e}");
            _failed = true;
        }
    }

    void Look(World world)
    {
        if (world.SystemOf<VehicleSystem>() is not { } vehicles || world.SystemOf<PopulationSystem>()?.Data.Relations is not { } relations) return;

        var there = People.Vehicles(world, vehicles);
        var people = People.Standing(world);
        foreach (var (id, loss) in _losses.ToArray())
        {
            int owner = relations.IndexOf(loss.Owner);
            var vehicle = new VehicleId(id);
            // Gone, taken back, title passed, or the clan dissolved.
            if (!there.TryGetValue(id, out var v) || vehicles.HolderOf(world, vehicle) < 0 || vehicles.OwnerOf(world, vehicle) != owner
                || world.Players.Of(owner) is not { } clan)
            {
                _losses.Remove(id);
                _view = null;
                continue;
            }

            var at = People.Ground(v.Position);
            var next = loss;
            if (next.Seen != at && people.Exists(p => p.Faction == owner && Vector2.DistanceSquared(p.At, at) <= Sight * Sight))
                next = next with { Seen = at };

            // Counted only while the owners play, as the framework counts the thief's hours.
            if (world.Players.Seats.Any(s => s.Id > 0 && !s.Away && s.Faction == clan))
            {
                next = next with { Held = next.Held + LookTicks * (double)world.TickSeconds / World.SecondsPerGameHour };
                if (RumourDue(next.Held, next.Rumours, settings.RumourHours))
                {
                    ulong roll = Rng.Hash(world.Seed, (ulong)id, context.RngPurpose, (ulong)next.Rumours);
                    next = next with { Rumours = next.Rumours + 1, Rumour = Rng.PointInDisc(roll, at, RumourReach) };
                    world.Post(clan, context.Tr("Word is, a {1} like yours was seen around here.", v.Definition.Text(v.Definition.Name)));
                }
            }

            if (next == loss) continue;

            if (next.Seen != loss.Seen || next.Rumours != loss.Rumours) _view = null;
            _losses[id] = next;
        }
    }

    static string? IdOf(World world, int faction) => world.SystemOf<PopulationSystem>()?.Data.Relations?.FactionOf(faction)?.Id;

    /// <summary>The same view is handed out until a mark changes.</summary>
    public object? Publish(World world) => world.Settings.Server is null ? null : _view ??= new(
    [
        .. _losses.Select(l => new RecoveryMark(l.Value.Owner, l.Key, l.Value.Definition, l.Value.Seen.X, l.Value.Seen.Y, l.Value.Rumours > 0,
            l.Value.Rumour.X, l.Value.Rumour.Y)),
    ]);

    public void Write(Stream stream)
    {
        if (_losses.Count == 0) return;

        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(Format);
        writer.Write(_losses.Count);
        foreach (var (id, loss) in _losses)
        {
            writer.Write(id);
            writer.Write(loss.Owner);
            writer.Write(loss.Definition);
            writer.Write(loss.Seen.X);
            writer.Write(loss.Seen.Y);
            writer.Write(loss.Held);
            writer.Write(loss.Rumours);
            writer.Write(loss.Rumour.X);
            writer.Write(loss.Rumour.Y);
        }
    }

    public void Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        _losses.Clear();
        _view = null;
        try
        {
            if (reader.ReadByte() != Format) return;

            for (int n = reader.ReadInt32(); n > 0; n--)
            {
                int id = reader.ReadInt32();
                _losses[id] = new(reader.ReadString(), reader.ReadString(), new(reader.ReadSingle(), reader.ReadSingle()), reader.ReadDouble(),
                    reader.ReadInt32(), new(reader.ReadSingle(), reader.ReadSingle()));
            }
        }
        catch (EndOfStreamException) { }
    }

    public void Hash(ref StateHasher hasher)
    {
        if (_losses.Count == 0) return;

        hasher.Add(_losses.Count);
        foreach (var (id, loss) in _losses)
        {
            hasher.Add(id);
            hasher.Add(Rng.StableHash(loss.Owner));
            hasher.Add(Rng.StableHash(loss.Definition));
            hasher.Add(BitConverter.SingleToInt32Bits(loss.Seen.X));
            hasher.Add(BitConverter.SingleToInt32Bits(loss.Seen.Y));
            hasher.Add(BitConverter.DoubleToInt64Bits(loss.Held));
            hasher.Add(loss.Rumours);
            hasher.Add(BitConverter.SingleToInt32Bits(loss.Rumour.X));
            hasher.Add(BitConverter.SingleToInt32Bits(loss.Rumour.Y));
        }
    }
}

/// <summary>What the framework tells of the vehicles, passed on to the world's own systems; the framework catches what is thrown here.</summary>
sealed class WorldListener : IVehicleListener
{
    public void Taken(World world, VehicleSystem vehicles, VehicleId vehicle, int from, int to, CharacterId by)
    {
        world.SystemOf<RecoverySystem>()?.Taken(world, vehicles, vehicle, from, to);
    }

    public void Removed(World world, VehicleSystem vehicles, VehicleId vehicle)
    {
        world.SystemOf<RecoverySystem>()?.Removed(vehicle);
        world.SystemOf<BanditSystem>()?.Removed(world, vehicle);
    }

    public void Damaging(World world, VehicleSystem vehicles, VehicleId vehicle, ref PendingDamage damage) =>
        world.SystemOf<GarageCare>()?.Damaging(world, vehicles, vehicle, ref damage);
}
