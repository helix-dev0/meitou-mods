using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Locks;

namespace VehicleFramework.Vehicles;

/// <summary>
/// A character breaking into another faction's locked vehicle on a server (<see cref="BreakInOrder"/>): it walks to the body's side, as a
/// repairer does, and works there (the medic clip, a task bar) until the vehicle is its clan's (<see cref="VehicleSystem.Take"/>). It always
/// succeeds; how long it takes goes by the better of its Lockpicking and Engineering. It ends, its progress lost, with any other order, with
/// walking off, being down, carried, locked up or in a fight, with its players gone, and with the vehicle moving or being looked after. One
/// at a vehicle at a time. Saved and hashed only while one runs. Serial phases.
/// </summary>
internal sealed class VehicleBreakIns(VehicleSystem vehicles)
{
    const string WorkClip = "medic";
    /// <summary>
    /// How far from where it began a character is still at its work (units).
    /// </summary>
    const float Stray = 15;
    /// <summary>
    /// The experience of a break-in, times the race's rate for the skill: a picked lock's.
    /// </summary>
    const float Experience = 1.2f;

    sealed class Job(CharacterId character, ulong lasting, VehicleId vehicle)
    {
        public CharacterId Character { get; set; } = character;
        public ulong Lasting { get; } = lasting;
        public VehicleId Vehicle { get; } = vehicle;
        /// <summary>
        /// The ticks worked.
        /// </summary>
        public int Done;
        public Vector3? Walked;
        public bool Arrived;
        /// <summary>
        /// Where the work began (null: not yet there).
        /// </summary>
        public Vector3? At;
    }

    readonly List<Job> _jobs = [];

    public int Count => _jobs.Count;

    /// <summary>
    /// The seconds one of <paramref name="skill"/> (0 to 100) takes for a vehicle of <paramref name="seconds"/>: half as long again unskilled,
    /// half as long at 100.
    /// </summary>
    internal static float Seconds(float seconds, float skill) => seconds * (1.5f - Math.Clamp(skill, 0, 100) / 100);

    /// <summary>
    /// The skill <paramref name="cold"/> breaks in with, its injuries counted: the better of the two.
    /// </summary>
    internal static (StatsEnumerated Stat, float Level) Skill(CharacterCold cold)
    {
        float picking = Lockpicking.Skill(cold);
        float engineering = (cold.Stats?[StatsEnumerated.Engineering] ?? 0) * (cold.Medical?.StatMultiplier(StatsEnumerated.Engineering) ?? 1);
        return picking >= engineering ? (StatsEnumerated.Lockpicking, picking) : (StatsEnumerated.Engineering, engineering);
    }

    /// <summary>
    /// The player's order: the first of <paramref name="who"/> that can sets out to break into <paramref name="vehicle"/>, out of any other
    /// seat first. One who is at it already goes on.
    /// </summary>
    public void Order(World world, SimCommand order, IReadOnlyList<CharacterId> who, VehicleId vehicle)
    {
        if (world.Settings.Server is null || vehicles.Find(vehicle) is not { Packed: false } v) return;

        var table = world.Characters;
        foreach (var id in who)
        {
            if (!table.TryResolveNext(id, out int slot) || !Able(world, slot) || table.Cold(slot) is not { IsPlayer: true } cold) continue;
            // Only what is another's and can be taken is broken into.
            if (!vehicles.Owners.MayTake(world, v, cold.Faction)) return;
            if (_jobs.Find(j => j.Vehicle == v.Id) is { } busy)
            {
                if (busy.Character != id) world.Post(order, Texts.Tr("Somebody is already at it."));
                return;
            }

            if (cold.Riding is { } riding && vehicles.Find(riding.Vehicle) is { } other) VehicleRiders.Leave(world, other, riding.Seat, slot, LeaveReason.Reseat);
            if (cold.Riding is not null) continue;

            vehicles.Orders.Abandon(id);
            vehicles.Exits.Forget(id);
            vehicles.Repairs.Forget(id);
            vehicles.Refuels.Forget(world, id);
            Forget(world, id);
            var job = new Job(id, world.LastingIds.GetOrGive(id).Value, v.Id);
            _jobs.Add(job);
            job.Walked = VehicleRepairs.Send(world, id, v, table.Next[slot].Position, cold);
            return;
        }
    }

    static bool Able(World world, int slot)
    {
        var table = world.Characters;
        return table.Next[slot].Alive && table.Cold(slot) is { } cold && cold.Medical is not ({ Incapacitated: true } or { Dead: true })
            && cold.CarriedBy.IsNone && !cold.IsImprisoned;
    }

    /// <summary>
    /// Drops <paramref name="character"/>'s break-in (another order replaces it).
    /// </summary>
    public void Forget(World world, CharacterId character)
    {
        for (int k = _jobs.Count - 1; k >= 0; k--)
            if (_jobs[k].Character == character) End(world, k);
    }

