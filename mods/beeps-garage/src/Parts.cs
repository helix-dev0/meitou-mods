namespace BeepsGarage;

/// <summary>
/// Every item of the mod, one row each, with its recipe, what mending it takes and how often shops have it; the damaged and wrecked ones are
/// made from these rows (<see cref="Parts.Broken"/>). Saves name them by id, so an id never changes. No item is larger than 8 by 6 cells: a
/// bench's output is as large as the largest thing it makes.
/// </summary>
/// <param name="Weight">kg.</param>
/// <param name="Value">Cats.</param>
/// <param name="Mesh">The item's model on the ground: one of ours, or one of the game's.</param>
/// <param name="Width">Inventory cells across.</param>
/// <param name="Height">Inventory cells down.</param>
sealed record PartRow(string Id, string Name, float Weight, int Value, string Mesh, int Width, int Height, string Description)
{
    /// <summary>
    /// What a bench takes to make one: one or two of the game's items, the most a bench charges for. Empty: made nowhere.
    /// </summary>
    public (string Item, int Count)[] Recipe { get; init; } = [];

    /// <summary>The game hours one takes to make.</summary>
    public int Hours { get; init; }

    /// <summary>Made at a Weapon Smith, as the hand cart is; else at the Robotics Bench.</summary>
    public bool Smith { get; init; }

    /// <summary>Its weight in the list of the shops that sell construction goods (that list's weights sum to about 3000); 0: not sold.</summary>
    public int Shop { get; init; }

    /// <summary>Its weight in the list of the travel shops, which sell the hand cart too; 0: not sold there.</summary>
    public int TravelShop { get; init; }

    /// <summary>The wagon's: set down and mended anywhere. The others need a garage.</summary>
    public bool Anywhere { get; init; }

    /// <summary>What mending one takes, for a part that no recipe makes.</summary>
    public (string Item, int Count)[]? OwnRepair { get; init; }

    /// <summary>
    /// What a character uses up to mend one: its own list, else half a wagon part's recipe or a sixth of another's, rounded up: one
    /// character has to carry it all at once, which half of a car's would be too much for.
    /// </summary>
    public (string Item, int Count)[] Repair => OwnRepair ?? [.. Recipe.Select(i => (i.Item, (i.Count + RepairShare - 1) / RepairShare))];

    /// <summary>What part of its recipe mending one takes: one in this many.</summary>
    public int RepairShare => Smith ? 2 : 6;
}

static class Parts
{
    const string Steel = "Item_Steel_Bars.mesh", Materials = "Item_Building_Materials.mesh", Chest = "chest.mesh";

    // The game's items the recipes take.
    public const string IronPlates = "42159-gamedata.base", SteelBars = "579-gamedata.base", Gears = "42318-changes_otto.mod",
        Motor = "43397-changes_otto.mod", SpringSteel = "97090-rebirth.mod", Electrical = "42164-gamedata.base",
        Leather = "2292-gamedata.base", PowerCore = "43398-changes_otto.mod", CpuUnit = "43394-changes_otto.mod",
        AncientScienceBook = "43953-rebirth.mod";

    public static readonly PartRow
        RatFrame = new("beepsgarage-frame-rat", "Rat frame", 40, 7000, Steel, 8, 6,
            "The bare tray and irons of a Rat, knocked down to carry.")
        { Recipe = [(SteelBars, 24), (IronPlates, 10)], Hours = 12 },
        BonesFrame = new("beepsgarage-frame-bones", "Bones frame", 26, 6000, Steel, 8, 6,
            "A beast's backbone and ribs, dressed as the frame of a motorcycle.")
        { Recipe = [(SteelBars, 16), (IronPlates, 10)], Hours = 10 },
        PumaFrame = new("beepsgarage-frame-puma", "Puma frame", 68, 13000, Steel, 8, 6,
            "Heavy plates and angle iron for a pickup, knocked down to carry.")
        { Recipe = [(SteelBars, 40), (IronPlates, 20)], Hours = 16 },
        HaloFrame = new("beepsgarage-frame-halo", "Halo frame", 68, 16000, Steel, 8, 6,
            "The cut pieces of an ancient pod, ready to be a buggy.")
        { Recipe = [(SteelBars, 50), (Electrical, 15)], Hours = 20 },

