using System.Numerics;
using Meitou.Modding;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Latchkey;

/// <summary>
/// Sends a clan's walkers through their own locked gates with the engine's door step (<see cref="LockSystem.StartDoorWay"/>, internal, the step NPCs and a
/// player's character at a locked house door take), and shuts the gates again. A gate its clan set to unlocked is left alone.
/// </summary>
sealed partial class GateSystem(PopulationData data, LatchkeySettings settings) : ITickSystem, IStateHashed, IModSaveData
{
    /// <summary>Units (10 to a metre): past the leaf, someone is through it and off it; a walker this near keeps its gate open.</summary>
    const float Clear = 20, HoldReach = 150;
    /// <summary>Seconds: a gate opened by hand in a raid, the longest a gate waits for its walkers, and how long an enemy counts after it was last near.</summary>
    const float HandSeconds = 15, MostSeconds = 60, AlarmSeconds = 5;
    /// <summary>Seconds an engineer leaves out the buildings that are too far from a gate they were turned back at.</summary>
    const float TooFarSeconds = 300;

    enum OpenedBy : byte { Walker, Hand, HandInRaid }

    /// <summary>A gate that is not shut: who opened it, for how long it has been open, and how long nobody has needed it.</summary>
    sealed class OpenGate
    {
        public OpenedBy By;
        public float Age, ClearFor;
    }

    // Sorted, so that every machine and thread count goes through them in one order.
    readonly SortedDictionary<string, OpenGate> _open = new(StringComparer.Ordinal);
    readonly SortedDictionary<string, float> _alarm = new(StringComparer.Ordinal);
    readonly SortedSet<string> _warned = new(StringComparer.Ordinal), _byHand = new(StringComparer.Ordinal);
    /// <summary>By gate: the walkers going through it, with the side of the leaf they came from.</summary>
    readonly SortedDictionary<string, SortedDictionary<int, (int Generation, int Side)>> _walkers = new(StringComparer.Ordinal);
    readonly List<int> _slots = [], _held = [];

    #region Gates

    /// <summary>A shut, locked or open gate that Latchkey works: a present clan's, whole, and meant to be locked.</summary>
    static bool Works(World world, Fixture door) =>
        door is { Kind: FixtureKind.Door, IsGate: true, DoorBroken: false } && (door.WantsLock || Locked(door))
        && world.Players.Of(door.Owner) is not null && !world.Offline.Frozen(door.Owner);

    static bool Locked(Fixture door) => door.Lock is { EffectivelyLocked: true };

    static Vector3 Centre(World world, Fixture door) => world.Fixtures.DoorSpotOf(door)?.Centre ?? door.Position;

    /// <summary>How far <paramref name="at"/> is from the leaf's plane, signed by side.</summary>
    static float Across(DoorSpot spot, Vector3 at)
    {
        var way = Vector2.Normalize(new Vector2(spot.Normal.X, spot.Normal.Z));
        return Vector2.Dot(new Vector2(at.X - spot.Centre.X, at.Z - spot.Centre.Z), way);
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    /// <summary>Notes a walker of the gate once, on the side it comes from.</summary>
    void Note(World world, Fixture door, int slot)
    {
        if (world.Fixtures.DoorSpotOf(door) is not { } spot) return;
        if (!_walkers.TryGetValue(door.Id, out var walkers)) _walkers[door.Id] = walkers = [];
        ref readonly var n = ref world.Characters.Next[slot];
        if (walkers.TryGetValue(slot, out var known) && known.Generation == n.Generation) return;
        walkers[slot] = (n.Generation, Across(spot, n.Position) >= 0 ? 1 : -1);
    }

    #endregion

    #region Inputs: gates opened by hand

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        _byHand.Clear();
        foreach (var command in commands)
        {
            if (command is not ToggleDoorsOrder toggle) continue;
            foreach (var door in world.Fixtures.OfBuilding(toggle.Building))
                if (door is { Kind: FixtureKind.Door, IsGate: true, Motion: DoorMotion.Closed or DoorMotion.Closing }) _byHand.Add(door.Id);
        }
    }

    #endregion

    #region Schedule: walkers sent through their gate

    public void Schedule(World world)
    {
        if (!settings.Enabled || world.SystemOf<LockSystem>() is not { } locks) return;
        AtGates(world);
        if (locks.Regions is { } regions) SendWalkers(world, locks, regions);
    }

