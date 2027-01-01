using System.Numerics;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

static partial class Vehicles
{
    const float BonesFront = 7.4f, BonesRear = -7;

    /// <summary>
    /// The top of the two cross poles the Bones' engine stands on.
    /// </summary>
    static readonly Vector3 BonesBearers = new(0, -4.4f, 0);

    /// <summary>
    /// The Bones (Mad Beep's): a 2.2 m motorcycle on a beast's skeleton, one rider, no storage. It stands on its two wheels only while
    /// ridden or left on its stand; struck or thrown off its line it goes down with its rider.
    /// </summary>
    static VehicleDefinition Bones()
    {
        // The fork, the front mudguard, the lamp and the bars turn with the front wheel, about the steering head's raked line.
        var steer = new PartMotion(PartInput.Steer)
        {
            Pivot = new Vector3(0, 2.3f, 5.455f), Axis = Vector3.Normalize(new Vector3(0, 2.9f, -0.77f)), Turn = 0.6f,
        };
        return Chassis(BonesId, "Bones", "bones", Tuning.Bones) with
        {
            Size = new Vector3(6, 7, 20),
            CentreOfMass = new Vector3(0, -1.5f, -0.5f),
            Balance = new BalanceDefinition(),
            Parts =
            [
                new VehiclePart("beepsgarage_bones_body.mesh"),
                new VehiclePart("beepsgarage_bones_fork.mesh") { Motion = steer },
                // The stock forks: the shanks in their sleeves and the swing arm.
                new VehiclePart("beepsgarage_bones_legs.mesh") { Motion = steer },
                new VehiclePart("beepsgarage_bones_arm.mesh"),
            ],
            Wheels = BonesWheels(),
            Seats = [new SeatDefinition(new Vector3(0, -3.03f, -2.66f)) { Clip = Poses.Handlebars, Name = "Rider", Driver = true, Side = 1, Secured = false }],
            Lights = [Lamp(0, 5.2f, 8.05f)],
            Horn = new HornDefinition { Pitch = 560, Interval = 1.2f, Harmonics = 5 },
            // The one long pipe, low on the right.
            Exhausts = [new ExhaustPipe(new Vector3(-2.95f, -4.1f, -9), Vector3.Normalize(new Vector3(0, 0.1f, -1))) { Scale = 0.7f }],
            WreckFire = new Vector3(0, 0, 1),
            WreckFireSize = 7,
            Slots =
            [
                EngineSlot(Components.SmallEngine) with
                {
                    Refuses = SmallOnly,
                    Mount = BonesBearers, Point = OnTop("bones", 3, 1.2f), Box = Beside("bones", 1, 1),
                    // Drawn smaller between the ribs than it lies on the ground, with what joins it to the frame.
                    Adapt = engine => engine with
                    {
                        Parts =
                        [
                            new VehiclePart(engine.Mesh!) { Offset = new Vector3(0, 0, 1.5f), Scale = 0.7f },
                            new VehiclePart("beepsgarage_bones_fitting_rattler.mesh") { Offset = -BonesBearers },
                        ],
                    },
                    Fit = (d, _) => Voiced(d, 1100),
                },
                // The hide under the neck.
                TankSlot(new Vector3(0, 2.5f, 2.5f), OnTop("bones", 0.5f, 2.5f), Beside("bones", -1, 2.5f)),
                TyreSlot(new Vector3(0, -3, BonesRear), OnTop("bones", 0, -8), Beside("bones", -1, -8)) with
                {
                    Adapt = tyres => tyres with { Weight = Tuning.BikeTyreKg },
                },
            ],
        };
    }

    static WheelDefinition[] BonesWheels()
    {
        const float radius = 3.4f, longest = 2.5f, rest = 0.4f, ground = -6.5f;
        // The mount over the axle's place at rest by what the travel drops it.
        var wheel = new WheelDefinition(new Vector3(0, ground + radius + (1 - rest) * longest * Tuning.SpringTravel, 0), radius)
        {
            Width = 1.3f, Travel = longest * Tuning.SpringTravel, Rest = rest, Frequency = 2, Damping = 0.5f, Mesh = TyreMesh, MeshSize = Vector2.One,
        };
        return
        [
            wheel with { Mount = wheel.Mount with { Z = BonesFront }, Steers = true },
            wheel with { Mount = wheel.Mount with { Z = BonesRear }, Driven = true },
        ];
    }
}
