using System.Numerics;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// What a mod can take on a server (<see cref="VehicleSystem.Claim"/>), and that an offline clan's parked cart gives no way to a crash.
/// </summary>
public class ClaimServerTests
{
    static VehicleClaim? Claim(SimWorld sim, Vehicle v, bool ordered = false)
    {
        VehicleClaim? claim = null;
        sim.InTick(world => claim = sim.Vehicles.Claim(world, v.Id, ordered));
        return claim;
    }

    [Fact]
    public void AModTakesNoClansCartByAPlayersOrder()
    {
        using var clans = new Clans();
        var (cart, _) = clans.Pulled();

        Assert.Null(Claim(clans.Sim, cart, ordered: true));

        clans.Sim.InTick(world => clans.Sim.Vehicles.SetOwner(world, cart.Id, -1));
        Assert.NotNull(Claim(clans.Sim, cart, ordered: true));
    }

    [Fact]
    public void AModActingByItselfTakesAClansCartOnlyWhileTheClanIsOnline()
    {
        using var clans = new Clans();
        var (cart, _) = clans.Pulled();

        var claim = Claim(clans.Sim, cart);
        Assert.NotNull(claim);
        Assert.Equal(ClaimEnd.None, claim.Ended);

        clans.Seat(Clans.SeatA).Away = true;
        clans.Sim.Run(1);
        Assert.Equal(ClaimEnd.Unable, claim.Ended);
        Assert.Null(Claim(clans.Sim, cart));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AParkedCartGivesWayToACrashUnlessItsClanIsOfflineAndItStandsInItsOutpost(bool away)
    {
        using var clans = new Clans();
        var sim = clans.Sim;
        var (thrown, cart) = (sim.Get(sim.Spawn(TestVehicles.Puller)), sim.Get(sim.Spawn(TestVehicles.Puller, 0, 90)));
        sim.InTick(world => sim.Vehicles.SetOwner(world, cart.Id, 0));
        sim.RunSeconds(4);
        Assert.True(cart.Held);
        var at = cart.Position;
        clans.Outpost(clans.A, at);
        clans.Seat(Clans.SeatA).Away = away;

        sim.Send(tick => new PlaceVehicle(thrown.Id, thrown.Position, thrown.Rotation) { Velocity = new Vector3(0, 0, 200), Tick = tick });
        sim.RunSeconds(1.5f);

        float moved = Vector3.Distance(at, cart.Position);
        Assert.True(away ? cart.Held && moved == 0 : moved > 1, $"held {cart.Held}, moved {moved}, the thrown one at {thrown.Position}");
    }
}
