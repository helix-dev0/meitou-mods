using System.Numerics;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// What the four vehicles share: their slots for engine, tyres and tank, their wheels' tyres, their lamps and their places in the vehicle
/// window. Ported from Mad Beep.
/// </summary>
static partial class Vehicles
{
    public const string RatId = "beepsgarage-rat", PumaId = "beepsgarage-puma", HaloId = "beepsgarage-halo", BonesId = "beepsgarage-bones";

    /// <summary>
    /// The chassis' bare wheel's model (unit radius and width), drawn only with tyres: a chassis without them has no wheels.
    /// </summary>
    const string TyreMesh = "beepsgarage_tyre_allterrain.mesh";

    static readonly CharacterImpacts Impacts = new() { Blunt = 120, Cut = 15 };

    static readonly DrivetrainDefinition Drivetrain = new("beepsgarage_drivetrain_rod.mesh");

    /// <summary>
    /// Every vehicle, in the order they are had.
    /// </summary>
    public static VehicleDefinition[] All =>
    [
        // A wreck, once its parts are out, is picked up as its frame's wrecked item.
        .. new[] { Rat(), Bones(), Puma(), Halo(), Wagon(), Speeder() }.Select(v => v with
        {
            WreckItem = Parts.BrokenId(FrameUse.Rows.First(r => r.Vehicle == v.Id).Frame),
        }),
    ];

    /// <summary>
    /// The chassis a <see cref="Tuning.Frame"/> stands for, without its parts.
    /// </summary>
    static VehicleDefinition Chassis(string id, string name, string picture, Tuning.Frame frame) => new(id)
    {
        Name = name,
        Mass = frame.Mass,
        Health = frame.Health,
        Drag = frame.Drag,
        Resistance = frame.Resistance,
        DesignLoad = frame.DesignLoad,
        Gearing = Tuning.Gearing(frame.Gearing),
        // The power comes from the engine fitted.
        Power = VehiclePower.Engine(0),
        LeastClimb = Tuning.LeastClimb,
        Impacts = Impacts,
        Picture = $"pictures/beepsgarage_{picture}_top.png",
        PictureSize = Heights[picture],
    };

    static SlotDefinition EngineSlot(ComponentDefinition stock) => new("engine")
    {
        Name = "Engine", Kind = stock.Kind, Width = stock.Width, Height = stock.Height, Required = true, Stock = stock,
    };

    /// <summary>
    /// A slot's rule for the frames too light for the medium engine.
    /// </summary>
    static string? SmallOnly(ComponentDefinition engine) => engine.Id == Components.SmallEngine.Id ? null : "This part is not compatible with this vehicle.";

    static SlotDefinition TankSlot(Vector3 mount, Vector2 point, Vector2 box) => new("tank")
    {
        Name = "Fuel tank", Kind = Components.TankKind, Width = Components.FuelTank.Width, Height = Components.FuelTank.Height,
        Required = true, Stock = Components.FuelTank, Draws = false, Mount = mount, Point = point, Box = box,
    };

    static SlotDefinition TyreSlot(Vector3 mount, Vector2 point, Vector2 box) => new("tyres")
    {
        Name = "Tyres", Kind = Components.TyreKind, Width = Components.Tyres.Width, Height = Components.Tyres.Height,
        Required = true, Stock = Components.Tyres, Draws = false, Mount = mount, Point = point, Box = box,
        Empty = SlotDefinition.NoWheels,
        Fit = (d, _) => Shod(d),
    };

    static SlotDefinition BaySlot(Vector2 point, Vector2 box, Func<ComponentDefinition, ComponentDefinition> adapt) => new("bay")
    {
        Name = "Rear bay", Kind = Components.BayKind, Width = Components.Bench.Width, Height = Components.Bench.Height,
        Point = point, Box = box, Adapt = adapt,
    };

    /// <summary>
    /// A chassis' wheels with their tyres on: a little bigger and wider than the bare ones, and out by half of what they gain in width.
    /// </summary>
    static VehicleDefinition Shod(VehicleDefinition d) => d with
    {
        Wheels =
        [
            .. d.Wheels.Select(w =>
            {
                float width = w.TreadWidth * Tuning.TyreWiden;
                return w with
                {
                    Radius = w.Radius * Tuning.TyreGrow, Width = width,
                    Mount = w.Mount with { X = w.Mount.X + MathF.Sign(w.Mount.X) * (width - w.TreadWidth) / 2 },
                };
            }),
        ],
    };

    /// <summary>
    /// What a bay's or a bed's part is on a vehicle: drawn as <paramref name="mesh"/>, its seats where this vehicle has them.
    /// </summary>
    static ComponentDefinition Dressed(ComponentDefinition part, string mesh, params SeatDefinition[] seats) =>
        part with { Parts = [new VehiclePart(mesh)], Seats = seats.Length > 0 ? seats : part.Seats };

    static VehicleDefinition Voiced(VehicleDefinition d, float reach) =>
        d.EngineSound is { } sound ? d with { EngineSound = sound with { Reach = reach } } : d;

    static VehicleLight Lamp(float x, float y, float z) => new(new Vector3(x, y, z), new Vector3(0, -0.1f, 1)) { Draw = Tuning.LampDraw };

    // The vehicle window: each picture's width and length in the vehicle's units (Mad Beep's build scripts print them) and how tall it is
    // drawn (layout pixels).
    static readonly Dictionary<string, Vector2> Tops = new()
    {
        ["rat"] = new(24, 50), ["puma"] = new(22, 50), ["halo"] = new(27, 51), ["bones"] = new(9, 24),
        ["wagon"] = new(24, 64), ["speeder"] = new(11, 31),
    };

    static readonly Dictionary<string, float> Heights = new() { ["rat"] = 450, ["puma"] = 480, ["halo"] = 405, ["bones"] = 480, ["wagon"] = 480, ["speeder"] = 450 };

    const float BlockWidth = 140, ColumnGap = 38;

    /// <summary>
    /// A slot's place on its vehicle's picture, over the thing it stands for.
    /// </summary>
    static Vector2 OnTop(string vehicle, float x, float z) => VehicleDefinition.OnPicture(Tops[vehicle], x, z);

    /// <summary>
    /// A slot's box in the column on <paramref name="side"/> of the picture (1 its left, -1 its right), level with
    /// <paramref name="z"/> forward.
    /// </summary>
    static Vector2 Beside(string vehicle, int side, float z)
    {
        var top = Tops[vehicle];
        float unit = top.Y / Heights[vehicle];
        return OnTop(vehicle, side * (top.X / 2 + (ColumnGap + BlockWidth / 2) * unit), z);
    }
}
