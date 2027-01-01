using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// A seat for one who is down (<see cref="SeatDefinition.OnlyDown"/>): a hand cart's bed, which the injured are put on and nobody boards.
/// </summary>
public class OnlyDownTests
{
    const int Bed = 1;

    static readonly Dictionary<string, VehicleDefinition> Carts = new(TestVehicles.All)
    {
        [TestVehicles.Puller] = TestVehicles.PullerDefinition with
        {
            Seats = [TestVehicles.PullerDefinition.Seats[0], TestVehicles.PullerDefinition.Seats[Bed] with { OnlyDown = true }],
        },
    };

    [Fact]
    public void NobodyBoardsItOrHasItAsAJob()
    {
        using var clans = new Clans(definitions: Carts);
        var (cart, puller) = clans.Pulled();
        var second = clans.Add(clans.A, 20, 0);
        clans.Cold(second).IsPlayer = true;

        clans.Give(Clans.SeatA, tick => new BoardOrder([second], cart.Id) { Tick = tick });
        clans.Give(Clans.SeatA, tick => new BoardOrder([second], cart.Id) { SeatIndex = Bed, Tick = tick });
        clans.Give(Clans.SeatA, tick => new SeatJobOrder([second], cart.Id, Bed) { Tick = tick });
        clans.Sim.RunSeconds(5);

        Assert.Equal([puller, CharacterId.None], cart.Riders);
        Assert.Null(clans.Cold(second).Riding);
        Assert.Empty(clans.Cold(second).Jobs);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyOneWhoIsDownIsPutThere(bool down)
    {
        using var clans = new Clans(definitions: Carts);
        var (cart, puller) = clans.Pulled();
        var carrier = clans.Add(clans.A, 12, -3);
        var body = clans.Add(clans.A, 20, -3);
        if (down) KnockOut(clans, body);
        clans.Sim.InTick(_ => (clans.Cold(carrier).Carrying, clans.Cold(body).CarriedBy) = (body, carrier));

        clans.Give(Clans.SeatA, tick => new SeatBodyOrder([carrier], cart.Id, Bed) { Tick = tick });
        clans.Sim.RunSeconds(2);

        Assert.Equal([puller, down ? body : CharacterId.None], cart.Riders);
    }

    /// <summary>
    /// Right after the lift, and later, one who picked somebody up brings them to the cart from its far side.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(30)]
    [InlineData(90)]
    public void OneJustPickedUpIsPutThereToo(int after)
    {
        using var clans = new Clans(definitions: Carts);
        var (cart, puller) = clans.Pulled();
        var carrier = clans.Add(clans.A, 140, -3);
        var body = clans.Add(clans.A, 150, -3);
        // The engine lifts only those of a race, and only one it may.
        foreach (var id in (CharacterId[])[carrier, body]) clans.Cold(id).Race = new Meitou.Data.Gameplay.Bodies.RaceData { StringId = "test-race", Carriable = true };
        KnockOut(clans, body);
        clans.Give(Clans.SeatA, tick => new Meitou.Simulation.Carrying.PickUpOrder([carrier], body) { Tick = tick });
        for (int k = 0; k < 900 && clans.Cold(carrier).Carrying != body; k++) clans.Sim.Run(1);
        Assert.Equal(body, clans.Cold(carrier).Carrying);
        clans.Sim.Run(after);

        clans.Give(Clans.SeatA, tick => new SeatBodyOrder([carrier], cart.Id, Bed) { Tick = tick });
        clans.Sim.RunSeconds(15);

        Assert.Equal([puller, body], cart.Riders);
    }

    [Fact]
    public void APassengerWhoCameToKeepsItsPlaceOverALeaveAndASave()
    {
        using var clans = new Clans(definitions: Carts);
        var (cart, _) = clans.Pulled();
        var carrier = clans.Add(clans.A, 12, -3);
        var passenger = clans.Add(clans.A, 20, -3);
        clans.Named(passenger, 1);
        KnockOut(clans, passenger);
        clans.Sim.InTick(_ => (clans.Cold(carrier).Carrying, clans.Cold(passenger).CarriedBy) = (passenger, carrier));
        clans.Give(Clans.SeatA, tick => new SeatBodyOrder([carrier], cart.Id, Bed) { Tick = tick });
        clans.Sim.RunSeconds(2);
        Assert.Equal(passenger, cart.Riders[Bed]);
        clans.Cold(passenger).Medical = new MedicalState([]);
        clans.Sim.RunSeconds(1);
        Assert.Equal(passenger, cart.Riders[Bed]);

        clans.Depart(passenger);
        clans.Sim.Run(1);
        clans.LogOn(Clans.SeatA);
        clans.Sim.Run(3);

        Assert.Equal(passenger, cart.Riders[Bed]);
    }

    static void KnockOut(Clans clans, CharacterId id) => clans.Sim.InTick(_ => clans.Cold(id).Medical!.KnockOut(600));
}
