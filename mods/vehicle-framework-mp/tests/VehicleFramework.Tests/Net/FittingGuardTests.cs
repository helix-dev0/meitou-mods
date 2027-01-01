using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// Components that run a mod's own code while a definition is built or a part is judged: what that code throws stops nothing.
/// </summary>
public class FittingGuardTests
{
    /// <summary>
    /// A rack that throws as it is applied.
    /// </summary>
    static readonly ComponentDefinition Bad = new("test-bad-rack")
    {
        Name = "Bad rack", Kind = "rack", Width = 4, Height = 2, Apply = _ => throw new InvalidOperationException("no such wheel"),
    };

    /// <summary>
    /// The tuned engine with a rule for its upgrades that throws.
    /// </summary>
    static readonly ComponentDefinition BadRules = TestVehicles.TunedEngine with
    {
        Id = "test-engine-badrules", Refuses = (_, _) => throw new InvalidOperationException("no rule"),
    };

    static Meitou.Simulation.Items.ItemInstance? In(Vehicle v, string slot) => VehicleComponents.In(v.Components, slot);

    [Fact]
    public void AComponentThatThrowsIsPutOutAndTheSystemGoesOn()
    {
        using var sim = new SimWorld(components: [Bad]);
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        var before = car.Definition;

        sim.Fit(car.Id, TestVehicles.RackSlot, Bad);
        sim.Run(10);

        Assert.Same(before, car.Definition);
        Assert.Null(In(car, TestVehicles.RackSlot));
        Assert.Equal(1, sim.World.GroundItems.Count);
        // It still takes what does not throw.
        sim.Fit(car.Id, TestVehicles.RackSlot, TestVehicles.Rack);
        Assert.Equal(TestVehicles.Rack.Id, car.Definition.Installed[TestVehicles.RackSlot].Id);
    }

    [Fact]
    public void AVehicleAskedForWithAThrowingComponentIsStocked()
    {
        using var sim = new SimWorld(components: [Bad]);
        var id = VehicleId.None;

        sim.InTick(world => id = sim.Vehicles.Spawn(world, TestVehicles.Car, new Vector3(0, SimWorld.Ground, 0), 0,
            new Dictionary<string, string> { [TestVehicles.RackSlot] = Bad.Id, [TestVehicles.EngineSlot] = TestVehicles.StrongEngine.Id }));

        var car = sim.Get(id);
        Assert.Equal(TestVehicles.WeakEngine.Id, car.Definition.Installed[TestVehicles.EngineSlot].Id);
        Assert.False(car.Definition.Installed.ContainsKey(TestVehicles.RackSlot));
    }

    [Fact]
    public void AComponentWhoseOwnRuleThrowsRefusesThePartAndTheSystemGoesOn()
    {
        using var sim = new SimWorld(components: [BadRules]);
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        sim.Fit(car.Id, TestVehicles.EngineSlot, BadRules);
        var before = car.Definition;
        var upgrade = VehicleComponents.Item(sim.Vehicles.Factory, TestVehicles.Boost);

        Assert.Equal("That component doesn't fit this slot.", sim.Vehicles.Refusal(car.Id, TestVehicles.UpgradeSlot1, upgrade));

        // Put in some other way: what the slots keep can't be worked out, so the vehicle is left as it is.
        sim.Fit(car.Id, TestVehicles.UpgradeSlot1, TestVehicles.Boost);
        sim.Run(10);
        Assert.Same(before, car.Definition);
    }
}
