using System.Numerics;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// The bar of a hand cart lies ahead of its body, and the engine ends a walk up to its arrival distance short of the point: one who comes to it
/// from ahead takes it like one who comes from elsewhere.
/// </summary>
public class BoardFromAheadTests
{
    static readonly Dictionary<string, VehicleDefinition> Carts = new() { [TestVehicles.HandCart] = TestVehicles.HandCartDefinition };

    [Theory]
    [InlineData(0, 24)]
    [InlineData(0, 30)]
    [InlineData(0, 40)]
    [InlineData(0, 60)]
    [InlineData(0, 200)]
    [InlineData(15, 60)]
    [InlineData(60, 0)]
    [InlineData(0, -60)]
    public void AnOrderTakesTheBarFromAnySide(float x, float z)
    {
        using var sim = new SimWorld(definitions: Carts);
        var cart = sim.Spawn(TestVehicles.HandCart);
        var walker = sim.AddCharacter(x, z, player: true);
        sim.RunSeconds(1);

        sim.Send(tick => new BoardOrder([walker], cart) { Tick = tick });
        sim.RunSeconds(15);

        Assert.Equal(walker, sim.Get(cart).Riders[0]);
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(0, 60)]
    [InlineData(60, 0)]
    public void AJobTakesTheBarFromAnySide(float x, float z)
    {
        using var sim = new SimWorld(definitions: Carts);
        var cart = sim.Spawn(TestVehicles.HandCart);
        var walker = sim.AddCharacter(x, z, player: true);
        sim.RunSeconds(1);

        sim.Send(tick => new SeatJobOrder([walker], cart, 0) { Tick = tick });
        sim.Run(1);
        // What the game's AI does when it picks the job (this world has none).
        sim.InTick(world =>
        {
            Assert.True(world.Characters.TryResolveNext(walker, out int slot));
            sim.Vehicles.SeatJobs.Start(world, slot, 0);
        });
        sim.RunSeconds(15);

        Assert.Equal(walker, sim.Get(cart).Riders[0]);
    }

    /// <summary>
    /// The reach is the bar's own: nobody sits down from further ahead than a walk to it can end.
    /// </summary>
    [Fact]
    public void NobodyTakesItFromFurtherAheadThanAWalkEnds()
    {
        using var sim = new SimWorld(definitions: Carts);
        var cart = sim.Get(sim.Spawn(TestVehicles.HandCart));
        sim.RunSeconds(1);

        Assert.True(VehicleOrders.InReach(new Vector3(0, SimWorld.Ground, 26.4f), cart, 0));
        Assert.False(VehicleOrders.InReach(new Vector3(0, SimWorld.Ground, 30), cart, 0));
        Assert.False(VehicleOrders.InReach(new Vector3(0, SimWorld.Ground, 26.4f), cart, 1));
    }
}
