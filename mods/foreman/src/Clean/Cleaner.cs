using System.Numerics;
using Foreman.Core;
using Foreman.Gear;
using Foreman.Work;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Carrying;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Foreman.Clean;

/// <summary>
/// The clean-up side: after a fight, those with a number in the Clean up column take everything off the dead at their outpost, put it in storage (or poor
/// pieces in the Item Furnace, which is filled before it is lit, <see cref="BaseSettings.MeltScrap"/>) and carry the bare body to the Corpse Furnace. The game's own orders do not do this:
/// looting leaves what is worn, and Corpse Disposal takes the nearest body, a friend's or a dressed one too. So Foreman picks the body, moves the pieces
/// itself, and gives the lift and the burning as orders on that body.
/// </summary>
sealed partial class Cleaner(IWork work) : IClean
{
    /// <summary>Two seconds at speed 1. Someone who has just finished a body is given the next at once.</summary>
    const int PlanTicks = ForemanSystem.StepTicks * 6;
    // As the gear side's trips (GearKeeper): game hours for one walk, between two tries of it, and how many.
    const double TripHours = 2, RetryHours = 0.1;
    const int MostTries = 6;
    /// <summary>4 metres from the body, or from where the order sent them.</summary>
    const float ArriveReach = 40;
    // Game hours before someone, or a body, is looked at again.
    const double RestDown = 0.25, RestEnemies = 0.25, RestOrdered = 0.5, RestFull = 0.5, RestFailed = 0.5, AvoidFailed = 2;

    readonly CleanState _state = new();
    // Only shown.
    readonly Dictionary<ulong, string> _notes = [];
    PopulationData? _data;
    double _now;
    /// <summary>The base as it is in the step being run, once something asks.</summary>
    Ground? _ground;

    public int Version => 2;
    public void Write(BinaryWriter w) => _state.Write(w);
    public void Read(BinaryReader r, int version)
    {
        if (version is not (1 or 2)) throw new InvalidDataException($"Straw Boss's clean-up data has version {version}, this build reads 1 and {Version}.");
        _state.Read(r, version);
    }

    bool Bind(World world)
    {
        _now = world.GameHours;
        _ground = null;
        return (_data ??= world.SystemOf<PopulationSystem>()?.Data) is not null;
    }

    Ground At(World world, Crew crew) => _ground ??= work.GroundOf(world, crew);

    public void Step(World world, Crew crew)
    {
        if (!Bind(world)) return;

        if (world.Tick % PlanTicks == 0) LightIdle(world, crew);
        bool ended = false;
        if (_state.Trips.Count > 0)
            foreach (var (who, trip) in _state.Trips.Where(t => t.Value.Clan == crew.Clan).ToList())
            {
                if (crew.Find(who) is { } worker) Trip(world, crew, worker, trip);
                else
                {
                    // Dead, or away with their player: the body is there for the others. Who comes back puts away what they hold then.
                    _state.Trips.Remove(who);
                    if (crew.State.People.TryGetValue(who, out var person)) person.ClaimedUntil = 0;
                }
                ended |= !_state.Trips.ContainsKey(who);
            }
        if (ended || world.Tick % PlanTicks == 0) Plan(world, crew);
        _ground = null;
    }

    public void Abandon(World world, Worker worker)
    {
        if (_state.Trips.Remove(worker.Lasting, out var trip)) TakeBack(world, worker, trip);
        _state.Loads.Remove(worker.Lasting);
        _state.Resting.Remove(worker.Lasting);
        _notes.Remove(worker.Lasting);
    }

    public void Alarm(World world, Worker worker)
    {
        if (_state.Trips.TryGetValue(worker.Lasting, out var trip)) Cancel(world, worker, trip, 0, "");
    }

    public void Stopped(World world, Worker worker)
    {
        if (Bind(world) && _state.Trips.TryGetValue(worker.Lasting, out var trip)) Cancel(world, worker, trip, RestOrdered, "Stopped");
    }

    public void Stays(World world, Crew crew, Worker worker)
    {
        if (!Bind(world) || !_state.Trips.TryGetValue(worker.Lasting, out var trip)) return;

        var ground = At(world, crew);
        int home = ground.Home(worker), slot = BodySlot(world, trip);
        if (home < 0 || slot >= 0 && !ground.Clears(world.Characters.Next[slot].Position, home, false) || !Inside(world, ground, home, trip.Site))
            Cancel(world, worker, trip, 0, "");
        _ground = null;
    }

