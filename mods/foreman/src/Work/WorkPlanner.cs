using Foreman.Core;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>
/// The work side: reads the base (<see cref="BaseReader"/>), has <see cref="Planner"/> say who works where, and writes the job lists. It plans when
/// something was changed (<see cref="ClanState.WorkDue"/>), when someone's state did (knocked out, up again, back from an errand), when a hauler has
/// put their load away or someone was called back (<see cref="Recall"/>), and every few seconds for what the world did by itself. Adapted from Meitou Work Manager's WorkSystem (assets/LICENSE-sivert-io.md).
/// </summary>
sealed partial class WorkPlanner : IWork
{
    /// <summary>A multiple of <see cref="ForemanSystem.StepTicks"/>: 5 seconds at speed 1.</summary>
    const int PlanTicks = 150;
    /// <summary>How often, about once a game hour, someone clearly better takes a place over by itself.</summary>
    const int SwapTicks = PlanTicks * 22;

    readonly BaseReader _reader = new();
    readonly SortedDictionary<string, ClanMemory> _memory = new(StringComparer.Ordinal);
    readonly Dictionary<string, IReadOnlyList<StationRow>> _rows = new(StringComparer.Ordinal);
    /// <summary>For the window alone, not saved.</summary>
    readonly Dictionary<string, Why> _why = new(StringComparer.Ordinal);

    /// <summary>Plans made and job lists changed, for the test rig. Nothing is decided by them.</summary>
    public int Plans, Written;

    public int Version => Memories.Version;
    public void Write(BinaryWriter w) => Memories.Write(w, _memory);
    public void Read(BinaryReader r, int version)
    {
        Memories.Read(r, version, _memory);
        _why.Clear();
        _open.Clear();
        ForgetAlarms();
    }

    public byte[] FirstFill(World world, Worker worker) => Planner.FirstRow(BaseReader.Skills(worker.Cold), BaseReader.HasKit(worker.Cold));

    /// <summary>By person: the storages open to them at the last plan, for <see cref="PutAway"/> between two plans.</summary>
    readonly Dictionary<ulong, string[]> _open = [];

    public IReadOnlyList<StationRow> Stations(Crew crew) => _rows.GetValueOrDefault(crew.Clan) ?? [];

    public IReadOnlyList<Holdup> Holdups(Crew crew) => _why.GetValueOrDefault(crew.Clan)?.Causes ?? [];

    public IdleWhy Idle(Crew crew, ulong lasting) => _why.GetValueOrDefault(crew.Clan)?.Idle.GetValueOrDefault(lasting) ?? IdleWhy.None;

    public bool Outside(Crew crew, string site) => _memory.TryGetValue(crew.Clan, out var memory) && memory.Outside.Contains(site);

    /// <summary><see cref="ClanMemory.Outside"/> of a clan. Only read: asked from the game's parallel phases.</summary>
    public IEnumerable<string> Beyond(string clan) => _memory.TryGetValue(clan, out var memory) ? memory.Outside : [];

    public Category? KindOf(World world, string site) =>
        world.SystemOf<ProductionSystem>() is { } production && world.Machines.Find(site) is { } machine ? _reader.KindOf(production, machine) : null;

    public Ground GroundOf(World world, Crew crew)
    {
        // Only read, as in Optimize.
        var memory = _memory.GetValueOrDefault(crew.Clan) ?? new ClanMemory();
        var at = _reader.Read(world, crew, new(memory.Inside, StringComparer.Ordinal));
        return new Ground(world, crew, at, worker => BaseReader.Home(world, worker, at, memory.Homes.GetValueOrDefault(worker.Lasting, ""),
            memory.People.TryGetValue(worker.Lasting, out var held) ? held.Site : "") is { } home ? at.Outposts.Of(home) : -1);
    }

    /// <summary>A station the clan sends nobody to is no work of the base.</summary>
    public IReadOnlyDictionary<ulong, byte[]> Optimize(World world, Crew crew, IReadOnlyList<Worker> people, bool keep)
    {
        // Only read here: what is seen of the walls goes into a copy.
        var at = _reader.Read(world, crew, new(_memory.GetValueOrDefault(crew.Clan)?.Inside ?? [], StringComparer.Ordinal));
        var work = Planner.BaseWork(at.Stations.Where(s => s.Why != StationState.Outside && crew.State.Stations.GetValueOrDefault(s.Site, StationSetting.Default).Rule != StationRule.Off)
            .Select(s => (s.Category, s.Stat)));
        // Who is at a turret all day does no other work, so no 1 goes to them and their row stays.
        bool Gunner(Worker w) => w.PriorityOf(Category.Guard) == Priority.First && w.Data.Turret.Length > 0;
        var rows = Planner.TeamGrid([.. people.Where(w => !Gunner(w)).Select(w => new TeamMember(w.Lasting, w.Data.Priorities ?? new byte[Priority.Columns],
            w.Data.Emptied, BaseReader.Skills(w.Cold), BaseReader.HasKit(w.Cold), w.Data.Kept))], work, keep);
        foreach (var gunner in people.Where(Gunner)) rows[gunner.Lasting] = gunner.Data.Priorities!;
        return rows;
    }

