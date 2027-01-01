using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// Clicks close by: a hand-drawn vehicle turns and goes there, from any side; any other counts a near spot off its nose as reached.
/// </summary>
public class ShortMoveTests
{
    static readonly Dictionary<string, VehicleDefinition> Carts = new(TestVehicles.All)
    {
        [TestVehicles.HandCart] = TestVehicles.HandCartDefinition,
    };

    /// <summary>
    /// How near the clicked spot the cart's middle ends (units: 2 m).
    /// </summary>
    const float Close = 20;

    static (SimWorld Sim, Vehicle V, CharacterId Driver) Manned(string kind, float yaw = 0)
    {
        var sim = new SimWorld(definitions: Carts);
        var v = sim.Get(sim.Spawn(kind, yaw: yaw));
        var driver = sim.AddCharacter(30, 0, player: true);
        Assert.True(sim.Seat(v.Id, driver));
        sim.RunSeconds(2);
        return (sim, v, driver);
    }

    static void Click(SimWorld sim, CharacterId driver, Vector3 goal)
    {
        for (int k = 0; k < 3; k++)
        {
            sim.Send(tick => new MoveOrder([driver], goal) { Tick = tick });
            sim.Run(1);
        }

        sim.RunClick();
    }

    /// <summary>
    /// The spot <paramref name="distance"/> units from the vehicle's middle, <paramref name="degrees"/> round from its nose.
    /// </summary>
    static Vector3 Spot(Vehicle v, float degrees, float distance)
    {
        float a = degrees * MathF.PI / 180 + v.Yaw;
        return new Vector3(v.Position.X + distance * MathF.Sin(a), SimWorld.Ground, v.Position.Z + distance * MathF.Cos(a));
    }

    static float Off(Vehicle v, Vector3 goal) => Flat(v.Position, goal);

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    /// <summary>
    /// Runs until the order has ended and the vehicle stands, or <paramref name="seconds"/> are up: how far its middle went and how often it
    /// changed between going ahead and back.
    /// </summary>
    static (float Way, int Reversals, float Took) Settle(SimWorld sim, Vehicle v, float seconds)
    {
        float way = 0, took = 0;
        int reversals = 0, going = 0;
        var at = v.Position;
        while (took < seconds && (v.Route.Goal is not null || v.GroundSpeed > 1))
        {
            sim.Run(1);
            took += sim.World.TickSeconds;
            way += Flat(at, v.Position);
            at = v.Position;
            if (MathF.Abs(v.Speed) > 3 && MathF.Sign(v.Speed) != going)
            {
                if (going != 0) reversals++;
                going = MathF.Sign(v.Speed);
            }
        }

        return (way, reversals, took);
    }

    public static TheoryData<float, float> Round()
    {
        var spots = new TheoryData<float, float>();
        foreach (float distance in (float[])[20, 40, 60, 100])
            for (int degrees = 0; degrees < 360; degrees += 30)
                spots.Add(degrees, distance);

        return spots;
    }

    [Theory]
    [MemberData(nameof(Round))]
    public void AHandCartGoesToASpotCloseByFromAnySide(float degrees, float distance)
    {
        var (sim, v, driver) = Manned(TestVehicles.HandCart);
        using var _ = sim;
        var goal = Spot(v, degrees, distance);
        Click(sim, driver, goal);
        var (way, reversals, took) = Settle(sim, v, 30);

        Assert.True(v.Route is { Goal: null, Failure: RouteFailure.None } && v.GroundSpeed <= 1, $"still going after {took:0.0} s, {Off(v, goal):0} off");
        Assert.True(Off(v, goal) <= Close, $"ended {Off(v, goal):0.0} off, having gone {way:0} in {took:0.0} s");
        Assert.True(way <= 3 * distance + 60 && reversals <= 2 && took <= 15, $"went {way:0} in {took:0.0} s with {reversals} reversals");
    }

    /// <summary>
    /// A building beside the cart: spots against its face, just inside it and deep inside it, with the face close by and farther off. The order ends, the cart
    /// stands as near as it gets, and it neither circles nor goes back and forth on the way.
    /// </summary>
    [Theory]
    [InlineData(30, 27)]
    [InlineData(30, 35)]
    [InlineData(30, 70)]
    [InlineData(60, 57)]
    [InlineData(60, 70)]
    public void AHandCartGetsAsNearAsItCanToASpotAtAWallAndStands(float face, float aside)
    {
        var (sim, v, driver) = Manned(TestVehicles.HandCart);
        using var _ = sim;
        sim.Environment.Build(new Vector3(face, SimWorld.Ground, -2000), new Vector3(400, SimWorld.Ground + 40, 2000));
        sim.RunSeconds(2);
        var from = v.Position;
        var goal = new Vector3(from.X + aside, SimWorld.Ground, from.Z);
        Click(sim, driver, goal);
        var (way, reversals, took) = Settle(sim, v, 60);

        Assert.True(v.Route.Goal is null && v.GroundSpeed <= 1, $"still going after {took:0.0} s, {Off(v, goal):0} off, gone {way:0}");
        Assert.True(way <= 150 && reversals <= 4 && took <= 20 && v.Damage == 0, $"gone {way:0} in {took:0.0} s, {reversals} reversals, damage {v.Damage}");
        Assert.True(Off(v, goal) <= MathF.Max(Close, Flat(from, goal)) + 1, $"ended {Off(v, goal):0} off, having started {Flat(from, goal):0} off");
        var stood = v.Position;
        sim.RunSeconds(10);
        Assert.True(Vector3.Distance(stood, v.Position) < 2 && v.Route.Goal is null, $"moved on {Vector3.Distance(stood, v.Position):0.0}");
    }

    /// <summary>
    /// Farther off it goes all the way too: a spot off its nose just over 50 m away counted as reached as soon as the cart moved.
    /// </summary>
    [Theory]
    [InlineData(70, 500.3f)]
    [InlineData(90, 500.3f)]
    [InlineData(120, 500.3f)]
    [InlineData(70, 501)]
    [InlineData(90, 501)]
    [InlineData(180, 505)]
    [InlineData(180, 520)]
    [InlineData(90, 520)]
    [InlineData(180, 600)]
    [InlineData(0, 700)]
    [InlineData(180, 1500)]
    public void AHandCartGoesAllTheWayToASpotFartherOff(float degrees, float distance)
    {
        var (sim, v, driver) = Manned(TestVehicles.HandCart);
        using var _ = sim;
        var goal = Spot(v, degrees, distance);
        Click(sim, driver, goal);
        var (way, reversals, took) = Settle(sim, v, 60);

        Assert.True(v.Route is { Goal: null, Failure: RouteFailure.None } && Off(v, goal) <= Close, $"ended {Off(v, goal):0} off, having gone {way:0} in {took:0.0} s");
        Assert.True(way <= 1.2f * distance + 60 && reversals <= 2, $"went {way:0} with {reversals} reversals");
    }

    /// <summary>
    /// What is not drawn by hand does as it always did.
    /// </summary>
    [Theory]
    [InlineData(TestVehicles.Car)]
    [InlineData(TestVehicles.Cart)]
    public void AnyOtherCountsASpotCloseByOffItsNoseAsReached(string kind)
    {
        var (sim, v, driver) = Manned(kind);
        using var _ = sim;
        var goal = Spot(v, 90, 40);
        var from = v.Position;
        Click(sim, driver, goal);
        Settle(sim, v, 20);

        Assert.True(v.Route.Goal is null && Off(v, from) < 5, $"{kind}: moved {Off(v, from):0.0}");
    }
}
