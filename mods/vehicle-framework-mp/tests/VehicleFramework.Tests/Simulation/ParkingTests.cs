using System.Numerics;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Ground;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// A ground vehicle left alone on a hill stands there: its brake fully on holds as far as its tyres grip, and one put there starts on its wheels
/// as the ground lies.
/// </summary>
public class ParkingTests
{
    /// <summary>
    /// The most a parked vehicle may move (units).
    /// </summary>
    const float Stays = 5;

    static readonly Dictionary<string, VehicleDefinition> s_definitions = new()
    {
        [TestVehicles.Wagon] = TestVehicles.WagonDefinition,
        [TestVehicles.HandCart] = TestVehicles.HandCartDefinition with { Inventory = new InventoryDefinition(12, 8) },
        [TestVehicles.Bike] = TestVehicles.All[TestVehicles.Bike],
    };

    static readonly ComponentDefinition s_load = new("test-load-800") { Name = "Load", Kind = "load", Width = 2, Height = 2, Weight = 800 };

    /// <summary>
    /// The Ashlands' ground everywhere.
    /// </summary>
    sealed class Ash : IGroundTypes
    {
        public GroundType? Terrain(float x, float z) => GroundType.Ash;

        public GroundType? Building(Vector3 point, bool inside) => GroundType.Ash;
    }

    static float Rise(float degrees) => MathF.Tan(degrees * MathF.PI / 180);

    /// <summary>
    /// A hill climbing toward +z at <paramref name="degrees"/>.
    /// </summary>
    static SimWorld Hill(float degrees, bool ash = false) =>
        new(definitions: s_definitions, components: [s_load], shape: (_, z) => Rise(degrees) * z, ground: ash ? new Ash() : null);

    static float Moved(Vehicle v, Vector3 from) => Vector2.Distance(new(from.X, from.Z), new(v.Position.X, v.Position.Z));

    static Vector3 Up(Vehicle v) => Vector3.Transform(Vector3.UnitY, v.Rotation);

    static Vector3 Ahead(Vehicle v) => Vector3.Transform(Vector3.UnitZ, v.Rotation);