    public void Step(World world, Crew crew)
    {
        if (!_memory.TryGetValue(crew.Clan, out var memory)) _memory[crew.Clan] = memory = new ClanMemory();

        // Both, every step: each watches its own.
        bool called = Recall.Step(world, crew, memory) | Stall.Step(world, crew, memory);
        // And when someone went to a turret or left one (Watch, earlier in this step).
        called |= _posted;
        _posted = false;
        // A hauler stands a moment where they put their load down (15 ticks, longer than a step): in time to take the job off before the game sends
        // them for whatever is nearest next.
        bool due = called || crew.State.WorkDue || world.Tick % PlanTicks == 0
            || crew.Workers.Any(w => w.Cold is { Running.Row: TaskType.OperateStorage, HaulTo: not null, HaulSite: null, HaulItem: null }
                || !memory.People.TryGetValue(w.Lasting, out var held) || held.State != BaseReader.StateOf(world, w));
        if (due) Plan(world, crew, memory);
        // Between two plans, those who carry left-overs are looked at every step: the second storage comes straight after the first, and nobody is
        // turned round halfway to a mine.
        else if (_seen.TryGetValue(crew.Clan, out var seen))
        {
            foreach (var worker in crew.Workers)
                if (memory.Laden.ContainsKey(worker.Lasting) && _open.TryGetValue(worker.Lasting, out var open) && !worker.Guarding
                    && BaseReader.StateOf(world, worker) == PersonState.Free)
                    PutAway.Step(world, worker, memory.Laden, open, seen);
        }
        // After a load the window has no rows until the next plan: they are read back from what was remembered, which changes nothing.
        else if (!_rows.ContainsKey(crew.Clan)) ReadBack(world, crew, memory);
    }

    void ReadBack(World world, Crew crew, ClanMemory memory) => Rows(world, crew,
        _seen[crew.Clan] = BaseReader.Judge(world, crew, _reader.Read(world, crew, new(memory.Inside, StringComparer.Ordinal)), memory), memory, Remembered(memory));

