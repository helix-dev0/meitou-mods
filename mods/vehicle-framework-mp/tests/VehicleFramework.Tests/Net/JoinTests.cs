using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Display;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// The roster, the motions and the gauges joined into what the display reads (<see cref="VehicleSnapshots"/>).
/// </summary>
public class JoinTests
{
    /// <summary>
    /// A server's world with a cart under way with its driver and damage, and another parked beside it.
    /// </summary>
    static SimWorld Server()
    {
        var sim = new SimWorld(server: new ServerScaling());
        var car = sim.Spawn(TestVehicles.Runner);
        sim.Spawn(TestVehicles.Cart, x: 300);
        var driver = sim.AddCharacter(-30, 0, player: true);
        Assert.True(sim.Seat(car, driver));
        sim.RunSeconds(1);
        sim.Hit(car, 5);
        sim.Send(tick => new MoveOrder([driver], new Vector3(0, SimWorld.Ground, 600)) { Tick = tick });
        sim.RunClick();
        sim.RunSeconds(4);
        return sim;
    }

    [Fact]
    public void TheJoinedVehiclesAreTheServersInEveryFieldSent()
    {
        using var sim = Server();
        var here = Assert.IsType<VehicleViews>(sim.Vehicles.Publish(sim.World)).All;
        var there = Wires.Joined(sim).Vehicles;

        Assert.Equal(here.Count, there.Count);
        Assert.True(here[0].Speed > 20, $"the car is meant to be under way, at {here[0].Speed}");
        Assert.True(here[0].Health < 1);
        for (int i = 0; i < here.Count; i++)
        {
            var (a, b) = (here[i], there[i]);
            Assert.Equal((a.Id, a.Definition.Id, a.Owner, a.Items), (b.Id, b.Definition.Id, b.Owner, b.Items));
            Assert.Equal(a.Load, b.Load, 0.51f);
            Assert.Equal((a.Held, a.Broken, a.Destroyed, a.Burning, a.Down, a.Recoverable, a.Ordered, a.Steered),
                (b.Held, b.Broken, b.Destroyed, b.Burning, b.Down, b.Recoverable, b.Ordered, b.Steered));
            Assert.Equal(a.Health, b.Health, 4);
            Assert.Equal(a.Riders, b.Riders);
            Assert.Equal(a.Passive, b.Passive);
            Assert.Equal(a.Stores, b.Stores);
            Assert.Equal((a.BrokeTick, a.BlastTick, a.WreckedTick), (b.BrokeTick, b.BlastTick, b.WreckedTick));
            Assert.Equal(a.Position, b.Position);
            Assert.True(MathF.Abs(Quaternion.Dot(a.Rotation, b.Rotation)) > 0.99999f);
            Assert.Equal(a.Speed, b.Speed, 0.051f);
            Assert.Equal(a.Wheels.Length, b.Wheels.Length);
            for (int w = 0; w < a.Wheels.Length; w++)
            {
                Assert.Equal(a.Wheels[w].Steer, b.Wheels[w].Steer, 0.0001f);
                Assert.Equal(0, MathF.IEEERemainder(a.Wheels[w].Spin - b.Wheels[w].Spin, MathF.Tau), 0.0001f);
                Assert.Equal(a.Wheels[w].Drop, b.Wheels[w].Drop, 0.0051f);
                Assert.Equal((a.Wheels[w].Grounded, a.Wheels[w].Spinning, a.Wheels[w].Ground), (b.Wheels[w].Grounded, b.Wheels[w].Spinning, b.Wheels[w].Ground));
            }
        }
    }

    [Fact]
    public void AVehicleInOneHalfOnlyIsLeftOut()
    {
        var views = Wires.Across(new VehicleViews([Wires.Cart(1), Wires.Cart(2)]));
        var motions = new VehicleMotions([Motion(2), Motion(3)]);
        var snapshot = new WorldSnapshot(1, []) { Extras = [views, motions] };
        Assert.Equal(new VehicleId(2), Assert.Single(snapshot.Vehicles).Id);
        Assert.Empty(new WorldSnapshot(1, []) { Extras = [views] }.Vehicles);
    }

    [Fact]
    public void TwoReadsGiveTheSameListAndANewRosterIsJoinedAnew()
    {
        var views = Wires.Across(new VehicleViews([Wires.Cart(1)]));
        var motions = new VehicleMotions([Motion(1)]);
        var snapshot = new WorldSnapshot(1, []) { Extras = [views, motions] };
        Assert.Same(snapshot.Vehicles, snapshot.Vehicles);
        var changed = Wires.Across(new VehicleViews([Wires.Cart(1) with { Held = true }]));
        Assert.True(new WorldSnapshot(2, []) { Extras = [changed, motions] }.Vehicles[0].Held);
        var gauges = new VehicleGauges([new VehicleGauge(new VehicleId(1), 0.5f, 7)], false, 1);
        var with = new WorldSnapshot(3, []) { Extras = [views, motions, gauges] };
        Assert.Equal((0.5f, 7f), (with.Vehicles[0].Health, with.Vehicles[0].Load));
        Assert.Same(with.Vehicles, with.Vehicles);
    }

    [Fact]
    public void WithoutItsGaugesAVehicleIsWholeUnlessItIsDestroyed()
    {
        var views = Wires.Across(new VehicleViews([Wires.Cart(1), Wires.Cart(2) with { Destroyed = true }]));
        var vehicles = new WorldSnapshot(1, []) { Extras = [views, new VehicleMotions([Motion(1), Motion(2)])] }.Vehicles;
        Assert.Equal((1f, 0f), (vehicles[0].Health, vehicles[1].Health));
    }

    [Fact]
    public void WheelsAreAsManyAsTheDefinitionHas()
    {
        var views = Wires.Across(new VehicleViews([Wires.Cart(1)]));
        var snapshot = new WorldSnapshot(1, []) { Extras = [views, new VehicleMotions([Motion(1)])] };
        Assert.Equal(TestVehicles.CartDefinition.Wheels.Count, snapshot.Vehicles[0].Wheels.Length);
    }

    static VehicleMotion Motion(int id) => new(new VehicleId(id), new Vector3(id, 0, 0), Quaternion.Identity, 0, [new WheelView(0, 0, 0)]);

    [Fact]
    public void OnlyAServerPublishesMotions()
    {
        using var alone = new SimWorld();
        alone.Spawn(TestVehicles.Cart);
        alone.Run(1);
        Assert.Null(new VehicleMotionSource().Publish(alone.World));
    }

    [Fact]
    public void AParkedCartAddsNoBytes()
    {
        using var sim = new SimWorld(server: new ServerScaling());
        sim.Spawn(TestVehicles.Cart);
        sim.RunSeconds(10);
        var extras = Wires.Extras();
        var before = extras.Encode(Wires.Published(sim));
        Assert.Equal(3, before.Count);
        sim.RunSeconds(5);
        var after = extras.Encode(Wires.Published(sim));
        for (int i = 0; i < before.Count; i++) Assert.Equal(before[i].Payload, after[i].Payload);
    }
}
