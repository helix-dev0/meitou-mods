using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace BeepsGarage;

/// <param name="Id">The RESEARCH record's id: saves name it, so it never changes.</param>
/// <param name="Time">The record's <c>time</c>.</param>
/// <param name="Cost">Items it uses up.</param>
/// <param name="Needs">Research to finish first. The Hand Cart's is left out without that mod.</param>
/// <param name="Makes">Items it lets a bench make.</param>
sealed record ResearchRow(string Id, string Name, int Level, int Time, (string Item, int Count)[] Cost, string[] Needs, string[] Makes,
    string Description);

/// <summary>
/// How the vehicles are got, as records added and changed in the data phase: the Garage, the research, the recipes of the Robotics Bench and
/// the Weapon Smiths, and the shops. A base-game record that is missing is logged, and only what needs it is left out.
/// </summary>
static class BeepsGarageData
{
    // Saves name our records, so an id never changes.
    public const string WagonResearch = "beepsgarage-research-wagon", GarageResearch = "beepsgarage-research-garage",
        MotorbikeResearch = "beepsgarage-research-motorbike", PickupResearch = "beepsgarage-research-pickup",
        HaloResearch = "beepsgarage-research-halo", SpeederResearch = "beepsgarage-research-speeder";

    /// <summary>The game's Metal Warehouse: open-sided, animals walk in, the ground is its floor. The Garage is a copy of it.</summary>
    const string Warehouse = "40591-Newwworld.mod";

    /// <summary>The game's ore storage, a big crate that haulers fill. The parts storage is a copy of it.</summary>
    const string OreStorage = "2939-gamedata.base";

    /// <summary>The Vehicle parts storage's BUILDING record: saves name it, so it never changes.</summary>
    public const string StorageId = "beepsgarage-parts-storage";

    /// <summary>The parts storage's grid, in cells: nine frames, or their room in other parts. And what it costs.</summary>
    public const int StorageWidth = 24, StorageHeight = 18;
    const int StorageMaterials = 6, StoragePlates = 4;

    const string BuildingMaterial = "580-gamedata.base";
    const string Book = "16855-nodes_otto1.mod", AiCore = "43392-changes_otto.mod", EngineeringResearch = "43951-rebirth.mod";
    const string Robotics = "43924-rebirth.mod";
    const string MountedCrossbows = "2838-gamedata.base", HarpoonTurrets = "3002-gamedata.base";

    /// <summary>The Hand Cart mod's research.</summary>
    const string HandCartResearch = "2-HandCart.mod";

    /// <summary>The Robotics Bench's BUILDING_FUNCTIONALITY record: where the cars' and the speeder's parts are made.</summary>
    public const string RoboticsBench = "42165-gamedata.base";

    /// <summary>
    /// The weapon smith's three levels, where the wagon's things are made, as the hand cart is: all three, so upgrading the smithy keeps them.
    /// </summary>
    public static readonly string[] Smiths = ["2035-gamedata.base", "2103-gamedata.base", "2104-gamedata.base"];

    /// <summary>The construction goods list of the mechanical and tool shops: no ruin fills from it.</summary>
    public const string Shop = "1502-gamedata.base";

    /// <summary>The travel shops' list, which has the hand cart: the harness goes there too.</summary>
    public const string TravelShop = "63751-rebirth.mod";

    /// <summary>BUILDING_FUNCTIONALITY <c>function</c> of a crafting bench.</summary>
    const int Crafting = 10;

    /// <summary>What a garage costs, as Meitou prices its own copy of the warehouse.</summary>
    const int Materials = 26, Plates = 8;

