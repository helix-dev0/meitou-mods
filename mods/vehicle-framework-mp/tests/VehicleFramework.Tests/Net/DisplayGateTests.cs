using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Display;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// What the display asks of the simulation: nothing on its own in a joined player's game, and from its buttons only what a server takes.
/// </summary>
public class DisplayGateTests
{
    static WorldSnapshot Shown(VehicleRole role)
    {
        var motion = new VehicleMotion(new VehicleId(1), Vector3.Zero, Quaternion.Identity, 0, []);
        return new WorldSnapshot(1, []) { Extras = [new VehicleViews([Wires.Cart(1)]) { Role = role }, new VehicleMotions([motion])] };
    }

    [Theory]
    [InlineData(VehicleRole.Local, true)]
    [InlineData(VehicleRole.Remote, false)]
    public void TheClockAndTheSpeedsAreAskedOnlyOfOnesOwnWorld(VehicleRole role, bool asks)
    {
        Assert.Single(Shown(role).Vehicles);
        Assert.Equal(asks, new GameClock().Ask(1, Shown(role), 3) is not null);
        Assert.Equal(asks, new SpeedControl().Ask(1, Shown(role), toolbar: false) is not null);
    }

    [Fact]
    public void EveryButtonOfTheToolbarAndTheDockSendsWhatCrosses()
    {
        var car = Wires.Cart(1) with
        {
            Definition = TestVehicles.CarDefinition.Stocked with { Lights = [new VehicleLight(Vector3.Zero, Vector3.UnitZ)] },
        };
        var buttons = ToolbarButtons.Of([car]);
        Assert.Equal(["speed", "combat", "lights"], buttons.Select(b => b.Id));
        var fleet = new SquadFleet([new SquadVehicle(car, new CharacterSnapshot(default, null, default, 0, []), DriverPlace.Aboard)]) { Crewed = true, Missing = true };
        var orders = buttons.Append(SquadButtons.Enter(fleet))
            .SelectMany(b => b.Click(false, 1)).ToList();
        Assert.Equal(4, orders.Count);
        Assert.All(orders, o => Assert.True(VehicleNet.Crosses(o.GetType()), o.GetType().Name));
    }

    [Theory]
    [InlineData(VehicleRole.Local, true)]
    [InlineData(VehicleRole.Server, false)]
    [InlineData(VehicleRole.Remote, false)]
    public void TheNoticeComesOnlyInASinglePlayersGame(VehicleRole role, bool asks) => Assert.Equal(asks, VehicleIntro.Asks(Shown(role)));
}
