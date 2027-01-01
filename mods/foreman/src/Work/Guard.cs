using System.Numerics;
using Foreman.Core;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Aggro;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>
/// The Guard column. Every step: each outpost's alarm, who has which turret (<see cref="Person.Turret"/>), and the
/// game's own Turret guard job on top of the list of those at one or called to one (<see cref="Person.Posted"/>). The rest of their list is not touched.
/// </summary>
sealed partial class WorkPlanner
{
    /// <summary>For how many game hours an alarm goes on after the last look that found enemies.</summary>
    const double AlarmHours = 0.2;
    /// <summary>Someone this near a station, storage or turret of an outpost is at it; further off they are on the road.</summary>
    const float AtOutpost = 1500;

    // Neither saved nor hashed: the base as it was last read, and each alarm's last hour by a building of its outpost; the next look finds both anew.
    readonly Dictionary<string, Base> _seen = new(StringComparer.Ordinal);
    readonly Dictionary<string, SortedDictionary<string, double>> _rung = new(StringComparer.Ordinal);
    // For the window alone.
    readonly HashSet<ulong> _alarmed = [], _without = [];
    /// <summary>Set by <see cref="Watch"/> when a list's turret job came or went; <see cref="Step"/> of the same tick plans.</summary>
    bool _posted;

    void ForgetAlarms()
    {
        _seen.Clear();
        _rung.Clear();
        _alarmed.Clear();
        _without.Clear();
    }

    public (string Turret, bool Alarm, bool NoTurret) PostOf(World world, Worker worker)
    {
        string site = worker.Data.Posted;
        var built = site.Length > 0 ? world.Buildings.Find(site) : null;
        string name = built?.CustomName is { Length: > 0 } own ? own : built?.Name is { Length: > 0 } called ? called : "";
        return (name, _alarmed.Contains(worker.Lasting), _without.Contains(worker.Lasting));
    }

    static bool IsTurretJob(PermaJob job) => job.Type == TaskType.ManATurretPlayerJob;

    public void Watch(World world, Crew crew, Action<Worker> drop)
    {
        foreach (var worker in crew.Workers)
        {
            _alarmed.Remove(worker.Lasting);
            _without.Remove(worker.Lasting);
        }
        // A clan that guards nothing costs nothing.
        if (!crew.Workers.Any(w => w.PriorityOf(Category.Guard) != Priority.Off || w.Guarding || w.Cold.Jobs.Exists(IsTurretJob))) return;

        if (!_memory.TryGetValue(crew.Clan, out var memory)) _memory[crew.Clan] = memory = new ClanMemory();
        if (!_seen.TryGetValue(crew.Clan, out var at)) _seen[crew.Clan] = at = _reader.Read(world, crew, new(memory.Inside, StringComparer.Ordinal));
        if (!_rung.TryGetValue(crew.Clan, out var rung)) _rung[crew.Clan] = rung = new(StringComparer.Ordinal);
        Listen(world, crew, at, rung);

        var given = GivenByHand(world, crew);
        var homes = crew.Workers.ToDictionary(w => w.Lasting, w => BaseReader.Home(world, w, at, memory.Homes.GetValueOrDefault(w.Lasting, ""),
            memory.People.TryGetValue(w.Lasting, out var held) ? held.Site : "") is { } home ? at.Outposts.Of(home) : -1);
        var posts = ShareOut(world, crew, at, homes, given);

        foreach (var worker in crew.Workers)
        {
            var person = worker.Data;
            int home = homes[worker.Lasting];
            byte level = worker.PriorityOf(Category.Guard);
            bool alarm = home >= 0 && rung.TryGetValue(at.Outposts.Key(home), out double until) && until > world.GameHours;
            if (alarm && level != Priority.Off) _alarmed.Add(worker.Lasting);

            string site = level == Priority.First || alarm ? posts.GetValueOrDefault(worker.Lasting, "") : "";
            if (site.Length == 0 && person.Posted.Length == 0 && !worker.Cold.Jobs.Exists(IsTurretJob)) continue;
            if (site.Length > 0 && worker.Claimed(world)) drop(worker);
            // Still claimed: the list cannot be written, and what is on it stays known as it was.
            if (worker.Claimed(world)) continue;

            var wanted = WithTurret(worker, worker.Cold.Jobs, site);
            if (!wanted.SequenceEqual(worker.Cold.Jobs) && worker.SetJobs(world, wanted)) Written++;
            if (person.Posted == site) continue;
            person.Posted = site;
            _posted = true;
        }
    }