    /// <summary>Whether the storage or furnace a trip goes to ("": none) lies inside their walls.</summary>
    static bool Inside(World world, Ground ground, int home, string site) => site.Length == 0
        || ground.Stores(home, false).Any(m => m.Site == site) || ground.ItemFurnaces(home, default, false).Any(m => m.Site == site)
        // Only the nearest is told: asked from where it stands itself.
        || world.Machines.Find(site) is { } there && ground.CorpseFurnace(home, there.Position, false)?.Site == site;

    public string Note(Worker worker) => _state.Trips.TryGetValue(worker.Lasting, out var t)
        ? t.Step switch
        {
            CleanStep.Strip => $"Stripping {t.Name}",
            CleanStep.Burn => $"Burning {t.Name}",
            _ => "Putting gear away",
        }
        : _notes.GetValueOrDefault(worker.Lasting, "");

    #region Planning

    void Plan(World world, Crew crew)
    {
        foreach (var hours in new[] { _state.Resting, _state.Avoid })
            foreach (ulong over in hours.Where(h => h.Value <= _now).Select(h => h.Key).ToArray()) hours.Remove(over);
        foreach (ulong who in _state.Loads.Keys.Where(w => crew.State.People.ContainsKey(w) && crew.Find(w) is null && GearKeeper.Gone(world, crew, w)).ToArray())
            _state.Loads.Remove(who);

        var free = new List<Worker>();
        foreach (var worker in crew.Workers)
        {
            ulong who = worker.Lasting;
            if (worker.PriorityOf(Category.CleanUp) == Priority.Off)
            {
                // What they still hold is theirs now.
                _state.Loads.Remove(who);
                _notes.Remove(who);
                continue;
            }
            if (_state.Trips.ContainsKey(who) || _state.Resting.ContainsKey(who) || worker.Guarding) continue;

            _notes.Remove(who);
            var cold = worker.Cold;
            if (cold.Inventory is null || worker.Claimed(world) || cold.InCombat || GearKeeper.Down(cold, false) || GearKeeper.Rests(worker) || GearKeeper.Ordered(cold)
                || !Turn(world, worker)) continue;
            free.Add(worker);
        }
        if (free.Count == 0) return;

        var bodies = Bodies(world, free[0].Cold);
        if (bodies.Count == 0 && !free.Exists(w => _state.Loads.ContainsKey(w.Lasting))) return;

        var danger = new Dictionary<int, bool>();
        var looks = new Dictionary<(int Slot, int Home, bool Leaves), State>();
        foreach (var worker in free.OrderBy(w => w.PriorityOf(Category.CleanUp)).ThenBy(w => w.Lasting))
        {
            ulong who = worker.Lasting;
            int home = At(world, crew).Home(worker);
            if (home < 0) continue;

            var here = world.Characters.Next[worker.Slot].Position;
            if (_state.Loads.ContainsKey(who))
            {
                if (GearKeeper.Enemies(world, _data!.Relations, crew.Faction, here))
                {
                    _notes[who] = "Enemies near";
                    continue;
                }
                if (Destination(world, crew, worker) is { } to)
                {
                    Begin(world, crew, worker, new CleanTrip { Clan = crew.Clan, Step = CleanStep.Store, Site = to.Site });
                    continue;
                }
                // They keep it until there is room, and go on with what can be done without.
                if (_state.Loads.ContainsKey(who)) _notes[who] = Stuck(world, crew, worker, home);
            }

            var taken = _state.Trips.Values.Select(t => t.Body).ToHashSet();
            (int Slot, CleanStep Step)? pick = null;
            bool full = false, waiting = false, enemies = false;
            foreach (int slot in bodies.OrderBy(b => Vector3.DistanceSquared(world.Characters.Next[b].Position, here)).ThenBy(b => b))
            {
                var body = world.Characters.Cold(slot)!;
                var at = world.Characters.Next[slot].Position;
                if (body.LastingId is { IsNone: false } known && (taken.Contains(known.Value) || _state.Avoid.ContainsKey(known.Value))) continue;
                if (!At(world, crew).Clears(at, home, worker.Leaves)) continue;
                if (!danger.TryGetValue(slot, out bool near)) danger[slot] = near = GearKeeper.Enemies(world, _data!.Relations, crew.Faction, at);
                if (near)
                {
                    enemies = true;
                    continue;
                }
                var seen = (slot, home, worker.Leaves);
                if (!looks.TryGetValue(seen, out var state)) looks[seen] = state = Look(world, crew, worker, body, home);
                full |= state == State.Full;
                waiting |= state == State.Waiting;
                // The dressed first, and the bare burned once nothing is left to save.
                if (state == State.Bare) pick ??= At(world, crew).CorpseFurnace(home, at, worker.Leaves) is null ? null : (slot, CleanStep.Burn);
                if (state != State.Dressed) continue;
                pick = (slot, CleanStep.Strip);
                break;
            }
            if (pick is not var (chosen, step))
            {
                if (enemies || full || waiting) _notes[who] = enemies ? "Enemies near" : full ? "No room for gear" : "Waiting for the furnace";
                continue;
            }
            if (GearKeeper.Enemies(world, _data!.Relations, crew.Faction, here))
            {
                _notes[who] = "Enemies near";
                continue;
            }

            var trip = new CleanTrip
            {
                Clan = crew.Clan, Step = step, Name = world.Characters.Cold(chosen)!.Name,
                Body = world.LastingIds.GetOrGive(world.Characters.IdOf(chosen)).Value,
            };
            // Materials left over from their own work go away first, or they would walk to and fro with a piece at a time.
            if (step == CleanStep.Strip && Holds(world, crew, worker, world.Characters.Cold(chosen)!, home) is { All: false } room && !Unload(world, crew, worker, trip)
                && !room.Any)
            {
                RestFor(who, RestFull, "Their pack is full");
                continue;
            }
            Begin(world, crew, worker, trip);
        }
    }

