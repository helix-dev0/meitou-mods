using System.Numerics;
using Meitou.Data.World;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

static partial class Vehicles
{
    public const string WagonId = "beepsgarage-wagon";

    /// <summary>The wagon's seat in the shafts.</summary>
    public const int WagonShafts = 3;

    /// <summary>
    /// The middle of the wagon's picture, ahead of the vehicle's origin: the shafts reach far in front of the body.
    /// </summary>
    const float WagonMiddle = 14;

    /// <summary>
    /// The Wagon: a scrap cart with a load bed, a coachman and a passenger on the front bench and one on the tail bench, drawn by a
    /// garru or a bull in the shafts. No engine: the animal's strength is all that moves it.
    /// </summary>
    static VehicleDefinition Wagon() => new(WagonId)
    {
        Name = "Wagon",
        Size = new Vector3(19, 7, 32),
        CentreOfMass = new Vector3(0, -3, 0),
        // The frame alone; the wheels and the harness weigh what their items do.
        Mass = 240,
        Health = 900,
        DesignLoad = 800,
        Power = VehiclePower.Manual() with { ManualWatts = new(4000, 8000) },
        TopSpeed = 120,
        MaxSteer = 0.35f,
        Braking = 80,
        Gearing = new Gearing { PullSpeed = 6 },
        // Iron rims on big wheels: no ground holds them back more than this.
        Ground = new GroundResponse([.. Enumerable.Range(0, GroundResponse.Count).Select(i => GroundResponse.Default[(GroundType)i])
            .Select(g => g with { Rolling = MathF.Min(g.Rolling, 0.08f) })]),
        Draught = new DraughtDefinition(),
        Impacts = Impacts,
        Horn = null,
        Parts = [new VehiclePart("beepsgarage_wagon_body.mesh")],
        Wheels =
        [
            WagonWheel(1, -2.7f, -10, 5.5f, "rear") with { Driven = true },
            WagonWheel(-1, -2.7f, -10, 5.5f, "rear") with { Driven = true },
            WagonWheel(1, -3.7f, 10, 4.5f, "front") with { Steers = true },
            WagonWheel(-1, -3.7f, 10, 4.5f, "front") with { Steers = true },
        ],
        Seats =
        [
            WagonBench(-3.1f, 10.5f) with { Name = "Coachman", Driver = true },
            WagonBench(3.1f, 10.5f) with { Name = "Passenger", Side = 1 },
            // Faces back, over the tail.
            WagonBench(0, -12) with { Name = "Tail bench", Yaw = MathF.PI },
            new SeatDefinition(new Vector3(0, -9, 36)) { Name = "Shafts", Walks = true, Animals = true },
        ],
        Inventory = new InventoryDefinition(20, 14) { StackMult = 5 },
        Picture = "pictures/beepsgarage_wagon_top.png",
        PictureSize = Heights["wagon"],
        Slots =
        [
            new SlotDefinition("wheels")
            {
                Name = "Wheels", Kind = Components.WagonWheelsKind, Width = Components.WagonWheels.Width, Height = Components.WagonWheels.Height,
                Required = true, Stock = Components.WagonWheels, Draws = false, Mount = new Vector3(9.2f, -3.5f, -10),
                Point = OnTop("wagon", 9.2f, -10 - WagonMiddle), Box = Beside("wagon", 1, -10 - WagonMiddle),
                Empty = SlotDefinition.NoWheels,
            },
            new SlotDefinition("harness")
            {
                Name = "Harness", Kind = Components.HarnessKind, Width = Components.Harness.Width, Height = Components.Harness.Height,
                Required = true, Stock = Components.Harness,
                Point = OnTop("wagon", 0, 34 - WagonMiddle), Box = Beside("wagon", -1, 34 - WagonMiddle),
            },
        ],
    };

    /// <summary>
    /// A wheel of the wagon on <paramref name="side"/> (1 its left, -1 its right), its model <c>wagon_wheel_<paramref name="axle"/></c>.
    /// </summary>
    static WheelDefinition WagonWheel(int side, float y, float z, float radius, string axle) => new(new Vector3(side * 9.2f, y, z), radius)
    {
        Width = 1.4f, Travel = 1.6f, Rest = 0.5f, Frequency = 2, Damping = 0.3f,
        Mesh = $"beepsgarage_wagon_wheel_{axle}.mesh", MeshSize = new Vector2(radius, 1.4f), Mirrored = side < 0,
    };

    /// <summary>A place on one of the wagon's benches: open, and no animal's.</summary>
    static SeatDefinition WagonBench(float x, float z) => new(new Vector3(x, -1, z)) { Secured = false, Animals = false };
}