        SmallEngine = new("beepsgarage-engine-small", "Small engine", 35, 6000, "beepsgarage_engine_rattler.mesh", 5, 4,
            "A light single-cylinder motor. Enough for the Rat and the Bones; a Puma crawls on it.")
        { Recipe = [(Motor, 8), (Gears, 12)], Hours = 10, Shop = 2 },
        MediumEngine = new("beepsgarage-engine-medium", "Medium engine", 200, 12000, "beepsgarage_engine_v6.mesh", 5, 4,
            "A truck's engine: strong and thirsty. Its generator can run a harpoon turret.")
        { Recipe = [(Motor, 16), (Gears, 24)], Hours = 14, Shop = 1 },
        AncientEngine = new("beepsgarage-engine-ancient", "Ancient engine", 110, 40000, "beepsgarage_engine_six.mesh", 5, 4,
            "An engine of the old world: light, very strong and easy on fuel. Only a Halo takes it.")
        { OwnRepair = [(Electrical, 6), (SteelBars, 6), (AncientScienceBook, 2)] },

        Tyres = new("beepsgarage-tyres", "Tyres (one set)", 60, 4200, "beepsgarage_tyre_allterrain_item.mesh", 4, 4,
            "All-terrain tyres for any of the vehicles.")
        { Recipe = [(IronPlates, 10), (SteelBars, 5)], Hours = 4, Shop = 20 },
        FuelTank = new("beepsgarage-tank", "Fuel tank", 8, 4000, "beepsgarage_tank_stock_light.mesh", 4, 3,
            "A welded drum. It keeps its fuel when taken out.")
        { Recipe = [(IronPlates, 8), (Gears, 3)], Hours = 3, Shop = 20 },

        Bench = new("beepsgarage-bench", "Bench", 40, 2700, Materials, 4, 3,
            "Two more seats behind the front ones of a Rat or a Halo.")
        { Recipe = [(IronPlates, 6), (SteelBars, 4)], Hours = 2, Shop = 20 },
        Trunk = new("beepsgarage-trunk", "Trunk", 40, 4000, Chest, 4, 3,
            "A roped-down chest behind the seats of a Rat or a Halo.")
        { Recipe = [(IronPlates, 10), (SteelBars, 4)], Hours = 3 },
        TruckBed = new("beepsgarage-truck-bed", "Truck bed", 100, 7700, Steel, 4, 4,
            "High sides and a net for a Puma's bed: a great deal of cargo.")
        { Recipe = [(IronPlates, 18), (SteelBars, 10)], Hours = 5 },
        TruckBenches = new("beepsgarage-truck-benches", "Truck benches", 80, 5800, Materials, 4, 4,
            "Four seats in a Puma's bed.")
        { Recipe = [(IronPlates, 14), (SteelBars, 6)], Hours = 4 },
        TurretMount = new("beepsgarage-turret-mount", "Turret mount", 90, 6500, Steel, 4, 4,
            "A pedestal and a gunner's seat for a Puma's bed. The turret is fitted separately.")
        { Recipe = [(SteelBars, 16), (Gears, 12)], Hours = 6 },

        CrossbowTurret = new("beepsgarage-turret-crossbow", "Vehicle crossbow turret", 35, 7000, "crossturret_main01.mesh", 3, 4,
            "The mounted crossbow, made to stand on a vehicle. It needs no electricity.")
        { Recipe = [(IronPlates, 16), (SpringSteel, 10)], Hours = 8 },
        HarpoonTurret = new("beepsgarage-turret-harpoon", "Vehicle harpoon turret", 70, 10000, "turret00.mesh", 3, 4,
            "The harpoon gun, made to stand on a vehicle. It needs the medium engine's generator.")
        { Recipe = [(IronPlates, 24), (SteelBars, 10)], Hours = 10 };