    /// <summary>
    /// Whether nothing of a smaller number keeps them busy. Within a number clean-up comes last, as its column does, but before training, which never
    /// ends.
    /// </summary>
    bool Turn(World world, Worker worker)
    {
        int own = worker.PriorityOf(Category.CleanUp);
        var cold = worker.Cold;
        if (cold.Running is not { } run || run.Source != TaskSource.Job || run.Implicit || run.Job < 0 || run.Job >= cold.Jobs.Count)
            // Looking after themselves, or between two jobs.
            return cold.Running is null or { Source: TaskSource.Job };

        var job = cold.Jobs[run.Job];
        Category? column = job.Type switch
        {
            TaskType.JobMedic or TaskType.JobRepairRobot or TaskType.SplintJob or TaskType.FindAndRescueIfTheresBeds or TaskType.FindBedAndPutIn => Category.Medic,
            TaskType.JobBuilder => Category.Build,
            TaskType.UseTrainingDummy => Category.Train,
            TaskType.OperateAutomaticMachinery => Category.Haul,
            TaskType.OperateStorage => job.Site is { } to && world.Machines.Find(to) is { Data: { IsStorageBuilding: false, IsHauledAutomatic: false } } ? work.KindOf(world, to) : Category.Haul,
            TaskType.OperateMachinery => job.Site is { } at ? work.KindOf(world, at) : null,
            _ => null,      // another mod's
        };
        if (column is not { } busy || worker.PriorityOf(busy) == Priority.Off) return false;
        return own < worker.PriorityOf(busy) || own == worker.PriorityOf(busy) && busy == Category.Train;
    }

    void Begin(World world, Crew crew, Worker worker, CleanTrip trip)
    {
        _state.Trips[worker.Lasting] = trip;
        _notes.Remove(worker.Lasting);
        Next(trip, trip.Step, trip.Site);
        Go(world, crew, worker, trip);
    }

    #endregion

    #region Trips