    /// <summary>Rings an outpost's alarm while a person of the clan who is there, conscious, senses enemies: anyone's squad, managed or not.</summary>
    static void Listen(World world, Crew crew, Base at, SortedDictionary<string, double> rung)
    {
        if (world.SystemOf<AggroSystem>() is not { } aggro) return;

        foreach (var (_, slot, cold) in People(world, crew))
        {
            if (cold.Medical is { Unconscious: true } || aggro.SensesOf(slot) is not { Enemies: > 0 }) continue;

            var here = world.Characters.Next[slot].Position;
            var near = (Outpost: -1, Distance: AtOutpost * AtOutpost);
            void Spot(Vector3 spot, int outpost)
            {
                if (Vector3.DistanceSquared(here, spot) is var d && d < near.Distance) near = (outpost, d);
            }
            foreach (var s in at.Stations) Spot(s.At, s.Outpost);
            foreach (var t in at.Turrets) Spot(t.At, t.Outpost);
            foreach (var s in at.Stores) Spot(s.At, s.Outpost);
            foreach (var s in at.Autos) Spot(s.At, s.Outpost);
            if (near.Outpost >= 0) rung[at.Outposts.Key(near.Outpost)] = world.GameHours + AlarmHours;
        }
    }

    /// <summary>The clan's people who are here and alive, in any squad; no animals.</summary>
    static IEnumerable<(CharacterId Id, int Slot, CharacterCold Cold)> People(World world, Crew crew)
    {
        foreach (var squad in world.Squads.All)
        {
            if (squad.Faction != crew.Faction.Index) continue;
            foreach (var id in squad.Members)
                if (world.Characters.TryResolveNext(id, out int slot) && world.Characters.Cold(slot) is { IsPlayer: true, Departed: false } cold
                    && cold.Medical is not { Dead: true } && !world.Offline.Frozen(cold.Faction) && !SquadRegistry.IsAnimal(cold))
                    yield return (id, slot, cold);
        }
    }

    /// <summary>
    /// The turret jobs a player gave (Shift and right-click on a turret): that turret is theirs from now, and an empty Guard becomes a 4. A turret job
    /// is a player's when it is not on the turret Taskmaster put on the list. Returns who has one.
    /// </summary>
    static HashSet<ulong> GivenByHand(World world, Crew crew)
    {
        var given = new HashSet<ulong>();
        foreach (var worker in crew.Workers)
        {
            var person = worker.Data;
            var listed = worker.Cold.Jobs.Where(j => IsTurretJob(j) && j.Site is not null && j.Site != person.Posted && IsTurretOf(world, crew, j.Site))
                .Select(j => j.Site!).ToList();
            if (listed.Count == 0) continue;

            if (!listed.Contains(person.Turret))
            {
                person.Turret = listed[^1];
                given.Add(worker.Lasting);
                crew.State.WorkDue = true;
            }
            if (worker.PriorityOf(Category.Guard) != Priority.Off || person.Priorities is not { } grid) continue;

            person.Priorities = [.. grid];
            person.Priorities[(int)Category.Guard] = Priority.Last;
            person.Emptied &= ~(1 << (int)Category.Guard);
            crew.State.WorkDue = true;
        }
        return given;
    }

    static bool IsTurretOf(World world, Crew crew, string site) => world.Machines.Find(site) is { } machine
        && machine.Data.Function == ObjectRanges.TurretFunction && world.Buildings.Find(site) is { } building && building.Owner == crew.Faction.Index;

    /// <summary>Finished, the clan's and working, as it is now.</summary>
    static bool Usable(World world, Crew crew, ProductionSystem production, string site) =>
        world.Buildings.Find(site) is { Complete: true, Destroyed: false, Stowed: false, Hibernated: false } building && building.Owner == crew.Faction.Index
        && !world.Players.InnRentals.IsBlockedFor(building.Id, crew.Faction.Index) && world.Machines.Find(site) is { } m && m.Health * m.ProductionMult > 0
        && production.MachinePowered(world, m) && (m.PowerOn || !m.Data.IsConsumer);

