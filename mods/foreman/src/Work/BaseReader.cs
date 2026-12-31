using System.Numerics;
using Foreman.Core;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.FirstAid;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>A station as the world has it now, with why it would take nobody.</summary>
sealed record Spot(string Site, string Name, Vector3 At, Category Category, int Stat, int Seats, StationState Why, bool Food, bool Ripe, bool Empty,
    bool Room, bool Fillable, int Cap)
{
    /// <summary>Its outpost (<see cref="Outposts"/>).</summary>
    public int Outpost { get; init; }
    /// <summary>Beyond the walls: only for those who may leave them.</summary>
    public bool Outside { get; init; }
    /// <summary>What a mine digs, and how far a rock lies from the outpost's work (<see cref="PlanStation.Walk"/>).</summary>
    public string Ore { get; init; } = "";
    public float Walk { get; init; }
    /// <summary>How short the base is of what it makes (<see cref="PlanStation.Need"/>).</summary>
    public int Need { get; init; } = 1;
    /// <summary>How many people a ripe farm's harvest is enough for (<see cref="PlanStation.Hands"/>).</summary>
    public int Hands { get; init; }
    /// <summary>See <see cref="PlanStation.FullStores"/>.</summary>
    public string[][]? FullStores { get; init; }
    /// <summary><see cref="StationRow.Item"/> and <see cref="StationRow.ResumeAt"/>.</summary>
    public string Item { get; init; } = "";
    public int ResumeAt { get; init; }
}

/// <summary>A finished turret of the clan at one of its outposts. No station: only the Guard column mans it, inside the walls or out.</summary>
sealed record Turret(string Site, Vector3 At, int Outpost);

/// <summary>A machine of the base that makes things, or a rock of it.</summary>
sealed record Supplier(Machine Machine, Vector3 At, int Outpost, bool Outside);

/// <summary>
/// A clan's base: stations and automatic machines by site, storages with those that take only some things first. Of the storages and automatic machines
/// only those people may go to. What is marked as outside the walls is only for those who may leave them.
/// </summary>
sealed record Base(Outposts Outposts, IReadOnlyList<Spot> Stations, IReadOnlyList<(string Site, Vector3 At, int Outpost, bool Outside)> Stores,
    IReadOnlyList<(string Site, Vector3 At, int Outpost, bool Outside)> Autos)
{
    /// <summary>By site.</summary>
    public IReadOnlyList<Supplier> Suppliers { get; init; } = [];
    /// <summary>Every storage of the clan with its outpost, those another mod runs included: what is in them is stock.</summary>
    public IReadOnlyList<(Machine Machine, Vector3 At, int Outpost, bool Outside)> Holding { get; init; } = [];
    /// <summary>By <see cref="Autos"/>: the item there is to carry off (null: none worth the trip), the item to bring it (null: none), and whether none of
    /// that is waiting there.</summary>
    public IReadOnlyList<(string? Take, string? Put, bool Empty)> Work { get; init; } = [];
    /// <summary>By site.</summary>
    public IReadOnlyList<Turret> Turrets { get; init; } = [];
}

/// <summary>Reads the world for the planner, and writes nothing. One per world: what it keeps is worked out from the game's data alone.</summary>
sealed partial class BaseReader
{
    /// <summary>Someone is sent to a station this near, and keeps one they have listed out to the second (the game skips a job beyond its own range,
    /// about 6,500, so a listed one further off does no harm). Measured from their station while they are about it, not from where they stand, or
    /// their list would change as they walk.</summary>
    const float Near = 6000, Far = 8000;
    /// <summary>How near an outpost's stations and storages a rock has to be to count as one of its mines; an automatic machine, to be hauled for.</summary>
    const float RockNear = 4000;
    /// <summary>Anything else that makes things belongs to an outpost only right by it: not a campfire somebody once lit out there.</summary>
    public const float Beside = 1000;
    const string Natural = "natural:";

    readonly Outposts.Known _walls = new();
    SortedSet<string>? _eaten, _food;

