using System.Numerics;
using Meitou.Data.World;
using Meitou.Modding;
using VehicleFramework;
using VehicleFramework.Vehicles;

namespace HandCart;

/// <summary>
/// The hand cart: a two-wheeled cart pulled by one character, with a load bed for goods and one passenger. Its records
/// (<see cref="HandCartData"/>), its vehicle definition here (the framework does the driving and the picking up) and setting
/// it down from the item (<see cref="HandCartUse"/>).
/// </summary>
public sealed class HandCartMod : IMod, IModDataPhase
{
    public const string Id = "handcart";

    public void EditData(ModDataContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        HandCartData.Edit(context);
    }

    public void Initialize(ModContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var vehicles = context.Dependency<VehicleFrameworkMod>(VehicleFrameworkMod.Id)
            ?? throw new InvalidOperationException("VehicleFrameworkMP is not loaded.");
        vehicles.AddVehicle(Cart());
        context.AddItemUse(HandCartData.ItemId, HandCartUse.SetDown);
    }

    // Vehicle space: x to the left, y up, z forward, from the middle of the physics box; 10 units to a metre.
    // The model's measures are art/build.py's.

    /// <summary>The ground's height under the standing cart.</summary>
    const float Ground = -7;
    /// <summary>The two road wheels: their radius and width, half the track between them and the axle's place along the cart.</summary>
    const float WheelRadius = 4.5f, WheelWidth = 1.2f, WheelSide = 6.15f, Axle = -1.5f;
    /// <summary>The hidden third wheel under the front of the bed: the framework needs three, and it steers.</summary>
    const float PropRadius = 3.5f, PropForward = 8;
    /// <summary>
    /// The wheels' suspension. Its springs and dampers are sized for the mass with the design load, several times the empty cart's: stiffer,
    /// more damped or a higher design load than these and the empty cart bounces onto its back.
    /// </summary>
    const float Travel = 2, Rest = 0.5f, Frequency = 2, Damping = 0.3f;

    /// <summary>The load bed: its floor's top and its middle along the cart.</summary>
    const float BedTop = -1, BedMiddle = -1;

    /// <summary>Where the puller's feet are: between the shafts, just behind the bar.</summary>
    const float PullerForward = 16.4f;
    /// <summary>The bar in the puller's hands (art/build.py BAR_Z, BAR_Y): how far ahead of the middle it is and how high off the ground.</summary>
    const float BarForward = 18.6f, BarHeight = 10;

    /// <summary>
    /// The game's <c>sleepinbed</c> clip holds the body this far to the right of the character's own point and this far above it (its
    /// middle 1 behind the point, the head last): the passenger's seat is that much to the other side and lower, so the body lies on the bed.
    /// The body is longer than the bed, so the seat is 1 further back than its middle: the feet stop at the front board.
    /// </summary>
    const float LieAside = 11.8f, LieAbove = 6;

    static VehicleDefinition Cart() => new(Id)
    {
        Name = "Hand cart",
        // An empty, undamaged one can be picked up again as the item it was set down from.
        PackedItem = HandCartData.ItemId,
        // A wreck is picked up for what iron is left of it: 2 Iron Plates.
        WreckItem = "42159-gamedata.base",
        WreckCount = 2,
        Size = new Vector3(14, 6, 18),
        Mass = 60,
        // Low, between the wheels: at the framework's default, 5 above the ground, the empty cart shakes on its tyres,
        // which takes the grip its pull needs (it stalls on a gentle slope). Ahead of the axle (1.5 behind the middle), as a loaded
        // cart's weight goes to the bar: at the middle, its drive reared it on a hill and its driver held it back (an empty one got up
        // 18 degrees at most, 26 with it here).
        CentreOfMass = new Vector3(0, -4, 1),
        // Its pull grows down to 0.35 m/s, not the usual 0.5: a creep up a hill. Speeds above it are the same; hills are steeper by
        // about half (a strength 40 puller with a full load got up 12 degrees, 20 with it).
        Gearing = new Gearing { PullSpeed = 3.5f },
        DesignLoad = 250,
        // Muscle only: the puller's strength, 0 to 100, gives the watts. The pace is never over the puller's own running speed.
        Power = VehiclePower.Manual() with { ManualWatts = new Vector2(400, 2000) },
        TopSpeed = 150,
        MaxSteer = 0.8f,
        // Twice the default: brakes are sized for the cart with its design load, and one with 800 kg, let go on a 20 degree hill, rolled away.
        Braking = 160,
        Health = 500,
        Horn = null,
        Ground = Rolling(),
        Wheels =
        [
            Road(WheelSide),
            Road(-WheelSide) with { Mirrored = true },
            new WheelDefinition(new Vector3(0, Mount(PropRadius), PropForward), PropRadius)
            {
                Travel = Travel, Rest = Rest, Frequency = Frequency, Damping = Damping, Width = 1.2f, Share = 0.5f, Steers = true,
            },
        ],
        Parts = [new VehiclePart("handcart_body.mesh")],
        Seats =
        [
            new SeatDefinition(new Vector3(0, Ground, PullerForward)) { Name = "Bar", Driver = true, Walks = true, Grip = new Vector3(0, Ground + BarHeight, BarForward) },
            new SeatDefinition(new Vector3(LieAside, BedTop - LieAbove, BedMiddle))
            {
                Name = "Bed", Clip = "sleepinbed", Secured = false, Animals = false, OnlyDown = true,
            },
        ],
        // Raw iron is 3 by 2 cells and does not stack: five to a place here, in 4 by 4 places, is 80 of them (720 kg).
        Inventory = new InventoryDefinition(12, 8) { StackMult = 5 },
    };

    /// <summary>The mount height at which a wheel of this radius stands on <see cref="Ground"/>.</summary>
    static float Mount(float radius) => Ground + radius + (1 - Rest) * Travel;

    static WheelDefinition Road(float x) => new(new Vector3(x, Mount(WheelRadius), Axle), WheelRadius)
    {
        Travel = Travel, Rest = Rest, Frequency = Frequency, Damping = Damping, Width = WheelWidth, Driven = true,
        Mesh = "handcart_wheel.mesh",
    };

    /// <summary>The framework's ground values, with sand costing half as much to roll over: a light cart on wide wheels.</summary>
    static GroundResponse Rolling() => new(
    [
        .. Enumerable.Range(0, GroundResponse.Count).Select(i => (GroundType)i).Select(type => type == GroundType.Sand
            ? GroundResponse.Default[type] with { Rolling = GroundResponse.Default[type].Rolling / 2 }
            : GroundResponse.Default[type]),
    ]);
}