    /// <summary>In the order they are had. The Garage's also unlocks the Garage and the parts storage.</summary>
    public static readonly ResearchRow[] Researches =
    [
        new(WagonResearch, "Wagon", 2, 6, [(Book, 4)], [HandCartResearch],
            [Parts.WagonFrame.Id, Parts.WagonWheels.Id, Parts.Harness.Id],
            "Four wheels, a long bed and a beast in the shafts: a wagon, made at a weapon smith."),
        new(GarageResearch, "Garage", 3, 8, [(Parts.AncientScienceBook, 4)], [HandCartResearch, Robotics],
        [
            Parts.Gears, Parts.RatFrame.Id, Parts.SmallEngine.Id, Parts.Tyres.Id, Parts.FuelTank.Id, Parts.Bench.Id, Parts.Trunk.Id,
        ], "A roof, some walls and the patience to build a thing that moves by itself: the garage, and what goes into a first buggy."),
        new(MotorbikeResearch, "Motorbike", 4, 6, [(Parts.AncientScienceBook, 3)], [GarageResearch], [Parts.BonesFrame.Id],
            "Two wheels, one rider: a frame dressed out of a beast's bones, with a buggy's engine."),
        new(PickupResearch, "Pickup truck", 4, 8, [(Parts.AncientScienceBook, 6)], [GarageResearch, MountedCrossbows, HarpoonTurrets],
        [
            Parts.PumaFrame.Id, Parts.MediumEngine.Id, Parts.TruckBed.Id, Parts.TruckBenches.Id, Parts.TurretMount.Id,
            Parts.CrossbowTurret.Id, Parts.HarpoonTurret.Id,
        ], "A heavier frame and an engine to match, a bed behind it for cargo or crew, and turrets that ride along."),
        new(HaloResearch, "Halo", 5, 12, [(EngineeringResearch, 1), (AiCore, 2)], [PickupResearch], [Parts.HaloFrame.Id],
            "How an ancient pod can be cut into a buggy. Its engine is nothing anybody can build."),
        new(SpeederResearch, "Hover speeder", 6, 8, [(AiCore, 5)], [HaloResearch], [Parts.SpeederFrame.Id, Parts.SpeederCore.Id],
            "A frame and a small power plant for one rider who floats over the ground. What holds it up is nothing anybody can build."),
    ];

    /// <summary>
    /// In <see cref="IModDataPhase.EditLateData"/>: every mod has made its records by then, the Hand Cart's among them whatever the load order.
    /// </summary>
    public static void Edit(ModDataContext context)
    {
        // Without a garage there is nowhere to put a car or a speeder together, so nothing of theirs is researched, made or sold. The wagon
        // needs none.
        bool garage = AddGarage(context);
        PartRow[] parts = [.. Parts.All.Where(p => garage || p.Anywhere)];

        if (garage) AddStorage(context);
        AddResearch(context, AddRecipes(context, parts), [.. Researches.Where(r => garage || r.Id == WagonResearch)]);
        Sell(context, Shop, parts, p => p.Shop);
        Sell(context, TravelShop, parts, p => p.TravelShop);
    }

    static bool AddGarage(ModDataContext context)
    {
        if (!Found(context, Warehouse, FcsRecordType.Building)) return false;

        var garage = context.Data.Find(Warehouse)!.ToFcsRecord();
        garage.StringId = Garage.RecordId;
        garage.Name = "Garage";
        // A BUILDING's description field is capitalised, unlike an item's or a research's.
        garage.Strings["Description"] = "An open metal shelter where cars and motorcycles are put together and their parts changed.";
        if (Found(context, BuildingMaterial, FcsRecordType.Item) && Found(context, Parts.IronPlates, FcsRecordType.Item))
        {
            garage.Ints["build materials"] = Materials;
            garage.References["construction"] = [new(BuildingMaterial, Materials, 0, 0), new(Parts.IronPlates, Plates, 0, 0)];
        }

        context.Apply(garage);
        return true;
    }

    /// <summary>A crate for the vehicles' parts alone, whole, damaged and wrecked; workers bring the bench's there.</summary>
    static void AddStorage(ModDataContext context)
    {
        if (!Found(context, OreStorage, FcsRecordType.Building)) return;

        var storage = context.Data.Find(OreStorage)!.ToFcsRecord();
        storage.StringId = StorageId;
        storage.Name = "Vehicle parts storage";
        storage.Strings["Description"] = "A big crate for the parts of vehicles, whole or broken, and for nothing else.";
        storage.Strings["inventory content name"] = "Vehicle parts";
        storage.Ints["storage size width"] = StorageWidth;
        storage.Ints["storage size height"] = StorageHeight;
        // One part to a stack: each tank keeps its own fuel.
        storage.Floats["stackable bonus mult"] = 1;
        storage.References["limit inventory"] =
            [.. Parts.All.Concat(Parts.Broken.Select(b => b.Broken)).Select(p => new FcsReference(p.Id, 0, 0, 0))];
        if (Found(context, BuildingMaterial, FcsRecordType.Item) && Found(context, Parts.IronPlates, FcsRecordType.Item))
        {
            storage.Ints["build materials"] = StorageMaterials;
            storage.References["construction"] = [new(BuildingMaterial, StorageMaterials, 0, 0), new(Parts.IronPlates, StoragePlates, 0, 0)];
        }

        context.Apply(storage);
    }

