using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// An order ends near its goal only when the way there is done or gets no shorter: one whose way winds round something keeps going, and one it
/// can't get to ends all the same.
/// </summary>
public class ArrivalTests
{
    static readonly Dictionary<string, VehicleDefinition> s_definitions = new(TestVehicles.All)
    {
        [TestVehicles.Speeder] = TestVehicles.SpeederDefinition,
    };

    /// <summary>
    /// A ridge too steep for anything along x from -150 on, 300 units this side of the goal of <see cref="RoundARidge"/>.
    /// </summary>
    static float Ridge(float x, float z) => 3 * Math.Clamp(MathF.Min(MathF.Min(x + 150, 6000 - x), 30 - MathF.Abs(z - 2700)), 0, 30);

    static (SimWorld Sim, Vehicle V, CharacterId Driver) Manned(string kind, float x, float z, float yaw, Func<float, float, float>? shape = null)
    {
        var sim = new SimWorld(definitions: s_definitions, shape: shape);
        var id = sim.Spawn(kind, x, z, yaw);
        var driver = sim.AddCharacter(x - 20, z, player: true);
        Assert.True(sim.Seat(id, driver));
        sim.RunSeconds(6);
        return (sim, sim.Get(id), driver);
    }

    /// <summary>
    /// Sends it to <paramref name="goal"/> and runs until the order has ended and it stands, or <paramref name="seconds"/> are up.
    /// </summary>
    static void Go(SimWorld sim, Vehicle v, CharacterId driver, Vector3 goal, float seconds)
    {
        sim.Send(tick => new MoveOrder([driver], goal) { Tick = tick });
        sim.RunClick();
        sim.Run(2);
        for (int i = 0; i < 30 * seconds && (v.Route.Goal is not null || v.GroundSpeed > 1); i++) sim.Run(1);
    }

    static float Off(Vehicle v, Vector3 goal) => Vector2.Distance(new(v.Position.X, v.Position.Z), new(goal.X, goal.Z));

    [Theory]
    [InlineData(TestVehicles.Car)]
    [InlineData(TestVehicles.Speeder)]
    public void RoundARidge(string kind)
    {
        var (sim, v, driver) = Manned(kind, 1500, 2500, -MathF.PI / 2, Ridge);
        using var _ = sim;
        var goal = new Vector3(0, SimWorld.Ground, 3000);
        Go(sim, v, driver, goal, 120);
        TestContext.Current.TestOutputHelper!.WriteLine($"stands {Off(v, goal):0.0} off at {v.Position.X:0},{v.Position.Z:0}, reached {v.Route.Reached}");

        Assert.Null(v.Route.Goal);
        // At the goal: its middle within its own half length of it, and 10 units.
        Assert.InRange(Off(v, goal), 0, v.Definition.Size.Z / 2 + 10);
    }

    /// <summary>
    /// A spot right behind a wall, the way to it round the wall's end: it sets off away from it and turns, and that is no end of the order.
    /// </summary>
    [Theory]
    [InlineData(TestVehicles.Car)]
    [InlineData(TestVehicles.Speeder)]
    public void RoundAWallToASpotBehindIt(string kind)
    {
        var (sim, v, driver) = Manned(kind, 0, 0, 0);
        using var _ = sim;
        sim.Environment.Build(new Vector3(400, SimWorld.Ground, -600), new Vector3(450, SimWorld.Ground + 40, 600));
        sim.RunSeconds(2);
        var goal = new Vector3(500.5f, SimWorld.Ground, 0);
        Go(sim, v, driver, goal, 120);
        TestContext.Current.TestOutputHelper!.WriteLine($"stands {Off(v, goal):0.0} off at {v.Position.X:0},{v.Position.Z:0}");

        Assert.Null(v.Route.Goal);
        Assert.InRange(Off(v, goal), 0, v.Definition.Size.Z / 2 + 30);
    }

    /// <summary>
    /// A spot inside a building, or against its face.
    /// </summary>
    [Theory]
    [InlineData(TestVehicles.Car, 150, 165)]
    [InlineData(TestVehicles.Car, 150, 250)]
    [InlineData(TestVehicles.Car, 400, 402)]
    [InlineData(TestVehicles.Car, 400, 500)]
    [InlineData(TestVehicles.Speeder, 150, 165)]
    [InlineData(TestVehicles.Speeder, 400, 402)]
    [InlineData(TestVehicles.Speeder, 400, 500)]
    public void ASpotAtAWallEndsTheOrder(string kind, float face, float aside)
    {
        var (sim, v, driver) = Manned(kind, 0, 0, 0);
        using var _ = sim;
        sim.Environment.Build(new Vector3(face, SimWorld.Ground, -600), new Vector3(face + 100, SimWorld.Ground + 40, 600));
        sim.RunSeconds(2);
        Ends(sim, v, driver, new Vector3(aside, SimWorld.Ground, 0));
    }

    /// <summary>
    /// A spot in a yard walled all round: with no way in, with a gap in its far side too narrow to get through, and with one wide enough.
    /// </summary>
    [Theory]
    [InlineData(TestVehicles.Car, 0)]
    [InlineData(TestVehicles.Car, 12)]
    [InlineData(TestVehicles.Car, 60)]
    [InlineData(TestVehicles.Speeder, 0)]
    [InlineData(TestVehicles.Speeder, 60)]
    public void ASpotInAYardEndsTheOrder(string kind, float gap)
    {
        var (sim, v, driver) = Manned(kind, 0, 0, 0);
        using var _ = sim;
        const float Middle = 400, Half = 60, Wall = 10, Height = SimWorld.Ground + 40;
        void Build(float x0, float z0, float x1, float z1) =>
            sim.Environment.Build(new Vector3(x0, SimWorld.Ground, z0), new Vector3(x1, Height, z1));
        Build(-Half - Wall, Middle - Half - Wall, Half + Wall, Middle - Half);
        Build(-Half - Wall, Middle - Half, -Half, Middle + Half);
        Build(Half, Middle - Half, Half + Wall, Middle + Half);
        Build(-Half - Wall, Middle + Half, -gap / 2, Middle + Half + Wall);
        Build(gap / 2, Middle + Half, Half + Wall, Middle + Half + Wall);
        sim.RunSeconds(2);
        Ends(sim, v, driver, new Vector3(0, SimWorld.Ground, Middle));
    }

    /// <summary>
    /// The order ends within two minutes and the vehicle stands: either as near as it gets, or given up, the player told.
    /// </summary>
    static void Ends(SimWorld sim, Vehicle v, CharacterId driver, Vector3 goal)
    {
        sim.World.TakeMessages();
        Go(sim, v, driver, goal, 120);
        var told = sim.World.TakeMessages();
        var at = v.Position;
        TestContext.Current.TestOutputHelper!.WriteLine($"stands {Off(v, goal):0.0} off at {at.X:0},{at.Z:0}, reached {v.Route.Reached}, told [{string.Join(" | ", told)}]");

        Assert.True(v.Route.Goal is null && v.GroundSpeed <= 1, $"still going, {Off(v, goal):0} off");
        Assert.True(v.Route.Reached || told.Count > 0, "given up and nobody told");
        sim.RunSeconds(10);
        Assert.True(Vector3.Distance(at, v.Position) < 2 && v.Route.Goal is null, $"moved on {Vector3.Distance(at, v.Position):0.0}");
    }
}