    [Theory]
    [InlineData(TestVehicles.Wagon, 0, 25, false, false)]
    [InlineData(TestVehicles.Wagon, 0, 25, false, true)]
    [InlineData(TestVehicles.Wagon, 0, 20, true, true)]
    [InlineData(TestVehicles.Wagon, 800, 25, false, false)]
    [InlineData(TestVehicles.Wagon, 800, 25, false, true)]
    [InlineData(TestVehicles.Wagon, 800, 20, true, true)]
    [InlineData(TestVehicles.HandCart, 0, 25, false, true)]
    [InlineData(TestVehicles.HandCart, 800, 25, false, false)]
    [InlineData(TestVehicles.HandCart, 800, 25, false, true)]
    [InlineData(TestVehicles.HandCart, 800, 20, true, true)]
    public void LeftOnAHillItStands(string definition, float load, float degrees, bool ash, bool noseDown)
    {
        using var sim = Hill(degrees, ash);
        var id = sim.Spawn(definition);
        var v = sim.Get(id);
        if (load > 0) Assert.True(v.Inventories[0].Add(VehicleComponents.Item(sim.Vehicles.Factory, s_load)));
        // Set on the slope by hand, so that only the brakes are looked at.
        var normal = Vector3.Normalize(new Vector3(0, 1, -Rise(degrees)));
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -degrees * MathF.PI / 180) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, noseDown ? MathF.PI : 0);
        var start = new Vector3(0, SimWorld.Ground, 0);
        sim.Send(tick => new PlaceVehicle(id, start + normal * VehicleFitting.Stance(v.Definition), Quaternion.Normalize(turn)) { Tick = tick });
        sim.RunSeconds(20);

        Assert.InRange(Moved(v, start), 0, Stays);
        Assert.True(v.Held, $"not parked, going {v.Velocity.Length():0.0}");
    }

    [Theory]
    [InlineData(TestVehicles.Wagon, 0)]
    [InlineData(TestVehicles.Wagon, 90)]
    [InlineData(TestVehicles.Wagon, 180)]
    [InlineData(TestVehicles.Wagon, 225)]
    [InlineData(TestVehicles.HandCart, 45)]
    [InlineData(TestVehicles.HandCart, 180)]
    public void SpawnedOnAHillItStartsOnItsWheels(string definition, float degreesRound)
    {
        const float Steepness = 22;
        using var sim = Hill(Steepness);
        float yaw = degreesRound * MathF.PI / 180;
        var v = sim.Get(sim.Spawn(definition, yaw: yaw));
        var start = v.Position;

        var normal = Vector3.Normalize(new Vector3(0, 1, -Rise(Steepness)));
        Assert.InRange(Vector3.Dot(Up(v), normal), 0.9999f, 1.0001f);
        Assert.Equal(0, MathF.IEEERemainder(v.Yaw - yaw, MathF.Tau), 0.001f);
        float least = 1;
        for (int i = 0; i < 300; i++)
        {
            sim.Run(1);
            least = MathF.Min(least, Vector3.Dot(Up(v), normal));
        }

        // It settles on its springs; thrown by wheels that started in the ground it leaned far over.
        Assert.InRange(least, MathF.Cos(10 * MathF.PI / 180), 1.0001f);
        Assert.InRange(Moved(v, start), 0, Stays);
    }

    [Fact]
    public void MovedOntoASlopeItLiesAsTheGroundDoes()
    {
        using var sim = Hill(6);
        var v = sim.Get(sim.Spawn(TestVehicles.Wagon));
        sim.RunSeconds(3);
        bool moved = false;
        sim.InTick(world => moved = sim.Vehicles.MoveTo(world, v.Id, new Vector3(200, SimWorld.Ground, 100), 0));

        Assert.True(moved);
        Assert.Equal(Rise(6), Ahead(v).Y / Ahead(v).Z, 0.01f);
    }

    [Fact]
    public void OnGroundTooSteepToStandOnItIsPutLevel()
    {
        using var sim = Hill(35);
        var v = sim.Get(sim.Spawn(TestVehicles.Wagon));

        Assert.Equal(Vector3.UnitY, Up(v));
    }

    [Fact]
    public void ABalancedOneStaysUprightAcrossASlope()
    {
        using var sim = Hill(15);
        var v = sim.Get(sim.Spawn(TestVehicles.Bike, yaw: MathF.PI / 2));

        Assert.Equal(Vector3.UnitY.Y, Up(v).Y, 0.001f);
    }

    [Theory]
    [InlineData(TestVehicles.HandCart, 20)]
    [InlineData(TestVehicles.HandCart, 25)]
    [InlineData(TestVehicles.Wagon, 25)]
    public void LetGoWhileRollingDownAHillLadenItStops(string definition, float degrees)
    {
        // A puller's fast walk.
        const float Speed = 30;
        using var sim = Hill(degrees);
        var id = sim.Spawn(definition);
        var v = sim.Get(id);
        Assert.True(v.Inventories[0].Add(VehicleComponents.Item(sim.Vehicles.Factory, s_load)));
        var normal = Vector3.Normalize(new Vector3(0, 1, -Rise(degrees)));
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -degrees * MathF.PI / 180) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI);
        var start = new Vector3(0, SimWorld.Ground, 0);
        sim.Send(tick => new PlaceVehicle(id, start + normal * VehicleFitting.Stance(v.Definition), Quaternion.Normalize(turn))
        {
            Tick = tick, Velocity = Vector3.Normalize(new Vector3(0, -Rise(degrees), -1)) * Speed,
        });
        sim.RunSeconds(10);

        Assert.InRange(Moved(v, start), 0, 40);
        Assert.True(v.Held, $"not parked, going {v.Velocity.Length():0.0}");
    }
}