    /// <summary>
    /// The characters already on the engine's way through a gate: with an enemy near, an ordered one waits at it (the work on the lock starts again) and any
    /// other leaves it.
    /// </summary>
    void AtGates(World world)
    {
        var table = world.Characters;
        _slots.Clear();
        foreach (int s in table.Slots(ColdColumn.Bashing)) _slots.Add(s);
        foreach (int s in _slots)
        {
            ref var n = ref table.Next[s];
            if (!n.Alive || table.Cold(s) is not { IsPlayer: true, DoorWay: not null, Bashing: { } id } c) continue;
            if (world.Fixtures.Find(id) is not { } door || door.Owner != c.Faction || !Works(world, door)) continue;

            if (TurnsBack(world, door, s, c)) continue;
            if (Locked(door) && Alarmed(world, door))
            {
                if (!Ordered(c))
                {
                    DoorWay.Drop(ref n, c);
                    (n.Flags, n.PathCursor, c.PathRequest) = ((ushort)(n.Flags & ~(ushort)MoveFlags.AnyPath), 0, 0);
                    // A goal's walk (to food, say) left without a path would never be decided again; the engine ends one so too (LockSystem.DoorWayStep).
                    if (n.Task == (byte)CharacterTask.GoTo) TaskStart.Stand(table, s);
                    continue;
                }
                if (c.BashTime >= 0)
                {
                    c.BashTime = 0;
                    Warn(world, door, c);
                }
            }

            Note(world, door, s);
            if (Locked(door)) door.WantsLock = true;   // one locked by a character's own order does not lock itself again otherwise
            // A job asks for its walk again whenever its worker stands, which would end the way; its timer holds it.
            if (n.Task != (byte)CharacterTask.GoTo) n.TaskTime = MathF.Max(n.TaskTime, 1);
        }
    }

    /// <summary>
    /// Ends the Engineer job of one at the gate whose building is out of a job's range from there. The job picks any building of the clan's within that range
    /// of where its worker stands (ProductionSystem.Runnable); at the gate it would drop it, go back to another job, be in range again and come back, for good.
    /// All such buildings are left out for a while, as the engine leaves out one it finds no way to (ConstructionSystem.IgnoreTarget).
    /// </summary>
    static bool TurnsBack(World world, Fixture door, int slot, CharacterCold c)
    {
        if (c.Running is not { Source: TaskSource.Job, Row: TaskType.JobBuilder, Site: { } id }) return false;
        var gate = Centre(world, door);
        float reach = MathF.Sqrt(ProductionSystem.JobRangeSq) - HoldReach;   // short of it: the way goes on beyond the gate
        bool far(Vector3 at) => Vector3.DistanceSquared(gate, at) >= reach * reach;
        if ((world.Buildings.Find(id)?.Position ?? world.Fixtures.Find(id)?.Position) is not { } target || !far(target)) return false;

        long until = world.Tick + (long)MathF.Ceiling(TooFarSeconds / world.TickSeconds);
        c.NoteUnreachable(id, until);
        foreach (var site in world.Buildings.OwnedBy(c.Faction))
            if (site.NeedsWork && far(site.Position)) c.NoteUnreachable(site.Id, until);
        TaskStart.End(world, slot, TaskEnd.Done);
        return true;
    }

    /// <summary>
    /// Keeps the move orders of those working a gate's lock. Meitou counts a move as done once its walker stands without a path (RowStates.AtPoint), asked right
    /// after the systems' schedule (World.RunSchedule, Decisions.Look): until the slow world they have one on its way, as which a walker stands.
    /// </summary>
    internal void HoldOrders(World world)
    {
        var table = world.Characters;
        foreach (int s in table.Slots(ColdColumn.Bashing))
        {
            ref var n = ref table.Next[s];
            if (n.Alive && n.Task == (byte)CharacterTask.GoTo && (n.Flags & (ushort)MoveFlags.AnyPath) == 0
                && table.Cold(s) is { IsPlayer: true, DoorWay: not null, OrderMove: true, Bashing: { } id } && _walkers.ContainsKey(id))
                _held.Add(s);
        }
        foreach (int s in _held) table.Next[s].Flags |= (ushort)MoveFlags.Pending;
    }

    void LetGo(World world)
    {
        foreach (int s in _held)
            world.Characters.Next[s].Flags = (ushort)(world.Characters.Next[s].Flags & ~(ushort)MoveFlags.Pending);
        _held.Clear();
    }

    static bool Ordered(CharacterCold c) => c.Running is { Source: TaskSource.Order };