    void Trip(World world, Crew crew, Worker worker, CleanTrip trip)
    {
        var cold = worker.Cold;
        if (worker.PriorityOf(Category.CleanUp) == Priority.Off || GearKeeper.Rests(worker))
        {
            Cancel(world, worker, trip, 0, "");
            return;
        }

        int slot = BodySlot(world, trip);
        var body = slot < 0 ? null : world.Characters.Cold(slot);
        bool lifted = body is not null && cold.Carrying == world.Characters.IdOf(slot);
        if (cold.Inventory is null || (lifted ? cold.Medical is { Incapacitated: true } or { Dead: true } || !cold.CarriedBy.IsNone : GearKeeper.Down(cold, false)))
        {
            Cancel(world, worker, trip, RestDown, "Could not go on");
            return;
        }
        var here = world.Characters.Next[worker.Slot].Position;
        if (cold.InCombat || GearKeeper.Enemies(world, _data!.Relations, crew.Faction, here)
            || body is not null && trip.Step == CleanStep.Strip && GearKeeper.Enemies(world, _data!.Relations, crew.Faction, world.Characters.Next[slot].Position))
        {
            Cancel(world, worker, trip, RestEnemies, "Enemies near");
            return;
        }

        bool ours = trip.Sent && cold.OrderQueue.Any(o => Ours(o, trip, world, slot));
        if (!ours && cold.OrderQueue.Front is { Row: not (TaskType.GetUp or TaskType.Aoeu or TaskType.StumbleTaskForced or TaskType.GetOutOfBed) })
        {
            Cancel(world, worker, trip, RestOrdered, "Given another order");
            return;
        }

        switch (trip.Step)
        {
            case CleanStep.Strip:
                // Rotted away, carried off by somebody, or a player is at it.
                if (body is null || !IsBody(world, slot) || PlayerAt(world, slot))
                {
                    TakeBack(world, worker, trip);
                    trip.Body = 0;
                    Onward(world, crew, worker, trip);
                    return;
                }
                if (Vector3.Distance(here, world.Characters.Next[slot].Position) < ArriveReach)
                {
                    TakeBack(world, worker, trip);
                    int home = At(world, crew).Home(worker);
                    if (home < 0) Finish(worker);
                    else if (Strip(world, crew, worker, slot, home) > 0) Onward(world, crew, worker, trip);
                    else if (Look(world, crew, worker, body, home) == State.Dressed && Destination(world, crew, worker) is null && !Unload(world, crew, worker, trip))
                        Cancel(world, worker, trip, RestFull, "Their pack is full");
                    else Onward(world, crew, worker, trip);
                    return;
                }
                break;

            case CleanStep.Store:
                bool arrived = trip.Sent && Vector3.Distance(here, trip.Goal) < ArriveReach
                    || world.SystemOf<ProductionSystem>()?.AtInventory(world, world.Characters.Next[worker.Slot], trip.Site) == true;
                if (arrived)
                {
                    TakeBack(world, worker, trip);
                    if (Drop(world, crew, worker, trip.Site) == 0 && Destination(world, crew, worker)?.Site == trip.Site) GiveUp(world, worker, trip, "No room for gear");
                    else Onward(world, crew, worker, trip);
                    return;
                }
                break;

            case CleanStep.Burn:
                if (body is null || !lifted && (!IsBody(world, slot) || PlayerAt(world, slot)))
                {
                    TakeBack(world, worker, trip);
                    Finish(worker);
                    return;
                }
                break;
        }

        if (_now - trip.Since > TripHours)
        {
            GiveUp(world, worker, trip, "Could not get there in time");
            return;
        }
        // Our order ended short of it (a shut gate ends it at once, and opens only for someone who walks up): a few more tries, a little apart.
        if (!ours && !(trip.Tries > 0 && _now - trip.Tried < RetryHours))
        {
            if (trip.Tries >= MostTries)
            {
                GiveUp(world, worker, trip, "Could not get there");
                return;
            }
            Go(world, crew, worker, trip);
            if (!_state.Trips.ContainsKey(worker.Lasting)) return;
        }
        worker.Claim(world, TripHours - (_now - trip.Since) + 0.1);
    }

    /// <summary>What comes after a step: away with what they hold, then back to the body for the rest, then burn it.</summary>
    void Onward(World world, Crew crew, Worker worker, CleanTrip trip)
    {
        if (_state.Loads.ContainsKey(worker.Lasting) && Destination(world, crew, worker) is { } to)
        {
            Next(trip, CleanStep.Store, to.Site);
            Go(world, crew, worker, trip);
            return;
        }

        int slot = BodySlot(world, trip), home = At(world, crew).Home(worker);
        if (slot >= 0 && home >= 0 && IsBody(world, slot) && !PlayerAt(world, slot))
        {
            var state = Look(world, crew, worker, world.Characters.Cold(slot)!, home);
            bool burn = state == State.Bare && At(world, crew).CorpseFurnace(home, world.Characters.Next[slot].Position, worker.Leaves) is not null;
            if (burn || state == State.Dressed)
            {
                Next(trip, burn ? CleanStep.Burn : CleanStep.Strip);
                Go(world, crew, worker, trip);
                return;
            }
        }
        Finish(worker);
    }