    /// <param name="inside"><see cref="ClanMemory.Inside"/>, brought up to date.</param>
    public Base Read(World world, Crew crew, SortedDictionary<string, double> inside)
    {
        var production = world.SystemOf<ProductionSystem>()!;
        bool leaves = crew.Workers.Any(w => w.Leaves);
        Foods(production);
        // A storage whose building offers another mod's job is that job's to run: hauling there would fight it (Meitou Storage turns "Hauling to"
        // on its storehouse into its own job).
        var offered = world.SystemOf<PlayerSystem>()?.Extensions?.JobOffers;
        var stations = new List<Spot>();
        var stores = new List<(string Site, Vector3 At, bool Any)>();
        var autos = new List<(string Site, Vector3 At)>();
        var turrets = new List<(string Site, Vector3 At)>();
        var rocks = new List<Machine>();
        // Outpost -1: not told yet.
        var suppliers = new List<(Machine Machine, Vector3 At, int Outpost)>();
        var holding = new List<(Machine Machine, Vector3 At)>();
        // Where the clan's work is: not a campfire or a lamp, which would make an outpost of every spot somebody once camped at.
        var work = new List<(string Site, Vector3 At, int Town)>();
        var claimed = Claimed(world, crew);
        var anyone = Anyone(crew);
        foreach (var machine in world.Machines.All)
        {
            var data = machine.Data;
            bool turret = data.Function == ObjectRanges.TurretFunction;
            bool station = !turret && (data.IsTraining || data.Operable && !data.IsAutomatic);
            bool store = data.IsStorageBuilding && machine.Storage is not null;
            bool plans = station || turret || store || data.IsHauledAutomatic;
            bool makes = !data.IsStorage && (machine.Output is not null || machine.Craft is not null);
            bool holds = data.IsStorage && machine.Storage is not null;
            if (!plans && !makes && !holds) continue;

            if (world.Buildings.Find(machine.Site) is not { } site)
            {
                if (station && machine.Site.StartsWith(Natural, StringComparison.Ordinal)) rocks.Add(machine);
                continue;
            }
            if (site.Owner != crew.Faction.Index || !site.Complete || site.Destroyed || site.Stowed || site.Hibernated
                || world.Players.InnRentals.IsBlockedFor(site.Id, crew.Faction.Index)) continue;

            if (makes) suppliers.Add((machine, site.Position, -1));
            if (holds) holding.Add((machine, site.Position));
            if (!plans) continue;

            // Part of its outpost as a station is, so that walls and homes come out the same with it.
            if (station || turret || data.IsStorage) work.Add((site.Id, site.Position, TownOf(world, claimed, site)));
            if (turret) turrets.Add((site.Id, site.Position));
            else if (station) stations.Add(SpotOf(world, production, crew, machine, site.Name, site.Position));
            else if (!store) autos.Add((site.Id, site.Position));
            // Nothing is brought to one with its "Put priority" on Forbidden (or that a filter of another mod closes to the clan).
            else if (offered?.Exists(o => o.On(site.Record)) != true && !Forbidden(world, anyone, site.Id, StorageUse.Put, null))
                stores.Add((site.Id, site.Position, data.StorageLimit.Count == 0));
        }

        var outposts = new Outposts(world, crew.Faction.Index, work, inside, _walls);
        for (int k = 0; k < stations.Count; k++) stations[k] = Placed(stations[k], outposts.Of(stations[k].Site), 0);

        // A rock belongs to nobody: it is the clan's mine when it lies at an outpost, or one of its people had a job on it before Foreman.
        if (rocks.Count > 0)
        {
            var had = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var person in crew.State.People.Values)
                if (person.Original is { } original)
                    foreach (var saved in original.Jobs)
                        if (saved.Job.Site is { } site) had.Add(site);
            foreach (var rock in rocks)
            {
                // A rock that is also a building is worked as that building (the game renames jobs on it).
                if (production.CanonicalSiteId(world, rock.Site) != rock.Site) continue;
                if (outposts.Nearest(rock.Position, had.Contains(rock.Site) ? Far : RockNear, built: true) is { Outpost: >= 0 } near)
                {
                    stations.Add(Placed(SpotOf(world, production, crew, rock, "", rock.Position), near.Outpost, near.Distance));
                    suppliers.Add((rock, rock.Position, near.Outpost));
                }
            }
        }

