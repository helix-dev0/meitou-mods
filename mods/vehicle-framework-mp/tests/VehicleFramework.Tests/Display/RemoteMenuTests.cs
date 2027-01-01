using VehicleFramework.Display;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Display;

/// <summary>
/// A vehicle's menu in a joined player's game: the rows of a single player's, sending only what a server takes, and nothing for another clan's.
/// </summary>
public class RemoteMenuTests
{
    /// <summary>
    /// A damaged, tilted hand cart with a storage, and a selected character of the player's.
    /// </summary>
    static (MenuScene Scene, Meitou.Simulation.CharacterId Who) Cart(bool remote = true)
    {
        var scene = new MenuScene(TestVehicles.PullerDefinition) { Remote = remote };
        var who = scene.Add("Ruka");
        scene.Selected = [who];
        scene.Change(v => v with { Health = 0.5f, Recoverable = true, Refuelable = true, Stores = [new StoreView("s", false, 4, 4, 0, 0)] });
        return (scene, who);
    }

    static readonly string[] CartRows = ["Board", "Repair", "Refuel", "Recover", "Inventory", "Vehicle info"];

    [Fact]
    public void AJoinedPlayersCartOffersWhatASinglePlayersDoes()
    {
        Assert.Equal(CartRows, Cart().Scene.Captions());
        Assert.Equal(CartRows, Cart(remote: false).Scene.Captions());
    }

    [Fact]
    public void AJoinedPlayersCrewHasTheSwitches()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        scene.Selected = [scene.Add("Ruka", MenuScene.DriverSeat)];
        var alone = scene.Captions();
        Assert.Contains("Set combat AI: evade", alone);
        scene.Remote = true;
        Assert.Equal(alone, scene.Captions());
    }

    [Fact]
    public void ShiftGivesTheJobAndEveryRowsCommandCrosses()
    {
        var (scene, who) = Cart();
        scene.Shift = true;
        scene.Row("Repair").Choose();
        scene.Row("Refuel").Choose();
        scene.Row("Recover").Choose();
        Assert.Collection(scene.Sent, c => Assert.IsType<EngineerJobOrder>(c), c => Assert.IsType<RefuelJobOrder>(c), c => Assert.IsType<RecoverVehicle>(c));

        var one = new MenuScene(MenuScene.Cart) { Remote = true };
        one.Selected = [one.Add("Beep")];
        one.Shift = true;
        one.Rows()[0].Choose();
        Assert.IsType<SeatJobOrder>(Assert.Single(one.Sent));

        var crew = new MenuScene(MenuScene.ArmedCar) { Remote = true };
        crew.Selected = [crew.Add("Ruka", MenuScene.DriverSeat)];
        foreach (var row in crew.Rows()) row.Choose();
        Assert.Contains(crew.Sent, c => c is SetCombatStance);
        Assert.All(scene.Sent.Concat(one.Sent).Concat(crew.Sent), c => Assert.True(VehicleNet.Crosses(c.GetType()), c.GetType().Name));
    }

    [Theory]
    [InlineData(VehicleTheft.Unguarded, 1, "Take")]
    [InlineData(VehicleTheft.Guarded, 1, "Board (guarded)")]
    [InlineData(VehicleTheft.Safe, 1, "Board (in their outpost)")]
    [InlineData(VehicleTheft.Unguarded | VehicleTheft.Locked, 1, "Break in")]
    [InlineData(VehicleTheft.Unguarded | VehicleTheft.TheftOff, 1, "Board (another clan's)")]
    // With theft off the owner still takes a stolen one back.
    [InlineData(VehicleTheft.Unguarded | VehicleTheft.TheftOff | VehicleTheft.Stolen, 2, "Take")]
    public void AnotherClansCartSaysWhetherItCanBeTaken(VehicleTheft theft, int titleOwner, string caption)
    {
        var (scene, _) = Cart();
        scene.Faction = 2;
        scene.Change(v => v with { Owner = 1, TitleOwner = titleOwner, Theft = theft });

        var row = Assert.Single(scene.Rows());

        Assert.Equal(caption, row.Caption);
        Assert.Equal(caption.StartsWith("Board"), row.Unavailable);
        row.Choose();
        if (caption == "Take") Assert.Equal(-1, Assert.IsType<BoardOrder>(Assert.Single(scene.Sent)).SeatIndex);
        else if (caption == "Break in") Assert.IsType<BreakInOrder>(Assert.Single(scene.Sent));
        else Assert.Empty(scene.Sent);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(2, true)]
    [InlineData(1, false)]
    public void AnotherClansCartSaysOnlyThat(int owner, bool usable)
    {
        var (scene, _) = Cart();
        scene.Faction = 2;
        scene.Change(v => v with { Owner = owner });

        if (usable) Assert.Equal(CartRows.Length, scene.Rows().Count);
        else
        {
            var row = Assert.Single(scene.Rows());
            Assert.True(row.Unavailable);
            Assert.Equal("Board (another clan's)", row.Caption);
            row.Choose();
            Assert.Empty(scene.Sent);
        }
    }

    [Fact]
    public void TheSeatPickerOfAJoinedPlayerSpeaksOfTheJobAndShiftGivesIt()
    {
        var (scene, who) = Cart();
        var picker = new SeatPicker(MenuScene.Vehicle, who, Meitou.Simulation.CharacterId.None);
        Assert.NotEqual("", picker.Content(scene.View)!.Note);
        scene.Shift = true;
        Assert.All(picker.Content(scene.View)!.Items, item => Assert.IsType<SeatJobOrder>(item.Order));
    }
}
