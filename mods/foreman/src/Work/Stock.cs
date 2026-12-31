using System.Numerics;
using System.Reflection;
using Foreman.Core;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>What the base has and lacks: which stations have nowhere to put their goods or nothing to make them from, how short it is of what each
/// makes, and what waits to be hauled. For the plan and the window's rows only; writes nothing.</summary>
sealed partial class BaseReader
{
    /// <summary>More units than any storage takes, to see how many one does.</summary>
    const int Probe = 100_000;

    /// <summary>As the game has it (Machine.IsEmptyInput, which 0.53.0 has not): none waiting and none left of the one taken.</summary>
    static bool Spent(InputSlot input) => input.Rate > 0 && input.Count == 0 && input.Level <= 0.001f;

    /// <summary>
    /// The input that keeps them from working the machine (<see cref="Planner.Stops"/>); null when none does. What the game would fetch is asked of
    /// its own finder, so what lies out of its range, in a building like the machine or kept from them counts as nowhere.
    /// </summary>
    static string? Stops(World world, Worker worker, Machine m, int outpost, Outposts outposts)
    {
        // A ripe farm is harvested without water.
        if (!Sources.Known || m.Farm is { Status: FarmStatus.Harvest or FarmStatus.OutputFull }) return null;
        var production = world.SystemOf<ProductionSystem>()!;
        if (production.Site(world, m.Site) is not { } machine) return null;

        var pack = worker.Cold.Inventory;
        var inputs = new List<Unstocked>(m.Inputs.Length);
        foreach (var input in m.Inputs)
        {
            if (input.Idle || input.Rate <= 0 || input.Count > 0) continue;
            bool carried = pack is not null
                && (pack.Items.Any(i => i.Record == input.Item) || pack.Backpack?.Contents?.Items.Any(i => i.Record == input.Item) == true);
            var from = Fetch.Nowhere;
            if (!carried && Sources.For(production, world, machine, input.Item, worker.Cold) is { } source)
                from = production.Site(world, source) is { } at && outposts.Beyond(at.Position, outpost) ? Fetch.Beyond : Fetch.Inside;
            inputs.Add(new Unstocked(input.Item, Spent(input), carried, from));
        }
        return inputs.Count == 0 ? null : Planner.Stops(inputs, worker.Leaves);
    }

