using System.Numerics;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

static partial class Vehicles
{
    /// <summary>
    /// Where the Puma's hubs rest under its axles.
    /// </summary>
    const float PumaRest = -3;

    /// <summary>
    /// The Puma (Mad Beep's): a small pickup of heavy plates, 4.7 m long, all its wheels driven, a two-seat cab, the engine under a closed
    /// bonnet and a bed behind that takes benches, cargo sides or a turret mount.
    /// </summary>
    static VehicleDefinition Puma() => Chassis(PumaId, "Puma", "puma", Tuning.Puma) with
    {
        Size = new Vector3(19, 8, 48),
        // The engine's weight up front.
        CentreOfMass = new Vector3(0, -2.5f, 2),
        Parts = [new VehiclePart("beepsgarage_puma_body.mesh"), new VehiclePart("beepsgarage_puma_axles.mesh")],
        Wheels = PumaWheels(),
        Drivetrain = Drivetrain with { Height = PumaRest },
        Seats =
        [
            new SeatDefinition(new Vector3(-3.8f, -6.2f, 1.35f)) { Clip = Poses.DriveLow, Name = "Driver", Driver = true, Side = -1 },
            new SeatDefinition(new Vector3(3.8f, -6.2f, 1.35f)) { Clip = Poses.SitLow, Name = "Passenger", Side = 1 },
        ],
        Inventory = new InventoryDefinition(5, 5) { Stacks = false },
        Lights = [Lamp(-6.9f, 0.9f, 23.25f), Lamp(6.9f, 0.9f, 23.25f)],
        Horn = new HornDefinition(),
        // One pipe a bank, out under the tail beam.
        Exhausts =
        [
            new ExhaustPipe(new Vector3(-5.4f, -3.6f, -23.15f), new Vector3(0, 0.1f, -1)),
            new ExhaustPipe(new Vector3(5.4f, -3.6f, -23.15f), new Vector3(0, 0.1f, -1)),
        ],
        WreckFire = new Vector3(0, 5.3f, 15.5f),
        WreckFireSize = 15,
        Slots =
        [
            // Nothing of either engine shows under the bonnet.
            EngineSlot(Components.MediumEngine) with
            {
                Mount = new Vector3(0, 2, 15.5f), Point = OnTop("puma", 0, 16), Box = Beside("puma", 1, 15.2f), Draws = false,
                Fit = (d, engine) => Voiced(engine.Id == Components.SmallEngine.Id ? d with { Gearing = Tuning.Gearing(Tuning.PumaLow) } : d, 1500),
            },
            TankSlot(new Vector3(4, -3, -5), OnTop("puma", 4, -5), Beside("puma", 1, -5)),
            TyreSlot(new Vector3(8.7f, -3, -12.75f), OnTop("puma", 8.7f, -12.8f), Beside("puma", 1, -12)),
            new SlotDefinition("bed")
            {
                Name = "Bed", Kind = Components.BedKind, Width = Components.TruckBed.Width, Height = Components.TruckBed.Height,
                Point = OnTop("puma", 0, -12), Box = Beside("puma", -1, -12),
                Adapt = PumaBed,
                AdaptBeside = HarpoonFoot,
            },
        ],
        Templates =
        [
            PumaTemplate("gun", (Bed, Components.TurretMount), (SlotDefinition.FittedId(Bed, Components.Gun), Components.CrossbowTurret)),
            PumaTemplate("benches", (Bed, Components.TruckBenches)),
        ],
    };

    const string Bed = "bed";

    /// <summary>
    /// The Puma's stock fit with more in its slots.
    /// </summary>
    static VehicleTemplate PumaTemplate(string name, params (string Slot, ComponentDefinition Part)[] more)
    {
        var fit = new Dictionary<string, ComponentDefinition>
        {
            ["engine"] = Components.MediumEngine, ["tyres"] = Components.Tyres, ["tank"] = Components.FuelTank,
        };
        foreach (var (slot, part) in more) fit[slot] = part;
        return new VehicleTemplate(name) { Components = fit };
    }

    static ComponentDefinition PumaBed(ComponentDefinition part)
    {
        // The legs of whoever rides in the bed are drawn up: the headboard or the bench before them is close.
        static SeatDefinition Riding(float x, float z, int side, string name) =>
            new(new Vector3(x, -2.9f, z)) { Clip = Poses.SitLowTucked, Side = side, Secured = false, Name = name };

        if (part.Id == Components.TruckBenches.Id)
            return Dressed(part, "beepsgarage_puma_seats.mesh",
                Riding(-3.35f, -8.65f, -1, "Bed front right"), Riding(3.35f, -8.65f, 1, "Bed front left"),
                Riding(-3.35f, -17.85f, -1, "Bed rear right"), Riding(3.35f, -17.85f, 1, "Bed rear left"));

        if (part.Id == Components.TurretMount.Id)
            // The gun's foot on the pedestal's top plate, the gunner on a seat in front of it.
            return Dressed(part, "beepsgarage_puma_turret.mesh", Riding(0, -8.65f, -1, "Gunner") with { LoadsWeapons = true }) with
            {
                Weapons = [WeaponStationDefinition.Mount(Components.Gun, Components.Gun, new Vector3(0, 6.8f, -12.75f), 0, WeaponOperator.Seat(0))],
            };

        return Dressed(part, "beepsgarage_puma_cargo.mesh");
    }

    /// <summary>
    /// The harpoon gun's column ends short of the pedestal's top and its feet are wider than it: a neck carries it (Mad Beep's).
    /// </summary>
    static ComponentDefinition HarpoonFoot(ComponentDefinition kit, IReadOnlyDictionary<string, ComponentDefinition> installed) =>
        kit.Id == Components.TurretMount.Id && installed.GetValueOrDefault(SlotDefinition.FittedId(Bed, Components.Gun))?.Id == Components.HarpoonTurret.Id
            ? kit with { Parts = [.. kit.Parts ?? [], .. kit.Weapons.Select(s => new VehiclePart("beepsgarage_harpoon_neck.mesh") { Offset = s.Position })] }
            : kit;

    static WheelDefinition[] PumaWheels()
    {
        const float frontX = 7.8f, rearX = 8.7f, front = 15.25f, rear = -12.75f, radius = 3.6f, longest = 2 / Tuning.SpringTravel;
        var wheel = new WheelDefinition(Vector3.Zero, radius) { Travel = longest * Tuning.SpringTravel, Width = 2.6f, Driven = true, Mesh = TyreMesh, MeshSize = Vector2.One };
        float y = PumaRest + (1 - wheel.Rest) * wheel.Travel;
        return
        [
            wheel with { Mount = new Vector3(frontX, y, front), Steers = true },
            wheel with { Mount = new Vector3(-frontX, y, front), Steers = true, Mirrored = true },
            wheel with { Mount = new Vector3(rearX, y, rear) },
            wheel with { Mount = new Vector3(-rearX, y, rear), Mirrored = true },
        ];
    }
}