    /// <summary>
    /// One person a turret, one turret a person, at their own outpost: whoever has one keeps it (one a player just gave comes first), then the 1s choose,
    /// then the lower numbers, each the nearest. Who is down, asleep, away or without a working arm gets none now, but theirs stays noted for when they
    /// are back, unless someone else has it by then. Returns who has which.
    /// </summary>
    Dictionary<ulong, string> ShareOut(World world, Crew crew, Base at, Dictionary<ulong, int> homes, HashSet<ulong> given)
    {
        var production = world.SystemOf<ProductionSystem>()!;
        var turrets = at.Turrets.Where(t => Usable(world, crew, production, t.Site)).ToList();

        // What anyone Taskmaster does not manage mans or has as a job is taken.
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var managed = crew.Workers.Select(w => w.Id).ToHashSet();
        foreach (var (id, _, cold) in People(world, crew))
        {
            if (managed.Contains(id) || crew.State.People.GetValueOrDefault(cold.LastingId.Value) is { Original: not null, Excluded: false }) continue;
            if (cold.Gunning is { } manned) taken.Add(manned);
            foreach (var job in cold.Jobs)
                if (IsTurretJob(job) && job.Site is { } site) taken.Add(site);
        }

        var guards = crew.Workers.Where(w => w.PriorityOf(Category.Guard) != Priority.Off && homes[w.Lasting] >= 0 && !BaseReader.Down(w)
                && ConstructionSystem.HasWorkingArm(w.Cold))
            .OrderBy(w => w.PriorityOf(Category.Guard)).ThenBy(w => w.Lasting).ToList();
        var theirs = new Dictionary<ulong, string>();
        foreach (var worker in guards.OrderBy(w => given.Contains(w.Lasting) ? 0 : 1))
        {
            string had = worker.Data.Turret;
            if (had.Length > 0 && turrets.Any(t => t.Site == had && t.Outpost == homes[worker.Lasting]) && taken.Add(had)) theirs[worker.Lasting] = had;
        }
        // The turrets of those who are out just now go last.
        var noted = crew.State.People.Where(p => !guards.Exists(w => w.Lasting == p.Key)).Select(p => p.Value.Turret).ToHashSet(StringComparer.Ordinal);
        foreach (var worker in guards)
        {
            if (theirs.ContainsKey(worker.Lasting)) continue;

            var here = world.Characters.Next[worker.Slot].Position;
            var free = turrets.Where(t => t.Outpost == homes[worker.Lasting] && !taken.Contains(t.Site))
                .OrderBy(t => noted.Contains(t.Site)).ThenBy(t => Vector3.DistanceSquared(here, t.At)).ThenBy(t => t.Site, StringComparer.Ordinal).FirstOrDefault();
            if (free is not null)
            {
                taken.Add(free.Site);
                theirs[worker.Lasting] = free.Site;
            }
            else if (worker.PriorityOf(Category.Guard) == Priority.First) _without.Add(worker.Lasting);
        }
        foreach (var (id, person) in crew.State.People)
        {
            if (theirs.TryGetValue(id, out string? site)) person.Turret = site;
            else if (person.Priorities is not { } grid || grid[(int)Category.Guard] == Priority.Off || taken.Contains(person.Turret)) person.Turret = "";
        }
        return theirs;
    }

    /// <summary>
    /// <paramref name="jobs"/> with no turret job but the one on <paramref name="site"/> ("": none), which goes on top: behind other mods' jobs and,
    /// for someone whose Medic is 1, behind the medic jobs.
    /// </summary>
    static List<PermaJob> WithTurret(Worker worker, IReadOnlyList<PermaJob> jobs, string site)
    {
        var list = jobs.Where(j => !IsTurretJob(j)).ToList();
        if (site.Length == 0) return list;

        bool medic = worker.PriorityOf(Category.Medic) == Priority.First;
        int at = 0;
        while (at < list.Count && (JobWriter.IsKept(list[at]) || medic && Recall.KindOf(list[at].Type)
            is JobKind.Medic or JobKind.RepairRobot or JobKind.Splint or JobKind.Rescue or JobKind.PutInBed)) at++;
        list.Insert(at, worker.Cold.Jobs.Find(j => IsTurretJob(j) && j.Site == site) ?? new PermaJob(TaskType.ManATurretPlayerJob, site));
        return list;
    }
}