    /// <returns>The base with <see cref="StationState.NoRoom"/>, <see cref="StationState.NoInput"/>, <see cref="Spot.Need"/> and
    /// <see cref="Base.Work"/> filled in.</returns>
    public static Base Judge(World world, Crew crew, Base at, ClanMemory memory)
    {
        var items = world.SystemOf<ProductionSystem>()!.Items;
        var carried = new Dictionary<string, int>(StringComparer.Ordinal);
        var packed = new Dictionary<ulong, ItemInstance[]>();
        foreach (var worker in crew.Workers)
            if (worker.Cold.Inventory is { } pack)
                foreach (var item in packed[worker.Lasting] = [.. pack.Items.Concat(pack.Backpack?.Contents?.Items ?? [])])
                    carried[item.Record] = carried.GetValueOrDefault(item.Record) + item.Quantity;

        // Where someone who may leave the walls lives, what lies outside them counts for the stations inside too (-1: not known where).
        var leavers = crew.Workers.Where(w => w.Leaves).Select(w => memory.Homes.TryGetValue(w.Lasting, out var home) ? at.Outposts.Of(home) : -1).ToHashSet();
        bool Wide(int outpost, bool outside) => outside || leavers.Contains(outpost) || leavers.Contains(-1);

        // Whether a storage is closed to the clan for an item (BaseReader.Forbidden), asked once each a plan: it goes through other mods' hooks.
        var anyone = Anyone(crew);
        var closed = new Dictionary<(string Site, StorageUse Use, string Record), bool>();
        bool Closed(string site, StorageUse use, string record) => closed.TryGetValue((site, use, record), out bool known) ? known
            : closed[(site, use, record)] = Forbidden(world, anyone, site, use, record);

        // How much of an item an outpost's storages have, how much more they take, and whether any takes it at all. One closed to taking out holds no
        // stock; one closed to putting in has no room and does not take it.
        var stock = new Dictionary<(int Outpost, bool Wide, string Record), (int Stored, int Room, bool Accepted)>();
        (int Stored, int Room, bool Accepted) InStores(int outpost, bool wide, string record)
        {
            if (stock.TryGetValue((outpost, wide, record), out var known)) return known;
            int stored = 0, room = 0;
            bool accepted = false;
            foreach (var (store, _, own, outside) in at.Holding)
            {
                if (own != outpost || outside && !wide) continue;
                // Nobody takes a machine's goods to a general chest or fetches from one (ProductionSystem.TakesOutput, NearestSource).
                if (!store.Data.IsStorageBuilding) continue;
                int holds = 0;
                foreach (var item in store.Storage!.Items)
                    if (item.Record == record && item.Section == "main") holds += item.Quantity;
                if (holds > 0 && !Closed(store.Site, StorageUse.Take, record)) stored += holds;
                if (store.Closed || items.Create(record, Probe) is not { } load || !store.Data.Accepts(record, load.Type)
                    || Closed(store.Site, StorageUse.Put, record)) continue;
                accepted = true;
                room += store.Storage!.Copy().Add(load) ? Probe : Probe - load.Quantity;
            }
            return stock[(outpost, wide, record)] = (stored, room, accepted);
        }

        // What waits of an item in the machines of an outpost.
        (int Count, bool Full) Supplied(int outpost, bool wide, string record, string except)
        {
            int count = 0;
            bool full = false;
            foreach (var other in at.Suppliers)
            {
                if (other.Outpost != outpost || other.Machine.Site == except || other.Outside && !wide) continue;
                if (other.Machine.Output is { } made && made.Recipe.Item == record)
                {
                    count += made.Count;
                    full |= made.Full;
                }
                if (other.Machine.Craft is { } bench) count += bench.Done.Where(d => d.Record == record).Sum(d => d.Quantity);
            }
            return (count, full);
        }

        // How much of it the machines at work there still take in.
        int Inputs(int outpost, bool wide, string record, string except)
        {
            var sites = at.Stations.Where(s => s.Outpost == outpost && (wide || !s.Outside) && s.Why == StationState.Open
                    && crew.State.Stations.GetValueOrDefault(s.Site, StationSetting.Default).Rule != StationRule.Off).Select(s => s.Site)
                .Concat(at.Autos.Where(a => a.Outpost == outpost && (wide || !a.Outside)).Select(a => a.Site));
            return sites.Where(site => site != except).Sum(site => world.Machines.Find(site)?.Inputs.Where(i => i.Takes(record)).Sum(i => i.FillRoom) ?? 0);
        }

        // What those at a station, or about to fill it, have with them. What others carry reaches it by no job of theirs.
        int WithItsOwn(string site, string record) => crew.Workers
            .Where(w => w.Cold.OperateSite == site || memory.People.TryGetValue(w.Lasting, out var held) && held.Site == site
                || memory.Fills.GetValueOrDefault(site) == w.Lasting || memory.Harvest.GetValueOrDefault(w.Lasting) == site)
            .Sum(w => packed.GetValueOrDefault(w.Lasting)?.Where(i => i.Record == record).Sum(i => i.Quantity) ?? 0);

        // The input that is spent with none to fetch; null: it has them all.
        string? Lacks(Machine m, int outpost, bool wide, StationState was)
        {
            // A ripe farm is harvested without water.
            if (m.Farm is { Status: FarmStatus.Harvest or FarmStatus.OutputFull }) return null;

            // Nobody could work it: shut until somebody can.
            string? stopped = null;
            foreach (var worker in crew.Workers)
            {
                if (worker.Guarding && worker.PriorityOf(Category.Guard) == Priority.First) continue;
                stopped = Stops(world, worker, m, outpost, at.Outposts);
                if (stopped is null) break;
            }
            if (stopped is not null) return stopped;

            foreach (var input in m.Inputs)
            {
                if (!Spent(input)) continue;
                var (count, full) = Supplied(outpost, wide, input.Item, m.Site);
                int have = InStores(outpost, wide, input.Item).Stored + count + WithItsOwn(m.Site, input.Item);
                if (Planner.NoInput(was == StationState.NoInput, have, input.Recipe.Capacity, full)) return input.Item;
            }
            return null;
        }

        // The storages there that take it and that a "Hauling to" job may be given for (one another mod runs is not), the nearest to that spot first.
        string[] Takers(Spot spot, bool wide, string record) => [.. at.Stores
            .Where(s => s.Outpost == spot.Outpost && (wide || !s.Outside) && ProductionSystem.InFinderRange(s.At, spot.At)
                && world.Machines.Find(s.Site) is { Closed: false } store && items.Create(record, 1) is { } unit && store.Data.Accepts(record, unit.Type)
                && !Closed(s.Site, StorageUse.Put, record))
            .OrderBy(s => Vector3.DistanceSquared(s.At, spot.At)).ThenBy(s => s.Site, StringComparer.Ordinal).Select(s => s.Site)];

        // What it makes that has nowhere to go; null: it has room.
        string? Stuck(Machine m, Spot spot, bool wide, bool was)
        {
            int outpost = spot.Outpost;
            if (m.Craft is { } bench)
            {
                if (bench.Done is not [var done, ..] || !ProductionSystem.CraftFull(bench)) return null;
                var (has, takes, _) = InStores(outpost, wide, done.Record);
                takes += Inputs(outpost, wide, done.Record, m.Site);
                return Planner.NoRoom(was, 1, 1, takes, has + takes) ? done.Record : null;
            }
            if (m.Data.IsProductless || m.Output is not { } output || items.Create(output.Recipe.Item, 1) is not { } unit) return null;
            string record = output.Recipe.Item;
            bool waits = Takers(spot, wide, record).Length > 0;
            // A farm is watered and tended with a full output; only its harvest finds no room. The farm says so itself only once someone has tried,
            // and nobody does who leaves the goods there (JobKind.Wait).
            if (m.Farm is { Status: not FarmStatus.OutputFull } farm && !((was || waits) && farm.Status == FarmStatus.Harvest)) return null;
            var (stored, room, accepted) = InStores(outpost, wide, record);
            bool packRoom = accepted || crew.Workers.Any(w => StateOf(world, w) == PersonState.Free && w.Cold.Inventory?.HasRoomFor(unit) == true);
            return Planner.Clogged(was, output.Count, output.Recipe.Capacity, accepted, stored, room, Inputs(outpost, wide, record, m.Site),
                stored + Supplied(outpost, wide, record, "").Count, carried.GetValueOrDefault(record), packRoom, waits) ? record : null;
        }

        // For each thing made there that no storage has room for, the storages that take it, nearest first (PlanStation.FullStores).
        string[][]? FullStores(Machine m, Spot spot, bool wide)
        {
            IEnumerable<string> made = m.Craft is { } bench
                    ? bench.Done.Select(d => d.Record).Concat(bench.NextCraft is { } next ? [next.Option.Item] : [])
                : m.Output is { } output && !m.Data.IsProductless ? [output.Recipe.Item] : [];
            string[][] full = [.. made.Distinct().Where(record => InStores(spot.Outpost, wide, record) is { Accepted: true, Room: 0 })
                .Select(record => Takers(spot, wide, record)).Where(sites => sites.Length > 0)];
            return full.Length > 0 ? full : null;
        }

        Spot Judged(Spot spot)
        {
            if (world.Machines.Find(spot.Site) is not { } m) return spot;

            int need = 1, hands = 0;
            bool wide = Wide(spot.Outpost, spot.Outside);
            if (m.Craft is null && m.Farm is null && !m.Data.IsResearch && !m.Data.IsTraining && m.Output is { } output)
            {
                var (stored, room, accepted) = InStores(spot.Outpost, wide, output.Recipe.Item);
                if (stored + room > 0) need = Planner.Need((float)stored / (stored + room), memory.Need.TryGetValue(spot.Site, out byte was) ? was : -1);
                // With no room in storage (less than half an output, where NoRoom opens) it only fills its own: work for one.
                if (accepted && room * 2 < output.Recipe.Capacity) hands = 1;
            }
            var why = spot.Why;
            string item = spot.Item;
            if (why == StationState.Open)
            {
                var before = memory.Short.GetValueOrDefault(spot.Site);
                if (Lacks(m, spot.Outpost, wide, before) is { } gone) (why, item) = (StationState.NoInput, gone);
                else if (Stuck(m, spot, wide, before == StationState.NoRoom) is { } stuck) (why, item) = (StationState.NoRoom, stuck);
            }
            if (m is { Farm: { } farm, Data.Farm: { } crop })
            {
                if (farm.Status is not (FarmStatus.Harvest or FarmStatus.OutputFull))
                {
                    // Between harvests there is only water to bring, for one, once it is gone. Placed there otherwise, people would
                    // count as busy with nothing to do. One in either case: none would read as every seat (PlanStation.Hands), and people
                    // would be called in just after the harvest and sent back.
                    if (!m.Inputs.Any(Spent) && why == StationState.Open) why = StationState.NothingToDo;
                    hands = 1;
                }
                // One plant after another, at the pace of someone of plain skill (ProductionSystem.HarvestStep).
                else if (crop.HarvestRate > 0) hands = Planner.HandsFor(24.0 * (farm.Plants.Length - farm.Harvested) / crop.HarvestRate);
            }
            return spot with { Why = why, Item = item, Need = need, Hands = hands, FullStores = FullStores(m, spot, wide) };
        }

        // What there is to do at an automatic machine: the game calls people to one as soon as it holds a single unit.
        (string? Take, string? Put, bool Empty) Doing((string Site, Vector3 At, int Outpost, bool Outside) auto)
        {
            if (world.Machines.Find(auto.Site) is not { } m) return (null, null, false);

            bool wide = Wide(auto.Outpost, auto.Outside);
            string? take = null;
            if (m.Output is { Count: > 0 } output && items.Create(output.Recipe.Item, 1) is { } unit)
            {
                float nearest = float.MaxValue;
                foreach (var (store, where, own, outside) in at.Holding)
                    if (own == auto.Outpost && (wide || !outside) && !store.Closed && store.Data.IsStorageBuilding && store.Data.Accepts(unit.Record, unit.Type) && store.Storage!.HasRoomIn("main", unit)
                        && !Closed(store.Site, StorageUse.Put, unit.Record))
                        nearest = Math.Min(nearest, Vector2.Distance(new(auto.At.X, auto.At.Z), new(where.X, where.Z)));
                if (nearest < float.MaxValue && Planner.WorthTaking(output.Count, output.Recipe.Capacity, nearest)) take = unit.Record;
            }
            var low = m.Inputs.FirstOrDefault(input => input.Rate > 0 && Planner.WorthFilling(input.Count, input.FillRoom)
                && (InStores(auto.Outpost, wide, input.Item).Stored > 0 || carried.GetValueOrDefault(input.Item) > 0
                    || Supplied(auto.Outpost, wide, input.Item, m.Site).Count > 0));
            return (take, low?.Item, low?.Count == 0);
        }

        return at with { Stations = [.. at.Stations.Select(Judged)], Work = [.. at.Autos.Select(Doing)] };
    }