        var open = new List<(string Site, Vector3 At, int Outpost, bool Outside)>();
        foreach (var (site, at, _) in stores.OrderBy(s => s.Any ? 1 : 0).ThenBy(s => s.Site, StringComparer.Ordinal))
            open.Add((site, at, outposts.Of(site), outposts.Outside(site, at, outposts.Of(site), rock: false)));
        var hauled = new List<(string Site, Vector3 At, int Outpost, bool Outside)>();
        foreach (var (site, at) in autos.OrderBy(s => s.Site, StringComparer.Ordinal))
            if (outposts.Nearest(at, RockNear).Outpost is >= 0 and var outpost)
                hauled.Add((site, at, outpost, outposts.Outside(site, at, outpost, rock: false)));
        var mined = rocks.Select(r => r.Site).ToHashSet(StringComparer.Ordinal);
        var made = new List<Supplier>();
        foreach (var (machine, at, told) in suppliers.OrderBy(s => s.Machine.Site, StringComparer.Ordinal))
        {
            int outpost = told >= 0 ? told : outposts.Of(machine.Site);
            if (outpost < 0 && (outpost = outposts.Nearest(at, machine.Data.IsHauledAutomatic ? RockNear : Beside).Outpost) < 0) continue;
            made.Add(new(machine, at, outpost, outposts.Outside(machine.Site, at, outpost, mined.Contains(machine.Site))));
        }
        var held = new List<(Machine Machine, Vector3 At, int Outpost, bool Outside)>();
        foreach (var (machine, at) in holding.OrderBy(s => s.Machine.Site, StringComparer.Ordinal))
        {
            int outpost = outposts.Of(machine.Site);
            if (outpost < 0 && (outpost = outposts.Nearest(at, RockNear).Outpost) < 0) continue;
            held.Add((machine, at, outpost, outposts.Outside(machine.Site, at, outpost, rock: false)));
        }
        return new Base(outposts, [.. stations.OrderBy(s => s.Site, StringComparer.Ordinal)], open, hauled)
        {
            Suppliers = made, Holding = held,
            Turrets = [.. turrets.OrderBy(t => t.Site, StringComparer.Ordinal).Select(t => new Turret(t.Site, t.At, outposts.Of(t.Site)))],
        };

