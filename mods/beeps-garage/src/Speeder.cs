using System.Numerics;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

static partial class Vehicles
{
    public const string SpeederId = "beepsgarage-speeder";

    /// <summary>The litres of the tank built into the speeder's frame.</summary>
    const float SpeederLitres = 12;

    /// <summary>
    /// The Speeder: a one-seat frame of bent pipe that floats on a lift pod of the old world. It rides on four pads with nothing drawn,
    /// and settles onto its skids with its engine off.
    /// </summary>
    static VehicleDefinition Speeder() => new(SpeederId)
    {
        Name = "Speeder",
        Size = new Vector3(8, 6, 26),
        // Wider than it is for the physics: what keeps its roll steady.
        MassSize = new Vector3(16, 6, 26),
        CentreOfMass = new Vector3(0, -1, 0),
        // The frame with its saddle; the hover unit and the core weigh what their items do.
        Mass = 128,
        DesignLoad = 100,
        Health = 150,
        Power = VehiclePower.Engine(0),
        Resistance = 0.065f,
        Drag = 0.036f,
        MaxSteer = 0.7f,
        Braking = 60,
        // It touches no ground: the same over all of them.
        Ground = new GroundResponse([.. Enumerable.Repeat(new GroundGrip(0.01f, 0.6f), GroundResponse.Count)]),
        Crashes = new CrashDefinition { MinG = 2.5f, BreakSpeed = 7, RiderMinG = 4 },
        Impacts = Impacts,
        Hover = new HoverDefinition(),
        FuelCapacity = SpeederLitres,
        Parts = [new VehiclePart("beepsgarage_speeder_body.mesh")],
        Wheels = [.. SpeederPads()],
        Seats = [new SeatDefinition(new Vector3(0, -1, -3)) { Clip = Poses.Handlebars, Name = "Rider", Driver = true, Side = 1, Secured = false }],
        Inventory = new InventoryDefinition(4, 4) { Stacks = false },
        Horn = new HornDefinition { Pitch = 640, Interval = 1.25f, Harmonics = 4 },
        WreckFire = new Vector3(0, 0, 3),
        WreckFireSize = 7,
        Picture = "pictures/beepsgarage_speeder_top.png",
        PictureSize = Heights["speeder"],
        Slots =
        [
            new SlotDefinition("hover")
            {
                Name = "Hover unit", Kind = Components.HoverKind, Width = Components.HoverUnit.Width, Height = Components.HoverUnit.Height,
                Required = true, Stock = Components.HoverUnit, Mount = new Vector3(0, -4.5f, 0),
                Point = OnTop("speeder", 0, -2), Box = Beside("speeder", 1, -4),
            },
            EngineSlot(Components.SpeederCore) with
            {
                Mount = new Vector3(0, -0.65f, 2.9f), Point = OnTop("speeder", 0, 4), Box = Beside("speeder", -1, 4),
            },
        ],
    };

    /// <summary>The four lift pads, front and rear of each side.</summary>
    static IEnumerable<WheelDefinition> SpeederPads() =>
        from z in new[] { 9f, -9f }
        from x in new[] { 8f, -8f }
        select new WheelDefinition(new Vector3(x, -3, z), 2)
        {
            Width = 2, Travel = 8, Rest = 0.5f, Frequency = 1.1f, Damping = 0.6f, Steers = z > 0, Driven = z < 0,
        };
}