    void Next(CleanTrip trip, CleanStep step, string site = "") => (trip.Step, trip.Site, trip.Since, trip.Sent, trip.Tries) = (step, site, _now, false, 0);

    void Go(World world, Crew crew, Worker worker, CleanTrip trip)
    {
        var from = world.Characters.Next[worker.Slot].Position;
        int slot = BodySlot(world, trip);
        if (trip.Step == CleanStep.Burn)
        {
            if (slot < 0 || At(world, crew).CorpseFurnace(At(world, crew).Home(worker), from, worker.Leaves) is not { } furnace)
            {
                GiveUp(world, worker, trip, "");
                return;
            }
            trip.Site = furnace.Site;
            bool lifted = worker.Cold.Carrying == world.Characters.IdOf(slot);
            if (!lifted) world.GiveOrder(worker.Id, TaskType.LiftPersonPlayerOrder, world.Characters.IdOf(slot));
            world.GiveOrder(worker.Id, TaskType.FeedCorpseIntoMachine, site: furnace.Site, queued: !lifted);
        }
        else
        {
            var goal = trip.Step == CleanStep.Store ? world.SystemOf<ProductionSystem>()?.MachineGoal(world, trip.Site, from)
                : slot < 0 ? null : world.Characters.Next[slot].Position;
            if (goal is not { } to)
            {
                GiveUp(world, worker, trip, "Could not get there");
                return;
            }
            world.GiveOrder(worker.Id, TaskType.MoveCusOrdered, point: to);
            trip.Goal = worker.Cold.OrderQueue.Front is { Row: TaskType.MoveCusOrdered } order ? order.Point : to;
        }
        trip.Sent = true;
        trip.Tries++;
        trip.Tried = _now;
        worker.Claim(world, TripHours + 0.1);
    }

    static bool Ours(OrderEntry order, CleanTrip trip, World world, int body) => order.Row switch
    {
        TaskType.MoveCusOrdered => trip.Step != CleanStep.Burn && Vector3.Distance(order.Point, trip.Goal) < 1,
        TaskType.LiftPersonPlayerOrder => trip.Step == CleanStep.Burn && body >= 0 && order.Target == world.Characters.IdOf(body),
        TaskType.FeedCorpseIntoMachine => trip.Step == CleanStep.Burn && order.Site == trip.Site,
        _ => false,
    };

    /// <summary>Takes our orders back, and only ours: those a player queued behind them stay. A body they carry for us is laid down.</summary>
    static void TakeBack(World world, Worker worker, CleanTrip trip)
    {
        if (!trip.Sent) return;
        trip.Sent = false;
        var cold = worker.Cold;
        int slot = BodySlot(world, trip);
        if (cold.OrderQueue.Front is { } front && Ours(front, trip, world, slot))
        {
            if (cold.OrderQueue.All(o => Ours(o, trip, world, slot))) PlayerOrders.Stop(world, worker.Slot, cold);
            else
            {
                while (cold.OrderQueue.Front is { } next && Ours(next, trip, world, slot)) cold.OrderQueue.PopFront();
                TaskStart.End(world, worker.Slot, TaskEnd.Stopped);
            }
        }
        if (slot >= 0 && cold.Carrying == world.Characters.IdOf(slot) && cold.OrderQueue.Front is not { Row: TaskType.FeedCorpseIntoMachine })
            world.SystemOf<CarrySystem>()?.LetGo(world, worker.Slot);
    }

    void Finish(Worker worker)
    {
        _state.Trips.Remove(worker.Lasting);
        _notes.Remove(worker.Lasting);
        worker.EndClaim();
    }

    void Cancel(World world, Worker worker, CleanTrip trip, double rest, string note)
    {
        TakeBack(world, worker, trip);
        Finish(worker);
        RestFor(worker.Lasting, rest, note);
    }

    void GiveUp(World world, Worker worker, CleanTrip trip, string note)
    {
        if (trip.Body != 0) _state.Avoid[trip.Body] = _now + AvoidFailed;
        Cancel(world, worker, trip, RestFailed, note);
    }

    void RestFor(ulong who, double hours, string note)
    {
        if (hours > 0) _state.Resting[who] = _now + hours;
        if (note.Length > 0) _notes[who] = note;
    }

    #endregion
}