        Spot Placed(Spot spot, int outpost, float walk) =>
            outposts.Outside(spot.Site, spot.At, outpost, walk > 0) is var beyond && beyond && !leaves
                ? spot with { Outpost = outpost, Walk = walk, Outside = true, Why = StationState.Outside } : spot with { Outpost = outpost, Walk = walk, Outside = beyond };
    }

    /// <summary>Who the game's storage ranking is asked for where no one person is meant: the clan's first.</summary>
    static CharacterId Anyone(Crew crew) => crew.Workers.Count > 0 ? crew.Workers[0].Id : default;

    /// <summary>
    /// Whether that storage is closed to them for taking out or putting in: its priority on its panel, or another mod's storage filter or priority
    /// system (World.StorageRank, as the game's own searches ask it).
    /// </summary>
    static bool Forbidden(World world, CharacterId who, string storage, StorageUse use, string? record) =>
        world.StorageRank(who, storage, use, record) == StoragePriority.Forbidden;

    /// <summary>The placed towns that are the clan's outposts, such as a ruin it claimed: the outpost's number and the placed town's centre.</summary>
    static List<(int Town, Vector3 Centre)> Claimed(World world, Crew crew)
    {
        var claimed = new List<(int, Vector3)>();
        if (world.SystemOf<PopulationSystem>()?.Data is { } data)
            foreach (var town in world.Buildings.Towns)
                if (town.Twin && town.Owner == crew.Faction.Index && TownTwins.SiteOf(data, town) is >= 0 and var site) claimed.Add((town.Number, data.Sites[site].Position));
        return claimed;
    }

    /// <summary>
    /// The outpost a building is part of; 0: none. The game leaves what stands in a placed town's own houses without a number, also when the town is the
    /// clan's (ConstructionSystem.KeepParentTown), so for those it is asked whose house it is. Not how near: many a ruin has houses beyond its radius.
    /// </summary>
    static int TownOf(World world, List<(int Town, Vector3 Centre)> claimed, BuildSite site)
    {
        if (site.Town > 0 || claimed.Count == 0) return site.Town;

        var root = world.Buildings.TownRoot(site);
        if ((root.LevelPlacement is null ? root.Container : root.Id) is not { } house
            || ConstructionSystem.NearestLevelBuilding(world, house, root.Position) is not { } level) return site.Town;
        foreach (var (town, centre) in claimed)
            if (centre == level.Town) return town;
        return site.Town;
    }

    /// <summary>The column a station's work belongs to.</summary>
    public Category KindOf(ProductionSystem production, Machine m)
    {
        Foods(production);
        var data = m.Data;
        bool Eaten(string item) => _eaten!.Contains(item);
        bool eaten = data.Output is { } o && Eaten(o.Item) || data.Craft is { } bench && bench.Options.Any(c => Eaten(c.Item));
        return Planner.CategoryOf(data.IsTraining, data.IsResearch, data.Farm is not null, data.IsCrafting, data.Function, data.Stat, eaten);
    }

    Spot SpotOf(World world, ProductionSystem production, Crew crew, Machine m, string name, Vector3 at)
    {
        var data = m.Data;
        bool food = data.Output is { } made && _food!.Contains(made.Item) || data.Craft is { } craft && craft.Options.Any(c => _food!.Contains(c.Item));
        var category = KindOf(production, m);
        var (item, resumeAt) = Paused(m);
        return new Spot(m.Site, string.IsNullOrWhiteSpace(name) ? data.Name : name, at, category, data.Stat, Math.Max(1, data.MaxOperators),
            Why(world, production, crew, m), food,
            m.Farm is { Status: FarmStatus.Harvest or FarmStatus.OutputFull },
            m.HasEmptyInputs,
            // Full but for one counts as full: a unit is drawn right after a fill, and a look every few seconds would never see it full.
            m.Inputs.Any(i => i.FillRoom > 1),
            !data.IsCrafting && !data.IsResearch && !data.IsTraining && m.Inputs.Length > 0 && ProductionSystem.FilledByHauler(m),
            data.IsTraining ? (int)data.OutputValue : 0)
            { Ore = category == Category.Mine ? m.Output?.Recipe.Item ?? "" : "", Item = item, ResumeAt = resumeAt };
    }

    /// <summary>For a bench with no active bill, one that "Unpause at" holds: what it makes and the stock at which it goes on; else nothing.</summary>
    static (string Item, int ResumeAt) Paused(Machine m) =>
        m.Craft is { } bench && !bench.Queue.Exists(j => j.Runnable)
            && bench.Queue.Find(j => j.Bill is { StockPaused: true, Settings.ResumeAt: not null }) is { } held
            ? (held.Option.Item, held.Bill!.Settings.ResumeAt!.Value) : ("", 0);

    static StationState Why(World world, ProductionSystem production, Crew crew, Machine m)
    {
        if (m.Health * m.ProductionMult <= 0) return StationState.NothingToDo;
        if (!production.MachinePowered(world, m)) return m.PowerOn ? StationState.NoPower : StationState.SwitchedOff;
        if (!m.PowerOn && m.Data.IsConsumer) return StationState.SwitchedOff;
        if (m.Data.IsResearch) return world.Players.ResearchOf(crew.Faction.Index).Queue.Count > 0 ? StationState.Open : StationState.NothingToDo;
        // Another mod's production hold counts like a met bill (IProductionHold): a bench works any queued craft whose item is free, and a farm still
        // harvests what it has but is not replanted.
        if (m.Farm is { } farm)
            return farm.Harvested >= farm.Plants.Length && ProductionSystem.Held(world, m, m.Output?.Recipe.Item) ? StationState.NothingToDo : StationState.Open;
        if (m.Craft is { } bench)
            return bench.Queue.Count == 0 ? StationState.NothingToDo
                : bench.Queue.Exists(j => j.Runnable && !ProductionSystem.Held(world, m, j.Option.Item)) ? StationState.Open : StationState.BillsMet;
        return ProductionSystem.Held(world, m, m.Output?.Recipe.Item) ? StationState.BillsMet : StationState.Open;
    }

    /// <summary>What is food, from the records alone, so that other mods' farms and benches count too.</summary>
    void Foods(ProductionSystem production)
    {
        if (_food is not null) return;

        var db = production._db;
        _eaten = new SortedSet<string>(db.OfType(FcsRecordType.Item)
            .Where(r => ItemInfo.From(r).Function is FeedSystem.FoodFunction or FeedSystem.RawFoodFunction).Select(r => r.StringId), StringComparer.Ordinal);
        var recipes = new List<(string, IReadOnlyList<string>)>();
        foreach (var record in db.OfType(FcsRecordType.Building))
        {
            if (production.Data(record.StringId) is not { } data) continue;
            // A farm's input is its water, which would make every well a kitchen.
            if (data.Farm is null && data.Output is { } made) recipes.Add((made.Item, [.. data.Inputs.Select(i => i.Item)]));
            if (data.Craft is { } bench)
                foreach (var craft in bench.Options)
                    if (db.Find(craft.Item) is { } item)
                        recipes.Add((craft.Item, [.. item.GetReferences("ingredients").Select(i => i.TargetStringId)]));
        }
        _food = Planner.FoodChain(_eaten, recipes);
    }

    /// <summary>Out of work for now: errand, knocked out, carried, locked up, a slave, or resting (their jobs switch turned off since Foreman
    /// took them). Who the alarm has called to a turret counts as on an errand: they keep their station and their list below the turret job.</summary>
    public static PersonState StateOf(World world, Worker worker)
    {
        if (worker.Claimed(world)) return PersonState.Claimed;
        if (Down(worker)) return PersonState.Out;
        return worker.Guarding && worker.PriorityOf(Category.Guard) > Priority.First ? PersonState.Claimed : PersonState.Free;
    }

    /// <summary>Knocked out, carried, locked up, a slave, or resting.</summary>
    public static bool Down(Worker worker)
    {
        var cold = worker.Cold;
        bool resting = worker.Data.Original is { Written: true } && (cold.Orders & Meitou.Simulation.Player.CharacterOrders.Jobs) == 0;
        return cold.Medical is { Incapacitated: true } || !cold.CarriedBy.IsNone || cold.IsImprisoned || cold.SlaveState == 1 || resting;
    }

    public static float[] Skills(Meitou.Simulation.CharacterCold cold)
    {
        var skills = new float[StatsInfo.Count];
        if (cold.Stats is { } stats)
            for (int k = 1; k < skills.Length; k++) skills[k] = stats.Stored((StatsEnumerated)k);
        return skills;
    }

    public static bool HasKit(Meitou.Simulation.CharacterCold cold) => FirstAidSystem.HoldsKit(cold, ItemInfo.FirstAidKitFunction);

    /// <summary>Where a player's move order sends them; not an errand's own walk.</summary>
    public static Vector3? Ordered(World world, Worker worker)
    {
        if (worker.Claimed(world)) return null;
        Vector3? goal = null;
        foreach (var order in worker.Cold.OrderQueue)
            if (order.IsMove) goal = order.Point;
        return goal;
    }

    /// <summary>The outpost they belong to, by a building of it; null: none.</summary>
    public static string? Home(World world, Worker worker, Base at, string known, string held) => at.Outposts.Home(world.Characters.Next[worker.Slot].Position,
        Ordered(world, worker), known, worker.Data.Original?.Jobs.Select(j => j.Job.Site).OfType<string>() ?? [], held, Far);

    /// <param name="held">The station they are remembered at; empty for none.</param>
    /// <param name="home">The outpost they belong to: they work and haul there only.</param>
    public static PlanPerson Person(World world, Worker worker, Base at, string held, int home)
    {
        var from = world.Characters.Next[worker.Slot].Position;
        // At a turret all day: no station, no filling, no hauling and no harvest, so nothing of the base is in reach.
        bool gunner = worker.Guarding && worker.PriorityOf(Category.Guard) == Priority.First;
        var grid = worker.Data.Priorities ?? new byte[Priority.Columns];
        if (gunner)
        {
            grid = [.. grid];
            grid[(int)Category.Haul] = Priority.Off;
        }
        string post = held.Length > 0 ? held : worker.Cold.OperateSite ?? "";
        foreach (var station in at.Stations)
            if (station.Site == post && Vector3.DistanceSquared(from, station.At) < Far * Far) { from = station.At; break; }
        var listed = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var job in worker.Cold.Jobs)
            if (job.Site is { } site) listed.Add(site);
        bool Reaches(string site, Vector3 to, int outpost, bool outside) => !gunner && outpost == home && (worker.Leaves || !outside) && Vector3.DistanceSquared(from, to) < (listed.Contains(site) ? Far * Far : Near * Near);

        var fits = new Dictionary<string, bool>(StringComparer.Ordinal);
        bool[] reach = new bool[at.Stations.Count], packed = new bool[at.Stations.Count];
        for (int k = 0; k < reach.Length; k++)
        {
            var s = at.Stations[k];
            // No place to send them, and none for a backup entry on their list.
            if (!Reaches(s.Site, s.At, s.Outpost, s.Outside) || world.Machines.Find(s.Site) is { } m && Stops(world, worker, m, s.Outpost, at.Outposts) is not null) continue;
            if (Clears(s.Site)) reach[k] = true;
            else packed[k] = true;
        }

        return new PlanPerson(worker.Lasting, grid, StateOf(world, worker), Skills(worker.Cold),
            reach, [.. at.Stations.Select(s => listed.Contains(s.Site))],
            [.. at.Stores.Select(s => Reaches(s.Site, s.At, s.Outpost, s.Outside))], [.. at.Autos.Select((s, k) => !gunner && worker.Cold.HaulSite is not null && worker.Cold.OperateSite == s.Site
                || Reaches(s.Site, s.At, s.Outpost, s.Outside) && Due(k))], worker.Cold.OperateSite ?? "",
            [.. at.Stores.Select(s => listed.Contains(s.Site))], Packed: packed);

        // Work at a full machine starts with carrying what it made away, at an empty one with fetching what it takes, and the game lets nobody work
        // there who has no room for one of it ("Out of Water", with the water there).
        bool Clears(string site)
        {
            if (world.Machines.Find(site) is not { Craft: null } m || worker.Cold.Inventory is not { } pack) return true;
            // Who carries some of what it makes takes that to a storage first (ProductionSystem.CanTake, CanFetch).
            if (m.Output is { } output && Has(pack, output.Recipe.Item)) return true;
            if (m.Output is { Full: true } full && !Fits(pack, full.Recipe.Item)) return false;
            return m.Farm is { Status: FarmStatus.Harvest or FarmStatus.OutputFull } || m.Inputs.All(i => !Spent(i) || Has(pack, i.Item) || Fits(pack, i.Item));
        }

        bool Has(Inventory pack, string record) => pack.Items.Any(i => i.Record == record) || pack.Backpack?.Contents?.Items.Any(i => i.Record == record) == true;

        bool Fits(Inventory pack, string record)
        {
            if (!fits.TryGetValue(record, out bool room))
                fits[record] = room = world.SystemOf<ProductionSystem>()!.Items.Create(record, 1) is not { } unit || pack.HasRoomFor(unit);
            return room;
        }

        // Carrying something takes room to carry it: the game holds someone with none at the machine for good.
        bool Due(int k)
        {
            var (take, put, _) = at.Work[k];
            return worker.Cold.Inventory is { } pack && (put is not null && (Has(pack, put) || Fits(pack, put)) || take is not null && Fits(pack, take));
        }
    }
}