    void Plan(World world, Crew crew, ClanMemory memory)
    {
        var at = _reader.Read(world, crew, memory.Inside);
        // Until it can be told who of an old save works outside, every list stays as it is.
        if (!SettleWalls(crew, at, memory, out bool left))
        {
            ReadBack(world, crew, memory);
            return;
        }
        if (left) at = _reader.Read(world, crew, memory.Inside);
        at = _seen[crew.Clan] = BaseReader.Judge(world, crew, at, memory);
        foreach (var bar in memory.Barred.Where(b => b.Value <= world.GameHours).Select(b => b.Key).ToArray()) memory.Barred.Remove(bar);
        var settings = crew.State.Stations;

        var staffed = new SortedSet<string>(memory.People.Values.Where(h => h.State != PersonState.Out).Select(h => h.Site), StringComparer.Ordinal);
        staffed.UnionWith(memory.Harvest.Values);
        staffed.UnionWith(memory.Fills.Keys);
        var sites = new SortedSet<string>(at.Stations.Select(s => s.Site), StringComparer.Ordinal);
        foreach (string gone in memory.Shut.Keys.Where(k => !sites.Contains(k)).ToArray()) memory.Shut.Remove(gone);

        var stations = at.Stations.Select(s => new PlanStation(s.Site, s.Category, s.Stat, s.Seats, settings.GetValueOrDefault(s.Site, StationSetting.Default),
            // Outside the walls is at once: nobody finishes a shift out there.
            s.Why == StationState.Outside || Planner.Settle(memory.Shut, s.Site, s.Why, staffed.Contains(s.Site), world.GameHours) != StationState.Open,
            s.Food, s.Ripe, s.Empty, s.Room, s.Fillable, s.Cap, s.Ore, s.Walk, s.Need, s.Hands, s.FullStores)).ToArray();
        var input = new PlanInput(
            [.. crew.Workers.Select(w =>
            {
                string held = memory.People.TryGetValue(w.Lasting, out var was) ? was.Site : "";
                string? home = BaseReader.Home(world, w, at, memory.Homes.GetValueOrDefault(w.Lasting, ""), held);
                if (home is null) memory.Homes.Remove(w.Lasting);
                else memory.Homes[w.Lasting] = home;
                return BaseReader.Person(world, w, at, held, home is null ? -1 : at.Outposts.Of(home)) with
                {
                    Carries = w.Claimed(world) ? null : BaseReader.Carries(world, w, at), Leaves = w.Leaves,
                    Barred = [.. memory.Barred.Keys.Where(b => b.Id == w.Lasting).Select(b => new Job(b.Kind, b.Site))],
                };
            })], stations,
            [.. at.Stores.Select(s => s.Site)], [.. at.Autos.Select(s => s.Site)], crew.State.Settings, crew.State.WorkDue, BaseReader.Loads(world, crew, at),
            Calm: !crew.State.WorkDue && world.Tick % SwapTicks != 0, Feeds: [.. at.Work.Select(w => (w.Empty, w.Put is not null))]);
        var plan = Planner.Plan(input, memory);

        var next = plan.Memory;
        next.Keep(memory);
        foreach (var station in at.Stations)
        {
            if (station.Why is StationState.NoRoom or StationState.NoInput) next.Short[station.Site] = station.Why;
            next.Need[station.Site] = (byte)station.Need;
        }
        next.Outside.UnionWith(at.Holding.Where(s => s.Outside).Select(s => s.Machine.Site)
            .Concat(at.Stores.Where(s => s.Outside).Select(s => s.Site))
            .Concat(at.Stations.Where(s => s.Outside).Select(s => s.Site))
            .Concat(at.Autos.Where(s => s.Outside).Select(s => s.Site)));
        // Someone Foreman still has but who is away keeps their place to come back to.
        foreach (var (id, held) in memory.People)
            if (!next.People.ContainsKey(id) && crew.State.People.GetValueOrDefault(id) is { Original: not null, Excluded: false })
                next.People[id] = held with { State = PersonState.Out };
        foreach (var (id, home) in memory.Homes)
            if (next.People.ContainsKey(id)) next.Homes[id] = home;
        // Without regions (just loaded) what was seen of the walls stays.
        if (!at.Outposts.Ready)
            foreach (var (home, marks) in memory.Walls) next.Walls[home] = marks;
        else
            foreach (string home in next.Homes.Values)
                if (at.Outposts.Of(home) is >= 0 and var outpost && at.Outposts.Marks(outpost) is { Length: > 0 } marks) next.Walls[home] = marks;
        // So are the machine they fill and the farm they help with, unless someone else has taken that over.
        bool Away(ulong id) => next.People.TryGetValue(id, out var held) && held.State == PersonState.Out;
        foreach (var (id, site) in memory.Harvest)
            if (Away(id)) next.Harvest.TryAdd(id, site);
        foreach (var (site, id) in memory.Fills)
            if (Away(id)) next.Fills.TryAdd(site, id);
        _memory[crew.Clan] = next;

        foreach (var worker in crew.Workers)
            if (plan.Jobs.TryGetValue(worker.Lasting, out var list) && worker.SetJobs(world, WithTurret(worker, Entries(worker.Cold, list), worker.Data.Posted))) Written++;

        foreach (var (id, load) in memory.Laden)
            if (next.People.ContainsKey(id)) next.Laden[id] = load;
        for (int p = 0; p < crew.Workers.Count; p++)
        {
            string[] open = [.. at.Stores.Where((_, k) => input.People[p].Stores[k]).Select(s => s.Site)];
            _open[crew.Workers[p].Lasting] = open;
            if (input.People[p].State == PersonState.Free && !crew.Workers[p].Guarding) PutAway.Step(world, crew.Workers[p], next.Laden, open, at);
        }

        Plans++;
        crew.State.WorkDue = false;
        Rows(world, crew, at, next, plan.Workers);

        if (!_why.TryGetValue(crew.Clan, out var why)) _why[crew.Clan] = why = new Why();
        why.Update(_rows[crew.Clan], [.. Why.Unplaced(input, plan).Where(p => crew.Find(p.Id) is { } worker && !Busy(world, worker))], world.GameHours);
    }

    /// <summary>At something that needs no station: an order, a fight, building, treating, carrying, or in bed.</summary>
    static bool Busy(World world, Worker worker) => worker.Guarding || worker.Cold.OrderQueue.Count > 0 || worker.Cold.InCombat
        || (CharacterTask)world.Characters.Next[worker.Slot].Task is CharacterTask.Build or CharacterTask.Dismantle or CharacterTask.Treat
            or CharacterTask.DeliverMaterials or CharacterTask.FetchMaterials or CharacterTask.Haul or CharacterTask.Rest or CharacterTask.Sleep;

