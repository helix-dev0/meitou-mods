using System.Numerics;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

static partial class Vehicles
{
    /// <summary>
    /// The Halo (Mad Beep's): a 4.4 m buggy somebody made out of one ancient pod, big hind wheels on a wider track that drive, two open
    /// seats, a bay behind them and behind that the ancient engine in the open.
    /// </summary>
    static VehicleDefinition Halo() => Chassis(HaloId, "Halo", "halo", Tuning.Halo) with
    {
        Size = new Vector3(20, 6, 44),
        CentreOfMass = new Vector3(0, -2, 0),
        Parts = [new VehiclePart("beepsgarage_halo_body.mesh")],
        Wheels = HaloWheels(),
        Drivetrain = Drivetrain with { Height = -3.9f },
        Seats =
        [
            new SeatDefinition(new Vector3(-3.4f, -4.5f, 2.4f)) { Clip = Poses.DriveLow, Name = "Driver", Driver = true, Side = -1, Secured = false },
            new SeatDefinition(new Vector3(3.4f, -4.5f, 2.4f)) { Clip = Poses.SitLow, Name = "Passenger", Side = 1, Secured = false },
        ],
        Inventory = new InventoryDefinition(5, 5) { Stacks = false },
        // The one lamp, in the nose's port.
        Lights = [Lamp(0, 1.6f, 21.9f)],
        Horn = new HornDefinition { Pitch = 500, Interval = 1.25f, Harmonics = 6 },
        // The mouth of the bell on the left behind the engine.
        Exhausts = [new ExhaustPipe(new Vector3(5.8f, 4.1f, -23.8f), new Vector3(0.22f, 0.42f, -0.88f))],
        WreckFire = new Vector3(0, 4.5f, -17.5f),
        WreckFireSize = 12,
        Slots =
        [
            HaloEngine(new Vector3(0, -1.6f, -17.5f)),
            TankSlot(new Vector3(-9.2f, 0.1f, -7), OnTop("halo", -9.2f, -7), Beside("halo", -1, -5.1f)),
            TyreSlot(new Vector3(10.3f, -2.5f, -17), OnTop("halo", 10.3f, -17), Beside("halo", 1, -17)),
            BaySlot(OnTop("halo", 0, -8), Beside("halo", 1, -8), part =>
                part.Id == Components.Bench.Id ? Dressed(part, "beepsgarage_halo_seats.mesh",
                    new SeatDefinition(new Vector3(-3.4f, -4.5f, -9.5f)) { Clip = Poses.SitLow, Name = "Rear right", Side = -1, Secured = false },
                    new SeatDefinition(new Vector3(3.4f, -4.5f, -9.5f)) { Clip = Poses.SitLow, Name = "Rear left", Side = 1, Secured = false })
                : Dressed(part, "beepsgarage_halo_cargo.mesh")),
        ],
    };

    /// <summary>
    /// The engine on the Halo's two bearers behind the bay, with the pipes that lead its ports into the horn.
    /// </summary>
    static SlotDefinition HaloEngine(Vector3 bearers) => EngineSlot(Components.AncientEngine) with
    {
        Mount = bearers, Point = OnTop("halo", 0, -19), Box = Beside("halo", -1, -20.2f),
        // Mad Beep's six and its pipes: the ancient engine has no model of its own yet.
        Adapt = engine => engine with
        {
            Parts =
            [
                new VehiclePart(engine.Mesh!) { Offset = new Vector3(0, 0, -1.8f) },
                new VehiclePart("beepsgarage_halo_exhaust_six.mesh") { Offset = -bearers },
            ],
        },
        Fit = (d, _) => Voiced(d, 1200),
    };

    static WheelDefinition[] HaloWheels()
    {
        const float frontX = 8.6f, rearX = 10.3f, z = 17, ground = -7;
        var front = new WheelDefinition(Vector3.Zero, 3.8f) { Width = 2.4f, Steers = true, Mesh = TyreMesh, MeshSize = Vector2.One };
        var rear = new WheelDefinition(Vector3.Zero, 4.5f) { Width = 3.5f, Driven = true, Mesh = TyreMesh, MeshSize = Vector2.One };
        front = front with { Travel = front.Travel * Tuning.SpringTravel };
        rear = rear with { Travel = rear.Travel * Tuning.SpringTravel };
        return
        [
            front with { Mount = new Vector3(frontX, ground + front.Radius, z) },
            front with { Mount = new Vector3(-frontX, ground + front.Radius, z), Mirrored = true },
            rear with { Mount = new Vector3(rearX, ground + rear.Radius, -z) },
            rear with { Mount = new Vector3(-rearX, ground + rear.Radius, -z), Mirrored = true },
        ];
    }
}