    /// <summary>
    /// Drops the break-in of <paramref name="vehicle"/> (it was removed).
    /// </summary>
    public void Forget(World world, VehicleId vehicle)
    {
        for (int k = _jobs.Count - 1; k >= 0; k--)
            if (_jobs[k].Vehicle == vehicle) End(world, k);
    }

    void End(World world, int k)
    {
        var id = _jobs[k].Character;
        _jobs.RemoveAt(k);
        // One suspended with its player is reached too: its bar would come back with it.
        if (VehicleRiders.Kept(world, id) is { } cold && cold.ModTaskBar?.Text == BarText()) cold.ModTaskBar = null;
    }

    static string BarText() => Texts.Tr("Breaking in");

    public void Step(World world)
    {
        var table = world.Characters;
        for (int k = _jobs.Count - 1; k >= 0; k--)
        {
            var job = _jobs[k];
            // A loaded one finds its character again.
            if (job.Character.IsNone) job.Character = world.LastingIds.Find(new LastingId(job.Lasting));
            if (!table.TryResolveNext(job.Character, out int slot) || !Able(world, slot) || table.Cold(slot) is not { Riding: null, InCombat: false } cold
                || VehicleOwners.Offline(world, cold.Faction) || vehicles.Find(job.Vehicle) is not { Packed: false } v
                || v.Airborne || v.Route.Goal is not null || v.GroundSpeed > VehicleExits.ExitSpeed)
            {
                End(world, k);
                continue;
            }

            var standing = vehicles.Owners.StandingOf(world, v, cold.Faction);
            if (standing != Standing.Unguarded)
            {
                if (standing is Standing.Guarded or Standing.Safe && world.Players.Of(cold.Faction) is { } clan)
                    world.Post(clan, VehicleOwners.KeptText(v, standing));
                End(world, k);
                continue;
            }

            var at = table.Next[slot].Position;
            if (!VehicleRepairs.Reached(world, slot, cold, v, job.Walked, ref job.Arrived))
            {
                if (job.At is not null || cold.Running is not { Row: TaskType.MoveCusOrdered }) End(world, k);
                continue;
            }

            var began = job.At ??= at;
            if (Vector3.DistanceSquared(at, began) > Stray * Stray) End(world, k);
            else Work(world, k, v, slot, cold);
        }
    }

    void Work(World world, int k, Vehicle v, int slot, CharacterCold cold)
    {
        var job = _jobs[k];
        var (stat, level) = Skill(cold);
        float seconds = Seconds(v.Definition.BreakSeconds, level);
        job.Done++;
        if (job.Done * world.TickSeconds < seconds)
        {
            ref var hot = ref world.Characters.Next[slot];
            cold.ModClip = new ModClip(WorkClip, world.Tick);
            cold.UseSkill(stat, world.Tick);
            cold.ModTaskBar = new TaskBar(BarText(), job.Done * world.TickSeconds / seconds);
            var face = new Vector2(v.Position.X - hot.Position.X, v.Position.Z - hot.Position.Z);
            if (cold.Deck is null && face.LengthSquared() > 1e-4f) hot.Yaw = MathF.Atan2(face.X, face.Y);
            return;
        }

        var (id, faction) = (job.Character, cold.Faction);
        End(world, k);
        // Nothing learnt from what took no time.
        if (seconds > 0) cold.Stats?.Gain(stat, Experience * (cold.Race?.StatMultiplier(stat) ?? 1));
        vehicles.Take(world, v.Id, faction, id);
    }

    /// <summary>
    /// The break-ins under way as a save keeps them (null: none).
    /// </summary>
    internal SavedBreakIn[]? Saved() =>
        _jobs.Count == 0 ? null : [.. _jobs.Select(j => new SavedBreakIn(j.Lasting, j.Vehicle.Value, j.Done))];

    internal void Load(SavedBreakIn[]? saved)
    {
        _jobs.Clear();
        foreach (var (character, vehicle, done) in saved ?? [])
            _jobs.Add(new Job(CharacterId.None, character, new VehicleId(vehicle)) { Done = Math.Max(0, done) });
    }

    internal void Hash(ref StateHasher hasher)
    {
        if (_jobs.Count == 0) return;

        hasher.Add(_jobs.Count);
        foreach (var job in _jobs)
        {
            hasher.Add(job.Lasting);
            hasher.Add(job.Vehicle.Value);
            hasher.Add(job.Done);
        }
    }
}

/// <summary>
/// A break-in under way: the character's lasting id, the vehicle's id and the ticks worked.
/// </summary>
internal readonly record struct SavedBreakIn(ulong Character, int Vehicle, int Done);