    /// <summary>
    /// Each part's recipe, and the parts on their benches' lists. Returns what can be made: a part with an ingredient missing gets no recipe,
    /// or it would cost less than meant.
    /// </summary>
    static HashSet<string> AddRecipes(ModDataContext context, PartRow[] parts)
    {
        var made = new List<PartRow>();
        foreach (var part in parts)
        {
            if (part.Recipe.Length == 0) continue;
            bool whole = true;
            foreach (var (item, _) in part.Recipe) whole &= Found(context, item, FcsRecordType.Item);
            if (!whole) continue;

            var record = context.Edit(part.Id);
            record.References["ingredients"] = [.. part.Recipe.Select(i => new FcsReference(i.Item, i.Count * 100, 0, 0))];
            record.Ints["production time"] = part.Hours;
            made.Add(part);
        }

        var unlockable = new HashSet<string>(StringComparer.Ordinal);
        if (AddToBench(context, RoboticsBench, made.Where(p => !p.Smith), unlockable)
            // The bench lists Gears already, but no research of the game's unlocks them, and the engines take them.
            && Found(context, Parts.Gears, FcsRecordType.Item))
            unlockable.Add(Parts.Gears);
        foreach (var smith in Smiths) AddToBench(context, smith, made.Where(p => p.Smith), unlockable);
        return unlockable;
    }

    /// <summary>Puts <paramref name="parts"/> on a bench's list of crafts; false when it is no crafting bench.</summary>
    static bool AddToBench(ModDataContext context, string bench, IEnumerable<PartRow> parts, HashSet<string> unlockable)
    {
        if (!Found(context, bench, FcsRecordType.BuildingFunctionality)) return false;
        if (context.Data.Find(bench)!.GetInt("function") != Crafting)
        {
            context.Log($"{bench} is no crafting bench any more: no recipes there.");
            return false;
        }

        // v0: how many the bench's output holds. Each entry adds to the bench's list, beside the game's and other mods' own.
        context.Edit(bench).References["item crafts"] = [.. parts.Select(p => new FcsReference(p.Id, 1, 0, 0))];
        unlockable.UnionWith(parts.Select(p => p.Id));
        return true;
    }

    static void AddResearch(ModDataContext context, HashSet<string> unlockable, ResearchRow[] rows)
    {
        foreach (var row in rows)
        {
            var research = context.Add(row.Id, FcsRecordType.Research, row.Name);
            research.Ints["level"] = row.Level;
            research.Ints["time"] = row.Time;
            research.Ints["money"] = 0;
            research.Ints["repeats"] = 0;
            research.Floats["production mult"] = 1;
            research.Floats["repeat mult"] = 1;
            research.Bools["blueprint only"] = false;
            research.Bools["is level upgrade"] = false;
            research.Strings["category"] = "Crafting";
            research.Strings["description"] = row.Description;
            if (row.Id == GarageResearch) research.References["enable buildings"] = [new(Garage.RecordId, 0, 0, 0), new(StorageId, 0, 0, 0)];
            research.References["enable item"] = [.. row.Makes.Where(unlockable.Contains).Select(id => new FcsReference(id, 0, 0, 0))];
            research.References["cost"] =
                [.. row.Cost.Where(c => Found(context, c.Item, FcsRecordType.Item)).Select(c => new FcsReference(c.Item, c.Count, 0, 0))];
            research.References["requirements"] =
                [.. row.Needs.Where(id => Required(context, id)).Select(id => new FcsReference(id, 0, 0, 0))];
        }
    }

    /// <summary>
    /// Whether a research asks for <paramref name="id"/> first, in this game.
    /// </summary>
    static bool Required(ModDataContext context, string id)
    {
        // Our own are added with this one, out of sight of reads till the data phase returns.
        if (Researches.Any(r => r.Id == id)) return true;

        // The Hand Cart mod is no requirement of this one: without it the wagon and the garage ask for one research less.
        if (id == HandCartResearch && context.Data.Find(id) is null)
        {
            context.Log("no Hand Cart mod: our research doesn't ask for it.");
            return false;
        }

        return Found(context, id, FcsRecordType.Research);
    }

    static void Sell(ModDataContext context, string list, PartRow[] parts, Func<PartRow, int> weight)
    {
        if (!Found(context, list, FcsRecordType.VendorList)) return;

        context.Edit(list).References["items"] = [.. parts.Where(p => weight(p) > 0).Select(p => new FcsReference(p.Id, weight(p), 0, 0))];
    }

    static bool Found(ModDataContext context, string id, FcsRecordType type)
    {
        if (context.Data.Find(id) is { } record && record.Type == type) return true;

        context.Log($"{id} ({type}) is not in the game data: left out.");
        return false;
    }
}
