using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Player;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// The orders of one of two players of a clan that left a held rider walking, stuck or ignored.
/// </summary>
public class HeldRiderOrderTests
{
    static readonly Vector3 Far = new(0, SimWorld.Ground, 3000);

    static readonly Dictionary<string, VehicleDefinition> Quick = new(TestVehicles.All)
    {
        [TestVehicles.Puller] = TestVehicles.PullerDefinition with
        {
            Power = VehiclePower.Manual() with { ManualWatts = new(TestVehicles.StrongWatts, TestVehicles.StrongWatts) },
        },
    };

    static (Clans Clans, Vehicle Cart, CharacterId Puller, int Mate) Set()
    {
        var clans = new Clans(definitions: Quick);
        int mate = clans.AddMate();
        var (cart, puller) = clans.Pulled();
        return (clans, cart, puller, mate);
    }

    [Fact]
    public void AnotherSeatsSelectionDoesNotMakeAMoveClickSkipTheCart()
    {
        var (clans, cart, puller, mate) = Set();
        using var _ = clans;
        clans.Seat(Clans.SeatA).Selection.Add(puller);

        clans.Sim.Send(tick => new SelectCommand([]) { Seat = mate, Tick = tick });
        clans.Sim.Send(tick => new MoveOrder([], Far) { Seat = Clans.SeatA, Tick = tick });
        clans.Sim.Run(1);
        clans.Sim.RunSeconds(1);

        Assert.Equal(Far, cart.Route.Goal);
        Assert.Empty(clans.Cold(puller).OrderQueue);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AWalkOrderTheHeldPullerHadIsGoneWhenItLetsGo(bool away)
    {
        var (clans, cart, puller, mate) = Set();
        using var _ = clans;
        clans.Sim.InTick(world => world.GiveOrder(puller, TaskType.MoveCusOrdered, point: new Vector3(2000, SimWorld.Ground, 30)));
        clans.Sim.RunSeconds(2);

        if (away) clans.Depart(puller);
        else clans.Give(Clans.SeatA, tick => new LeaveVehicleOrder([puller]) { Tick = tick });
        clans.Sim.Run(2);
        if (away) clans.LogOn(Clans.SeatA);
        clans.Sim.Run(2);
        var stood = clans.At(puller);
        clans.Sim.RunSeconds(5);

        Assert.True(cart.Riders[0].IsNone);
        Assert.InRange(Vector3.Distance(stood, clans.At(puller)), 0, 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void UnstuckLetsARiderOutOfItsSeat(int seat)
    {
        var (clans, cart, rider, mate) = Set();
        using var _ = clans;
        if (seat == 1)
        {
            rider = clans.Add(clans.A, 20, 0);
            Assert.True(clans.Sim.Seat(cart.Id, rider, seat));
        }

        clans.Give(mate, tick => new UnstuckCommand([rider]) { Tick = tick });
        clans.Sim.Run(2);

        Assert.True(cart.Riders[seat].IsNone);
        clans.AssertFree(rider);
    }
}
