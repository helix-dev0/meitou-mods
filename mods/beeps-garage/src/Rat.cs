using System.Numerics;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

static partial class Vehicles
{
    /// <summary>
    /// The Rat (Mad Beep's): a scrap buggy 4.4 m long, a narrow front pair of wheels that steers and a wider rear pair that drives, two
    /// slatted seats under a hide, a bay behind them and the small engine across its tail.
    /// </summary>
    static VehicleDefinition Rat() => Chassis(RatId, "Rat", "rat", Tuning.Rat) with
    {
        Size = new Vector3(18, 6, 44),
        CentreOfMass = new Vector3(0, -2, 0),
        Parts = [new VehiclePart("beepsgarage_rat_body.mesh")],
        Wheels = RatWheels(),
        Drivetrain = Drivetrain with { Height = -3.9f },
        Seats =
        [
            new SeatDefinition(new Vector3(-3.4f, -4.5f, 2.4f)) { Clip = Poses.DriveLow, Name = "Driver", Driver = true, Side = -1, Secured = false },
            new SeatDefinition(new Vector3(3.4f, -4.5f, 2.4f)) { Clip = Poses.SitLow, Name = "Passenger", Side = 1, Secured = false },
        ],
        Inventory = new InventoryDefinition(5, 5) { Stacks = false },
        Lights = [Lamp(-3.7f, 1.6f, 21.6f), Lamp(3.7f, 1.6f, 21.6f)],
        Horn = new HornDefinition { Pitch = 500, Interval = 1.25f, Harmonics = 6 },
        Exhausts = [new ExhaustPipe(new Vector3(-5.25f, 6.7f, -23.6f), new Vector3(-0.08f, 0.81f, -0.58f))],
        WreckFire = new Vector3(0, 4.5f, -18.6f),
        WreckFireSize = 12,
        Slots =
        [
            EngineSlot(Components.SmallEngine) with
            {
                Refuses = SmallOnly,
                Mount = new Vector3(0.4f, -1, -18.6f), Point = OnTop("rat", 0.4f, -19.5f), Box = Beside("rat", -1, -19),
                // Turned across the tail on two bearers.
                Adapt = engine => engine with
                {
                    Parts = [new VehiclePart(engine.Mesh!) { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2) }],
                },
                Fit = (d, _) => Voiced(d, 1200),
            },
            TankSlot(new Vector3(0, 0, 14), OnTop("rat", 2.4f, 14.3f), Beside("rat", 1, 14)),
            TyreSlot(new Vector3(9.4f, -2.8f, -16), OnTop("rat", 9.4f, -16), Beside("rat", 1, -15.7f)),
            BaySlot(OnTop("rat", 0, -8), Beside("rat", -1, -8), part =>
                part.Id == Components.Bench.Id ? Dressed(part, "beepsgarage_rat_seats.mesh",
                    new SeatDefinition(new Vector3(-3.4f, -3.5f, -7)) { Clip = Poses.StandFolded, Name = "Rear right", Side = -1, Secured = false },
                    new SeatDefinition(new Vector3(3.4f, -3.5f, -7)) { Clip = Poses.StandGuard, Name = "Rear left", Side = 1, Secured = false })
                : Dressed(part, "beepsgarage_rat_cargo.mesh")),
        ],
    };

    static WheelDefinition[] RatWheels()
    {
        // The mounts a radius over the same line, so the frame sits level on wheels of two sizes.
        const float frontX = 7.6f, rearX = 9.4f, z = 16, ground = -7;
        var front = new WheelDefinition(Vector3.Zero, 3.3f) { Width = 2.4f, Steers = true, Mesh = TyreMesh, MeshSize = Vector2.One };
        var rear = new WheelDefinition(Vector3.Zero, 4.2f) { Width = 3.4f, Driven = true, Mesh = TyreMesh, MeshSize = Vector2.One };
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