    /// <summary>Everyone about to ask for a path that one of their own locked gates stops.</summary>
    void SendWalkers(World world, LockSystem locks, IGateRegions regions)
    {
        var table = world.Characters;
        for (int s = 0; s < table.HighWater; s++)
        {
            ref var n = ref table.Next[s];
            if (!n.Alive || (n.Flags & (ushort)MoveFlags.NeedPath) == 0 || n.Task == (byte)CharacterTask.Attack) continue;
            if (table.Cold(s) is not { IsPlayer: true, Bashing: null, IsImprisoned: false } c || !c.CarriedBy.IsNone || c.Medical is { Incapacitated: true }) continue;

            bool onFloor = c.GoalHeightAt == n.Goal && !float.IsNaN(c.GoalHeight);
            var to = new Vector3(n.Goal.X, onFloor ? c.GoalHeight : world.Walkability.GroundHeight(n.Goal.X, n.Goal.Y, n.Position.Y), n.Goal.Y);
            int from = AssaultGoals.CodeOrNear(regions, n.Position), into = regions.CodeAt(to);
            if (into < 0) into = AssaultGoals.TownCodeAt(world, regions, to);
            int state = locks.RouteState(world, from, into, new Vector2(n.Position.X, n.Position.Z), out var first);
            if (first is not { } gate || LockSystem.MainGateDoor(world, gate.Building) is not { } main) continue;

            var door = main.Door;
            if (door.Owner != c.Faction || !Works(world, door)) continue;
            if (state == 1) Note(world, door, s);   // open already: it is one more to wait for
            if (state != 3 || Locked(door) && locks.WayThrough(world, s, gate.Building, door) != LockSystem.DoorWayKind.Unlock) continue;
            if (!Ordered(c) && Alarmed(world, door)) continue;

            LockSystem.StartDoorWay(world, s, door, n.Goal, n.Mode);
            Note(world, door, s);
        }
    }

    #endregion

    #region Slow world: gates shut again

    public void SlowWorld(World world)
    {
        LetGo(world);
        float dt = world.TickSeconds;
        foreach (string id in _alarm.Keys.ToArray())
            if ((_alarm[id] -= dt) <= 0)
            {
                _alarm.Remove(id);
                _warned.Remove(id);
            }

        foreach (var door in world.Fixtures.DoorFixtures)
        {
            // An offline clan's gate stands as it was, mid-swing too (FixtureRegistry.StepDoors); what is known of it holds until the clan is back.
            if (!door.IsGate || world.Offline.Frozen(door.Owner)) continue;
            if (!settings.Enabled || door.Motion == DoorMotion.Closed || !Works(world, door))
            {
                _open.Remove(door.Id);
                Forget(world, door);
                continue;
            }

            Step(world, door, dt);
        }
        // Not so an open gate's own record: after a load its gate is there only once its area is.
        foreach (string id in _walkers.Keys.ToArray())
            if (world.Fixtures.Find(id) is null) _walkers.Remove(id);
    }

    /// <summary>The walkers of a shut gate that are no longer on their way through it.</summary>
    void Forget(World world, Fixture door)
    {
        if (!_walkers.TryGetValue(door.Id, out var walkers)) return;
        foreach (int s in walkers.Keys.ToArray())
            if (!world.Characters.Next[s].Alive || world.Characters.Next[s].Generation != walkers[s].Generation || world.Characters.Cold(s)?.Bashing != door.Id)
                walkers.Remove(s);
        if (walkers.Count == 0) _walkers.Remove(door.Id);
    }

    void Step(World world, Fixture door, float dt)
    {
        if (door.Motion == DoorMotion.Closing)
        {
            _open.Remove(door.Id);   // opened again before it is shut, it is judged anew
            return;
        }

        bool enemy = Alarmed(world, door), hand = _byHand.Contains(door.Id);
        if (!_open.TryGetValue(door.Id, out var gate))
        {
            _open[door.Id] = gate = new OpenGate();
            hand |= !_walkers.ContainsKey(door.Id);
        }
        if (hand) (gate.By, gate.Age, gate.ClearFor) = (enemy ? OpenedBy.HandInRaid : OpenedBy.Hand, 0, 0);

        gate.Age += dt;
        bool shut;
        switch (gate.By)
        {
            case OpenedBy.Hand:
                shut = enemy;
                break;
            case OpenedBy.HandInRaid:
                shut = gate.Age >= HandSeconds || OneThrough(world, door);
                break;
            default:
                gate.ClearFor = Needed(world, door) || Occupied(world, door) ? 0 : gate.ClearFor + dt;
                shut = enemy || gate.ClearFor >= settings.ClearSeconds || gate.Age >= MostSeconds && !Occupied(world, door, walking: true);
                break;
        }

        // It locks itself once it is shut (Fixture.WantsLock).
        if (!shut) return;
        if (door.Motion == DoorMotion.Opening) door.Motion = DoorMotion.Closing;
        else FixtureRegistry.CloseDoor(door);
    }