    /// <summary>
    /// For a save of before 0.3.0 (<see cref="Planner.Settled"/>), by the station each person is remembered at, people away included. False: that
    /// cannot be told yet, the game having no walled regions for a while after a load (a rock would count as outside on a guess), so nothing is settled.
    /// </summary>
    /// <param name="left">True when someone may now leave: the base has to be read again.</param>
    static bool SettleWalls(Crew crew, Base at, ClanMemory memory, out bool left)
    {
        left = false;
        var unset = crew.State.People.Where(p => p.Value.Walls == WallRule.Unset).ToList();
        if (unset.Count == 0) return true;

        bool all = crew.State.Settings.HasFlag(BaseSettings.OutsideWalls);
        if (!all && !at.Outposts.Ready) return false;
        var outside = at.Stations.Where(s => s.Outside).Select(s => s.Site).ToHashSet(StringComparer.Ordinal);
        foreach (var (id, person) in unset)
        {
            person.Walls = Planner.Settled(all, memory.People.TryGetValue(id, out var held) ? held.Site : "", outside);
            left |= person.Walls == WallRule.Leave;
        }
        crew.State.Settings &= BaseSettings.Known;
        return true;
    }

    static SortedDictionary<string, List<ulong>> Remembered(ClanMemory memory)
    {
        var workers = new SortedDictionary<string, List<ulong>>(StringComparer.Ordinal);
        void Add(string site, ulong id)
        {
            if (!workers.TryGetValue(site, out var list)) workers[site] = list = [];
            if (!list.Contains(id)) list.Add(id);
        }
        foreach (var (id, held) in memory.People)
            if (held.State != PersonState.Out && held.Site.Length > 0) Add(held.Site, id);
        bool Here(ulong id) => !memory.People.TryGetValue(id, out var held) || held.State != PersonState.Out;
        foreach (var (id, site) in memory.Harvest)
            if (Here(id)) Add(site, id);
        foreach (var (site, id) in memory.Fills)
            if (Here(id)) Add(site, id);
        return workers;
    }

    void Rows(World world, Crew crew, Base at, ClanMemory memory, SortedDictionary<string, List<ulong>> workers)
    {
        var ids = crew.Workers.ToDictionary(w => w.Lasting, w => w.Id);
        _rows[crew.Clan] = [.. at.Stations.Select(s =>
        {
            var setting = crew.State.Stations.GetValueOrDefault(s.Site, StationSetting.Default);
            var state = setting.Rule == StationRule.Off ? StationState.SwitchedOff
                : s.Why == StationState.Outside ? StationState.Outside
                : memory.Shut.TryGetValue(s.Site, out double since) && world.GameHours - since >= Planner.CloseDelayHours ? s.Why : StationState.Open;
            return new StationRow(s.Site, s.Name, s.Category, setting, s.Seats, state,
                [.. (workers.GetValueOrDefault(s.Site) ?? []).Where(ids.ContainsKey).Select(id => ids[id])])
            { Item = state is StationState.NoRoom or StationState.NoInput or StationState.BillsMet ? s.Item : "", ResumeAt = s.ResumeAt };
        })];
    }

    /// <summary>
    /// The planner's list as job entries, below any other mod's jobs they have now, which stay as they are and in their order. An entry they have
    /// already is handed back as it is, with whatever the game or the player set on it (the saved handle, a haul reach), so an unchanged plan changes
    /// nothing.
    /// </summary>
    static List<PermaJob> Entries(CharacterCold cold, List<Job> jobs) => [.. cold.Jobs.Where(JobWriter.IsKept), .. jobs.Select(job =>
    {
        var type = job.Kind switch
        {
            JobKind.Medic => TaskType.JobMedic,
            JobKind.RepairRobot => TaskType.JobRepairRobot,
            JobKind.Splint => TaskType.SplintJob,
            JobKind.Rescue => TaskType.FindAndRescueIfTheresBeds,
            JobKind.PutInBed => TaskType.FindBedAndPutIn,
            JobKind.Build => TaskType.JobBuilder,
            JobKind.Operate => TaskType.OperateMachinery,
            JobKind.Train => TaskType.UseTrainingDummy,
            JobKind.Auto => TaskType.OperateAutomaticMachinery,
            _ => TaskType.OperateStorage,
        };
        string? site = job.Site.Length > 0 ? job.Site : null;
        return cold.Jobs.Find(j => j.Type == type && j.Site == site && j.Character.IsNone)
            ?? (site is null ? PermaJob.Untargeted(type) : new PermaJob(type, site));
    })];
}