    /// <summary>What waits to be hauled to each of <see cref="Base.Stores"/>, as <see cref="ProductionSystem"/> would fetch it.</summary>
    public static IReadOnlyList<PlanStore> Loads(World world, Crew crew, Base at)
    {
        var production = world.SystemOf<ProductionSystem>()!;
        // Whose reach and ownership the game's finders go by: the same for all of a clan's people.
        var anyone = crew.Workers.Count > 0 ? crew.Workers[0].Cold : null;
        // A look at the ground is from the storage, for whoever has the most room to pick something up.
        var picker = crew.Workers.Where(w => w.PriorityOf(Category.Haul) != Priority.Off && w.Cold.Inventory is not null)
            .OrderBy(w => w.Cold.Inventory!.Items.Count).ThenBy(w => w.Lasting).FirstOrDefault()?.Cold;
        // What someone is on the way to empty is spoken for.
        var taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (var worker in crew.Workers)
            if (worker.Cold is { Running.Row: TaskType.OperateStorage, HaulSite: { } from } cold && from != cold.HaulTo) taken.Add(from);

        var known = at.Suppliers.ToDictionary(s => s.Machine.Site, StringComparer.Ordinal);
        var full = at.Suppliers.Where(s => !taken.Contains(s.Machine.Site) && s.Machine.Output is { Full: true }).ToList();
        var bag = new Inventory(20, 20);

        return [.. at.Stores.Select(store =>
        {
            if (anyone is null || world.Machines.Find(store.Site) is not { } into || world.Buildings.Find(store.Site) is not { } site) return new PlanStore();

            Load? pick = null, behind = null;
            string? from = production.HaulSource(world, anyone, site, into, bag);
            if (from is not null)
            {
                // The game goes to its own pick whatever is listed: one that is not the outpost's is no walk to send anyone on.
                if (!known.TryGetValue(from, out var source) || source.Outpost != store.Outpost) return new PlanStore(Sends: true);
                if (!taken.Contains(from))
                {
                    pick = LoadOf(source);
                    if (full.Where(s => s.Machine.Site != from && s.Outpost == store.Outpost && ProductionSystem.InFinderRange(s.At, site.Position)
                                && Takes(s.Machine.Output!.Recipe.Item))
                            .OrderBy(s => s.Outside ? 1 : 0).FirstOrDefault() is { } other)
                        behind = LoadOf(other);
                }
            }
            bool loose = false, looseOutside = false;
            if ((picker ?? anyone) is { } looker && production.LooseFor(world, looker, site.Position, into) is { } item)
                (loose, looseOutside) = at.Outposts.Beyond(item.Position, store.Outpost) ? (false, true) : (true, false);
            return new PlanStore(pick, behind, loose, looseOutside, from is not null || loose || looseOutside);

            bool Takes(string record) => production.Items.Create(record, 1) is { } unit && ProductionSystem.Stores(into, unit);
            Load LoadOf(Supplier of)
            {
                var m = of.Machine;
                float distance = Vector2.Distance(new(site.Position.X, site.Position.Z), new(of.At.X, of.At.Z));
                bool auto = m.Data.IsAutomatic && production.MachinePowered(world, m);
                return m.Output is { Count: > 0 } output && Takes(output.Recipe.Item)
                    ? new Load(m.Site, output.Count, output.Recipe.Capacity, distance, of.Outside, auto)
                    : new Load(m.Site, m.Craft?.Done.Count ?? 0, 0, distance, of.Outside, auto);
            }
        })];
    }