    /// <summary>Whether a walker near the gate still has to come through.</summary>
    bool Needed(World world, Fixture door)
    {
        if (!_walkers.TryGetValue(door.Id, out var walkers) || world.Fixtures.DoorSpotOf(door) is not { } spot) return false;
        foreach (var (s, (generation, side)) in walkers)
        {
            ref readonly var n = ref world.Characters.Next[s];
            if (!n.Alive || n.Generation != generation || world.Characters.Cold(s) is not { } c || c.Medical is { Incapacitated: true }) continue;
            if ((n.Flags & (ushort)MoveFlags.AnyPath) == 0 && c.Bashing != door.Id) continue;
            if (Across(spot, n.Position) * side > -Clear && Flat(n.Position, spot.Centre) < HoldReach) return true;
        }
        return false;
    }

    /// <summary>Whether one of the clan's has come through since the gate was opened by hand; everyone near is watched from then on.</summary>
    bool OneThrough(World world, Fixture door)
    {
        if (world.Fixtures.DoorSpotOf(door) is not { } spot) return false;
        var table = world.Characters;
        _slots.Clear();
        var near = _slots;
        world.Grid.QueryWithin(spot.Centre.X, spot.Centre.Z, HoldReach, ref near, static (int slot, ref List<int> found) => found.Add(slot));
        _slots.Sort();
        foreach (int s in _slots)
        {
            ref readonly var n = ref table.Next[s];
            if (!n.Alive || table.Cold(s) is not { } c || c.Faction != door.Owner) continue;
            Note(world, door, s);
            if (Across(spot, n.Position) * _walkers[door.Id][s].Side <= -Clear) return true;
        }
        return false;
    }

    /// <summary>Whether anyone up and about is in the gateway; with <paramref name="walking"/>, only those on their way somewhere.</summary>
    static bool Occupied(World world, Fixture door, bool walking = false)
    {
        if (world.Fixtures.DoorSpotOf(door) is not { } spot) return false;
        var look = (World: world, Spot: spot, Walking: walking, Found: false);
        world.Grid.QueryWithin(spot.Centre.X, spot.Centre.Z, spot.HalfWidth + Clear, ref look, static (int slot, ref (World World, DoorSpot Spot, bool Walking, bool Found) l) =>
        {
            ref readonly var n = ref l.World.Characters.Next[slot];
            if (l.Walking && (n.Flags & (ushort)MoveFlags.AnyPath) == 0) return;
            if (n.Alive && MathF.Abs(Across(l.Spot, n.Position)) < Clear && l.World.Characters.Cold(slot) is { Medical: not { Incapacitated: true } }) l.Found = true;
        });
        return look.Found;
    }

    #endregion

    #region Enemies

    /// <summary>Whether an enemy of the gate's clan is near it, or was a moment ago.</summary>
    bool Alarmed(World world, Fixture door)
    {
        var at = Centre(world, door);
        var look = new EnemyLook(world, data.Relations, world.SystemOf<CombatSystem>(), door.Owner);
        world.Grid.QueryWithin(at.X, at.Z, settings.RaidMetres * 10, ref look, static (int slot, ref EnemyLook l) => l.Found = l.Found || l.IsEnemy(slot));
        if (look.Found) _alarm[door.Id] = AlarmSeconds;
        return _alarm.ContainsKey(door.Id);
    }

    struct EnemyLook(World world, Meitou.Data.Gameplay.FactionRelations relations, CombatSystem? combat, int owner)
    {
        public bool Found;

        /// <summary>One able to act whose faction is hostile to the clan's, or who fights one of the clan's.</summary>
        public readonly bool IsEnemy(int slot)
        {
            var table = world.Characters;
            ref readonly var n = ref table.Next[slot];
            if (!n.Alive || table.Cold(slot) is not { IsImprisoned: false, Departed: false } c || c.Faction == owner) return false;
            if (!c.CarriedBy.IsNone || c.Medical is { Incapacitated: true }) return false;
            if (relations.Knows(owner) && relations.Knows(c.Faction) && relations.IsHostile(owner, c.Faction)) return true;

            return combat?.TargetOf(slot, n.Generation) is { Slot: >= 0 } target && target.Slot < table.HighWater && table.Next[target.Slot].Alive
                && table.Next[target.Slot].Generation == target.Generation && table.Cold(target.Slot)?.Faction == owner;
        }
    }

    void Warn(World world, Fixture door, CharacterCold c)
    {
        if (!_warned.Add(door.Id) || world.Players.Of(door.Owner) is not { } clan) return;
        world.Post(clan, $"{c.Name} is waiting at the gate: it stays shut, enemies near.");
    }

    #endregion
}

/// <summary>The last system of the schedule, for <see cref="GateSystem.HoldOrders"/>.</summary>
sealed class OrderHold(GateSystem gates) : ITickSystem
{
    public void Schedule(World world) => gates.HoldOrders(world);
}
