using Meitou.Data.Fcs;
using Meitou.Modding;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// What goes into the slots: the <see cref="Parts"/> rows as the framework's components. Where a part's seats are and what it looks like
/// on a vehicle is that vehicle's slot's; the seats given here are only places for the framework to start from.
/// </summary>
static class Components
{
    /// <summary>
    /// The kinds of slot, ours alone: another mod's parts don't go into our vehicles, nor ours into its.
    /// </summary>
    public const string EngineKind = "beepsgarage-engine", AncientKind = "beepsgarage-engine-ancient", TyreKind = "beepsgarage-tyres",
        TankKind = "beepsgarage-tank", BayKind = "beepsgarage-bay", BedKind = "beepsgarage-bed", TurretKind = "beepsgarage-turret";

    /// <summary>The kinds of the wagon's and the speeder's slots. The speeder's engine is its own: no car takes it, nor it a car's.</summary>
    public const string WagonWheelsKind = "beepsgarage-wagon-wheels", HarnessKind = "beepsgarage-harness",
        HoverKind = "beepsgarage-hover", SpeederEngineKind = "beepsgarage-engine-speeder";

    /// <summary>
    /// The turret mount's own slot for its gun, and its station.
    /// </summary>
    public const string Gun = "gun";

    /// <summary>
    /// The game's turrets' BUILDING records: Mounted Crossbow and Harpoon Turret.
    /// </summary>
    const string CrossbowBuilding = "2881-gamedata.base", HarpoonBuilding = "2870-gamedata.base";

    public static readonly ComponentDefinition
        SmallEngine = Engine(Parts.SmallEngine, EngineKind, Tuning.Small),
        MediumEngine = Engine(Parts.MediumEngine, EngineKind, Tuning.Medium),
        AncientEngine = Engine(Parts.AncientEngine, AncientKind, Tuning.Ancient) with { StrippedLast = true },
        Tyres = Of(Parts.Tyres, TyreKind) with { Apply = d => d with { Ground = Tuning.Tyres } },
        FuelTank = Of(Parts.FuelTank, TankKind) with { Fuel = Tuning.TankLitres },
        Bench = Seated(Of(Parts.Bench, BayKind), 2),
        Trunk = Of(Parts.Trunk, BayKind) with { Inventory = new InventoryDefinition(15, 15) { Stacks = false } },
        TruckBed = Of(Parts.TruckBed, BedKind) with { Inventory = new InventoryDefinition(20, 20) },
        TruckBenches = Seated(Of(Parts.TruckBenches, BedKind), 4),
        TurretMount = Seated(Of(Parts.TurretMount, BedKind), 1) with
        {
            Slots = [new SlotDefinition(Gun) { Name = "Gun", Kind = TurretKind, Width = 3, Height = 4 }],
            Weapons = [WeaponStationDefinition.Mount(Gun, Gun, default, 0, WeaponOperator.Seat(0))],
        },
        CrossbowTurret = Of(Parts.CrossbowTurret, TurretKind) with { Weapon = TurretWeapon.Of(CrossbowBuilding, Tuning.CrossbowDraw) },
        HarpoonTurret = Of(Parts.HarpoonTurret, TurretKind) with { Weapon = TurretWeapon.Of(HarpoonBuilding, Tuning.HarpoonDraw) };

    public static readonly ComponentDefinition
        WagonWheels = Of(Parts.WagonWheels, WagonWheelsKind),
        // On the wagon it is strapped between the shafts: another model than the bundle on the ground.
        Harness = Of(Parts.Harness, HarnessKind) with { Parts = [new VehiclePart("beepsgarage_harness_fitted.mesh")] },
        HoverUnit = Of(Parts.HoverUnit, HoverKind) with { StrippedLast = true },
        SpeederCore = Engine(Parts.SpeederCore, SpeederEngineKind, Tuning.SpeederCore);

    public static ComponentDefinition[] All =>
    [
        SmallEngine, MediumEngine, AncientEngine, Tyres, FuelTank, Bench, Trunk, TruckBed, TruckBenches, TurretMount, CrossbowTurret,
        HarpoonTurret,
        WagonWheels, Harness, HoverUnit, SpeederCore,
    ];

    /// <summary>
    /// The debug menu's item picker: one category (the mod's name, not translated) and these groups in it.
    /// </summary>
    public const string PickerCategory = "Beep's Garage";

    public static string Group(string id) =>
        Parts.Frames.Any(f => f.Id == id) ? "Frames"
        : All.First(c => c.Id == id).Kind switch
        {
            EngineKind or AncientKind => "Engines",
            TyreKind or TankKind => "Running gear",
            BayKind or BedKind => "Bays and beds",
            WagonWheelsKind or HarnessKind => "Running gear",
            HoverKind or SpeederEngineKind => "Engines",
            _ => "Turrets",
        };

    static ComponentDefinition Of(PartRow row, string kind) => new(row.Id)
    {
        Name = row.Name, Kind = kind, Width = row.Width, Height = row.Height, Weight = row.Weight, Value = row.Value, Mesh = row.Mesh,
        Description = row.Description,
        // What it is once its vehicle is a wreck: a plain item of our own, which no slot takes.
        DamagedItem = Parts.BrokenId(row),
    };

    static ComponentDefinition Engine(PartRow row, string kind, Tuning.Motor motor) => Of(row, kind) with
    {
        Watts = motor.Kw * 1000,
        Burn = motor.Burn,
        Generates = motor.Generates,
        Sound = new EngineSoundDefinition(motor.Idle, motor.Redline) { Kind = motor.Sound, VolumeDb = motor.Louder },
    };

    static ComponentDefinition Seated(ComponentDefinition part, int seats) => part with
    {
        Seats = [.. Enumerable.Range(0, seats).Select(i => new SeatDefinition(new(i % 2 == 0 ? -4 : 4, 0, -8 * (i / 2))) { Secured = false })],
    };

    /// <summary>
    /// An ITEM record for each plain item of ours: the frames, which <see cref="FrameUse"/> sets down, and the damaged and wrecked items, which
    /// <see cref="Repairs"/> mends. The components' records are the framework's to make (<see cref="VehicleComponents.AddRecords"/>).
    /// </summary>
    public static void AddItemRecords(ModDataContext context)
    {
        PartRow[] rows = [.. Parts.Frames, .. Parts.Broken.Select(b => b.Broken with { Description = Repairs.Describe(context, b.Whole) })];
        foreach (var row in rows)
        {
            var record = context.Add(row.Id, FcsRecordType.Item, row.Name);
            record.Floats["weight kg"] = row.Weight;
            record.Ints["inventory footprint width"] = row.Width;
            record.Ints["inventory footprint height"] = row.Height;
            record.Ints["value"] = row.Value;
            record.Ints["stackable"] = 1;
            record.Ints["item function"] = 0;
            record.Strings["description"] = row.Description;
            record.Filenames["mesh"] = row.Mesh;
            record.Filenames["ground mesh"] = row.Mesh;
            bool shipped = File.Exists(Path.Combine(context.Folder, VehicleComponents.IconsFolder, row.Id + VehicleComponents.IconExtension));
            record.Bools["auto icon image"] = !shipped;
            if (shipped) record.Filenames["icon"] = row.Id + VehicleComponents.IconExtension;
        }
    }
}