    /// <summary>By <see cref="Base.Stores"/>: they are on a trip for it, or carry something a "Hauling to" job would bring there.</summary>
    public static bool[] Carries(World world, Worker worker, Base at)
    {
        var production = world.SystemOf<ProductionSystem>()!;
        var cold = worker.Cold;
        string? trip = cold.Running is { Row: TaskType.OperateStorage } && (cold.HaulSite is not null || cold.HaulItem is not null) ? cold.HaulTo : null;
        return [.. at.Stores.Select(s => s.Site == trip
            || cold.Inventory is { } inv && world.Machines.Find(s.Site) is { } store && Hauls.For(production, world, worker.Slot, cold, store, inv))];
    }
}

/// <summary>
/// The game's own test for a "Hauling to" job with something carried for the storage (ProductionSystem.CarriesFor, internal). 0.60.0 asks for the person
/// too, for the weapon on their back (#4450), so it is looked up by name and one build runs on both.
/// </summary>
static class Hauls
{
    delegate bool Before(ProductionSystem production, World world, int slot, Machine store, Inventory inv, out ItemInstance? full);
    delegate bool Since060(ProductionSystem production, World world, int slot, CharacterCold cold, Machine store, Inventory inv, out ItemInstance? full);

    static readonly Before? s_before;
    static readonly Since060? s_since;

