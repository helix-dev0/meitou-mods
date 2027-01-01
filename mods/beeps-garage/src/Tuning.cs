using Meitou.Data.World;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// Every figure of how the vehicles and their parts perform, in one place. What the parts weigh and are worth is in <see cref="Parts"/>;
/// where things sit on a model is in the vehicle's own file. Units: kg, kW, litres, km/h; lengths are the game's (10 to a metre).
/// Most figures are Mad Beep's.
/// </summary>
static class Tuning
{
    /// <summary>
    /// An engine: its power, the litres it burns an hour at full power, the electricity its generator makes and how it sounds.
    /// </summary>
    public readonly record struct Motor(float Kw, float Burn, float Generates, float Idle, float Redline, EngineKind Sound, float Louder = 0);

    public static readonly Motor
        Small = new(11, 5.5f, 2, 2400, 9000, EngineKind.TwoStrokeTwin),
        Medium = new(80, 40, 6, 700, 5000, EngineKind.V6),
        Ancient = new(100, 18, 12, 900, 2900, EngineKind.Inline6);

    /// <summary>The speeder's core: light and thirsty, and it makes no electricity.</summary>
    public static readonly Motor SpeederCore = new(70, 42, 0, 1500, 7000, EngineKind.Inline6);

    /// <summary>
    /// A frame's built-in gearbox: the speed it cuts the drive at, the speed under which its pull grows no further (m/s; the lower, the
    /// harder it pulls from rest and up a slope) and the gears heard.
    /// </summary>
    public readonly record struct Box(float TopKmh, float Pull, int Gears);

    /// <summary>
    /// A chassis without its parts: its mass (kg, with the built-in springs, gearbox and drive), its health, what holds it back at speed
    /// (the larger of the two counts) and the load its springs and brakes are set for (kg).
    /// </summary>
    public readonly record struct Frame(float Mass, float Health, float Drag, float Resistance, float DesignLoad, Box Gearing);

    public static readonly Frame
        // 647 of frame, 40 of springs, 30 of gearbox.
        Rat = new(717, 500, 0.051f, 0.04808f, 100, new Box(100, 3, 4)),
        // 905 of frame, 40 of springs, 90 of gearbox, 45 of all-wheel drive.
        Puma = new(1080, 900, 0.12f, 0.12f, 100, new Box(85, 3, 4)),
        // 764 of pod, 40 of springs, 30 of gearbox.
        Halo = new(834, 600, 0.0425f, 0.0402f, 100, new Box(110, 3, 5)),
        // 37 of bone and hide, 15 of forks, 30 of gearbox.
        Bones = new(82, 180, 0.036f, 0.036f, 100, new Box(100, 3, 4));

    /// <summary>
    /// What the Puma's gearbox is with the small engine: low gears, without which its eleven kilowatts would not move the truck.
    /// </summary>
    public static readonly Box PumaLow = new(45, 1.5f, 6);

    /// <summary>
    /// The share of the built-in springs' travel against the longest ones the models are drawn for.
    /// </summary>
    public const float SpringTravel = 0.6f;

    public const float TankLitres = 30;

    /// <summary>
    /// The electricity a headlamp and the worked turrets draw (the game's units).
    /// </summary>
    public const float LampDraw = 1, CrossbowDraw = 0, HarpoonDraw = 3;

    /// <summary>
    /// The steepest slope (degrees, on dirt, from rest) a vehicle's power must take for it to move at all as fitted.
    /// </summary>
    public const float LeastClimb = 15;

    /// <summary>
    /// How the tyres' wheels compare to the bare wheels a chassis is drawn round: their radius and width.
    /// </summary>
    public const float TyreGrow = 1.03f, TyreWiden = 1.05f;

    /// <summary>
    /// What the tyre set weighs on the motorcycle, which takes only two thin ones of it.
    /// </summary>
    public const float BikeTyreKg = 12;

    /// <summary>
    /// Mad Beep's all-terrain tyres: rolling and grip on each ground.
    /// </summary>
    public static readonly GroundResponse Tyres = new(
    [
        new(0.13f, 0.67f),   // Sand
        new(0.055f, 0.85f),  // Grass
        new(0.018f, 0.95f),  // Concrete
        new(0.022f, 0.81f),  // Wood
        new(0.018f, 0.76f),  // Metal
        new(0.14f, 0.44f),   // Water
        new(0.07f, 0.75f),   // Mud
        new(0.07f, 0.58f),   // Snow (ash)
        new(0.046f, 0.88f),  // Dirt
    ]);

    /// <summary>
    /// The km/h of a unit a second.
    /// </summary>
    public const float KmhPerUnit = 0.36f;

    public static Gearing Gearing(Box box) =>
        // A hair over, as the game cuts off the decimals of the speed it shows.
        new() { TopSpeed = box.TopKmh / KmhPerUnit * 1.0002f, PullSpeed = box.Pull * 10, Gears = box.Gears };
}
