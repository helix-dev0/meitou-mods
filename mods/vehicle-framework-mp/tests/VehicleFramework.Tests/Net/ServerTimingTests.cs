using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// How a server times a player's button: a longer wait for a click's end, and seconds by the server's own speed.
/// </summary>
public class ServerTimingTests
{
    static readonly Vector3 Far = new(0, SimWorld.Ground, 3000);

    [Fact]
    public void AServerWaitsLongerForAClicksEnd()
    {
        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        clans.Give(Clans.SeatA, tick => new MoveOrder([puller], Far) { Tick = tick });
        clans.Sim.RunSeconds(PlayerMoves.ClickSeconds + 0.05f);
        Assert.Null(cart.Route.Goal);
        clans.Sim.RunSeconds(PlayerMoves.ServerClickSeconds - PlayerMoves.ClickSeconds);
        Assert.Equal(Far, cart.Route.Goal);
    }

    [Fact]
    public void ASinglePlayersClickEndsAsItDid()
    {
        using var sim = new SimWorld();
        var cart = sim.Get(sim.Spawn(TestVehicles.Puller));
        var puller = sim.AddCharacter(0, 30, player: true);
        Assert.True(sim.Seat(cart.Id, puller, 0));
        sim.RunSeconds(1);
        sim.Send(tick => new MoveOrder([puller], Far) { Tick = tick });
        sim.RunSeconds(PlayerMoves.ClickSeconds + 0.05f);
        Assert.Equal(Far, cart.Route.Goal);
    }

    /// <summary>
    /// No more than half a click's wait either way: in deep slow motion a held button's orders are a tick apart.
    /// </summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    [InlineData(0, 0.01f)]
    public void AServersSecondsGoByItsSpeed(float speed, float by)
    {
        using var clans = new Clans();
        using var sim = new SimWorld();
        clans.Sim.World.PhysicsSpeed = sim.World.PhysicsSpeed = speed;
        Assert.Equal(MathF.Min(clans.Sim.World.TickSeconds / by, PlayerMoves.ClickSeconds / 2), clans.Sim.Vehicles.PlayerSeconds(clans.Sim.World), 6);
        Assert.Equal(sim.World.TickSeconds, sim.Vehicles.PlayerSeconds(sim.World), 6);
    }
}