    static Hauls()
    {
        var method = typeof(ProductionSystem).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "CarriesFor");
        s_since = Bind<Since060>(method);
        s_before = Bind<Before>(method);
        if (s_since is null && s_before is null)
            Console.Error.WriteLine("mod       helix.foreman: this Meitou has another CarriesFor; what people already carry for a storage is not counted");
    }

    static T? Bind<T>(MethodInfo? method) where T : Delegate =>
        method is null ? null : (T?)Delegate.CreateDelegate(typeof(T), method, throwOnBindFailure: false);

    public static bool For(ProductionSystem production, World world, int slot, CharacterCold cold, Machine store, Inventory inv) =>
        s_since is not null ? s_since(production, world, slot, cold, store, inv, out _)
        : s_before is not null && s_before(production, world, slot, store, inv, out _);
}

/// <summary>
/// The game's own pick of where an operator fetches an input from (ProductionSystem.NearestSource, internal). 0.61.0 also leaves out what others'
/// fetches have claimed; not asked for here, as the game does not when it asks whether a source is dry. Looked up by name, so one build runs on both.
/// </summary>
static class Sources
{
    delegate string? Before(ProductionSystem production, World world, BuildSite from, string record, CharacterCold fetcher, HaulReach? reach);
    delegate string? Since061(ProductionSystem production, World world, BuildSite from, string record, CharacterCold fetcher, HaulReach? reach, bool claimed);

    static readonly Before? s_before;
    static readonly Since061? s_since;

    static Sources()
    {
        var method = typeof(ProductionSystem).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "NearestSource");
        s_since = Bind<Since061>(method);
        s_before = Bind<Before>(method);
        if (!Known)
            Console.Error.WriteLine("mod       helix.foreman: this Meitou has another NearestSource; a station counts as supplied by whatever lies anywhere");
    }

    static T? Bind<T>(MethodInfo? method) where T : Delegate =>
        method is null ? null : (T?)Delegate.CreateDelegate(typeof(T), method, throwOnBindFailure: false);

    public static bool Known => s_since is not null || s_before is not null;

    public static string? For(ProductionSystem production, World world, BuildSite from, string record, CharacterCold fetcher) =>
        s_since is not null ? s_since(production, world, from, record, fetcher, null, false)
        : s_before?.Invoke(production, world, from, record, fetcher, null);
}