    public static readonly PartRow
        WagonFrame = new("beepsgarage-frame-wagon", "Wagon frame", 60, 7000, "beepsgarage_wagon_frame_item.mesh", 8, 6,
            "The beams, bed, benches and shafts of a wagon, knocked down to carry.")
        { Recipe = [(IronPlates, 8), (SteelBars, 2)], Hours = 6, Smith = true, Anywhere = true },
        SpeederFrame = new("beepsgarage-frame-speeder", "Speeder frame", 40, 18000, "beepsgarage_speeder_frame_item.mesh", 8, 6,
            "Bent pipe, scrap plate and a saddle: the frame of a hover speeder, knocked down to carry.")
        { Recipe = [(SteelBars, 30), (Electrical, 24)], Hours = 20 },

        WagonWheels = new("beepsgarage-wagon-wheels", "Wagon wheels", 80, 3000, "beepsgarage_wagon_wheels_item.mesh", 4, 4,
            "A set of four iron-rimmed wheels for a wagon.")
        { Recipe = [(IronPlates, 2), (SteelBars, 1)], Hours = 2, Shop = 20, Smith = true, Anywhere = true },
        Harness = new("beepsgarage-harness", "Harness", 15, 5600, "beepsgarage_harness_item.mesh", 4, 3,
            "Breast strap and traces that hold a garru or a bull in the shafts of a wagon.")
        { Recipe = [(Leather, 4), (IronPlates, 2)], Hours = 3, Shop = 10, TravelShop = 10, Smith = true, Anywhere = true },

        HoverUnit = new("beepsgarage-hover-unit", "Hover unit", 60, 40000, "beepsgarage_speeder_hover.mesh", 4, 4,
            "A lift pod of the old world. Under a speeder's frame, it holds it off the ground.")
        { OwnRepair = [(Electrical, 8), (SteelBars, 4), (PowerCore, 1)] },
        SpeederCore = new("beepsgarage-engine-speeder", "Speeder core", 60, 28000, "beepsgarage_speeder_core.mesh", 5, 4,
            "A small drum of an old power plant. It burns fuel and drives a hover speeder.")
        { Recipe = [(PowerCore, 2), (CpuUnit, 1)], Hours = 8, OwnRepair = [(PowerCore, 1)] };

    public static PartRow[] Frames => [RatFrame, BonesFrame, PumaFrame, HaloFrame, WagonFrame, SpeederFrame];

    /// <summary>The parts that are only found, never made or sold.</summary>
    public static PartRow[] Key => [AncientEngine, HoverUnit];

    /// <summary>The frames and the parts that work.</summary>
    public static PartRow[] All =>
    [
        .. Frames, SmallEngine, MediumEngine, AncientEngine, Tyres, FuelTank, Bench, Trunk, TruckBed, TruckBenches, TurretMount,
        CrossbowTurret, HarpoonTurret,
        WagonWheels, Harness, HoverUnit, SpeederCore,
    ];

    /// <summary>
    /// The id of the item <paramref name="row"/> becomes in a wreck: a part's damaged item, or the item an emptied wreck is picked up as.
    /// </summary>
    public static string BrokenId(PartRow row) => row.Id + (Frames.Any(f => f.Id == row.Id) ? "-wrecked" : "-damaged");

    /// <summary>
    /// For each row of <see cref="All"/> its damaged or wrecked item: the same size and model, worth a quarter, made and sold nowhere.
    /// </summary>
    public static (PartRow Broken, PartRow Whole)[] Broken =>
    [
        .. All.Select(whole => (new PartRow(BrokenId(whole),
            Frames.Any(f => f.Id == whole.Id) ? $"Wrecked {whole.Name}" : $"Damaged {char.ToLowerInvariant(whole.Name[0])}{whole.Name[1..]}",
            whole.Weight, whole.Value / 4, whole.Mesh, whole.Width, whole.Height, "Broken in a wreck.") { Anywhere = whole.Anywhere }, whole)),
    ];
}
