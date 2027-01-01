using Meitou.Game.Ui;
using Meitou.Simulation;
using VehicleFramework.Display;
using VehicleFramework.Tests.Definitions;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Display;

/// <summary>
/// The rows of a vehicle's menu (<see cref="VehicleMenuRows"/>): which there are for whom is selected, in what order, and what each does.
/// </summary>
public class VehicleMenuRowsTests
{
    static readonly VehicleDefinition OneSeat = TestVehicles.Car() with { Seats = [TestVehicles.Driver()] };

    static StoreView Store(string key, bool ammo = false) => new(key, ammo, 10, 5, 12, 34.5f);

    [Fact]
    public void OneBesideTheVehicleBoardsThroughTheSeatPicker()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        scene.Selected = [scene.Add("Ruka")];

        Assert.Equal(["Board", "Vehicle info"], scene.Captions());
        var board = scene.Row("Board");
        Assert.False(board.Unavailable);
        board.Choose();
        Assert.IsType<SeatPicker>(Assert.Single(scene.Pickers));
        Assert.Empty(scene.Sent);
    }

    [Fact]
    public void OneInItMayChangeSeatOrExit()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        var ruka = scene.Add("Ruka", MenuScene.Bench);
        scene.Selected = [ruka];

        Assert.Equal(["Change seat", "Exit vehicle", "Vehicle info"], scene.Captions());
        scene.Row("Change seat").Choose();
        Assert.IsType<SeatPicker>(Assert.Single(scene.Pickers));
        scene.Row("Exit vehicle").Choose();
        Assert.Equal([ruka], Assert.IsType<LeaveVehicleOrder>(Assert.Single(scene.Sent)).Characters);
    }

    [Fact]
    public void SeveralOnlyBoardAndTakeTheSeatsInOrder()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        CharacterId ruka = scene.Add("Ruka"), beep = scene.Add("Beep");
        scene.Selected = [ruka, beep];

        Assert.Equal(["Board", "Vehicle info"], scene.Captions());
        scene.Row("Board").Choose();

        Assert.Empty(scene.Pickers);
        var order = Assert.IsType<BoardOrder>(Assert.Single(scene.Sent));
        Assert.Equal([ruka, beep], order.Characters);
        Assert.True(order.SeatIndex < 0, "it names no seat");
        Assert.Equal(MenuScene.Tick, order.Tick);
    }

    [Fact]
    public void WithShiftHeldEachOfSeveralGetsASeatAsAJobThoseInItToo()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        CharacterId ruka = scene.Add("Ruka", MenuScene.Turret), beep = scene.Add("Beep");
        scene.Selected = [ruka, beep];
        scene.Shift = true;
        scene.Row("Board").Choose();

        var order = Assert.IsType<SeatJobOrder>(Assert.Single(scene.Sent));
        Assert.Equal([ruka, beep], order.Characters);
        Assert.Equal((SeatJobOrder.Each, MenuScene.Tick), (order.SeatIndex, order.Tick));
    }

    [Fact]
    public void OfSeveralWithSomeInItTheOthersBoardAndThoseExit()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        CharacterId ruka = scene.Add("Ruka", MenuScene.DriverSeat), beep = scene.Add("Beep"), hep = scene.Add("Hep", MenuScene.Bench);
        scene.Selected = [ruka, beep, hep];

        Assert.Equal(["Board", "Exit vehicle", "Set combat AI: evade", "Vehicle info"], scene.Captions());
        scene.Row("Board").Choose();
        scene.Row("Exit vehicle").Choose();
        Assert.Equal([beep], Assert.IsType<BoardOrder>(scene.Sent[0]).Characters);
        Assert.Equal([ruka, hep], Assert.IsType<LeaveVehicleOrder>(scene.Sent[1]).Characters);

        scene.Selected = [ruka, hep];
        Assert.Equal(["Exit vehicle", "Set combat AI: evade", "Vehicle info"], scene.Captions());
    }

    [Fact]
    public void OneWhoCarriesSomebodyPutsThemIn()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        var hep = scene.Add("Hep");
        CharacterId ruka = scene.Add("Ruka", carrying: hep), beep = scene.Add("Beep");
        scene.Selected = [ruka];

        Assert.Equal(["Put in", "Vehicle info"], scene.Captions());
        scene.Row("Put in").Choose();
        Assert.IsType<SeatPicker>(Assert.Single(scene.Pickers));

        scene.Kill(hep);
        Assert.True(scene.Row("Put in").Unavailable, "a dead one is put in no seat");
        scene.Selected = [ruka, beep];
        Assert.Equal("Board", scene.Captions()[0]);
    }

    [Fact]
    public void AVehiclesOnlySeatIsTakenDirectlyWhileItIsFree()
    {
        var scene = new MenuScene(OneSeat);
        CharacterId hep = scene.Add("Hep"), ruka = scene.Add("Ruka"), beep = scene.Add("Beep", carrying: hep);
        scene.Selected = [ruka];
        scene.Row("Board").Choose();
        scene.Shift = true;
        scene.Row("Board").Choose();
        scene.Selected = [beep];
        scene.Row("Put in").Choose();

        Assert.Empty(scene.Pickers);
        Assert.Collection(scene.Sent,
            sent => Assert.Equal(0, Assert.IsType<BoardOrder>(sent).SeatIndex),
            sent => Assert.Equal((ruka, 0), (Assert.IsType<SeatJobOrder>(sent).Characters.Single(), ((SeatJobOrder)sent).SeatIndex)),
            sent => Assert.Equal((beep, 0), (Assert.IsType<SeatBodyOrder>(sent).Characters.Single(), ((SeatBodyOrder)sent).SeatIndex)));
    }

    [Fact]
    public void AVehiclesOnlySeatTakenIsLeftToThePicker()
    {
        var scene = new MenuScene(OneSeat);
        CharacterId hep = scene.Add("Hep", seat: 0), ruka = scene.Add("Ruka");
        scene.Selected = [ruka];

        var board = scene.Row("Board");
        Assert.False(board.Unavailable, "the picker shows by whom, and gives a job");
        board.Choose();
        Assert.Single(scene.Pickers);
        Assert.Empty(scene.Sent);

        scene.Selected = [hep];
        Assert.Equal(["Change seat", "Exit vehicle", "Set combat AI: evade", "Vehicle info"], scene.Captions());
        scene.Row("Change seat").Choose();
        Assert.Equal(2, scene.Pickers.Count);
    }

    [Fact]
    public void AVehiclesOnlySeatIsGivenAsAJobToTheFirstOfSeveral()
    {
        var scene = new MenuScene(OneSeat);
        CharacterId ruka = scene.Add("Ruka"), beep = scene.Add("Beep");
        scene.Selected = [ruka, beep];
        scene.Shift = true;
        scene.Row("Board").Choose();

        var order = Assert.IsType<SeatJobOrder>(Assert.Single(scene.Sent));
        Assert.Equal((ruka, 0), (order.Characters[0], order.SeatIndex));
    }

    [Fact]
    public void ACartsShaftsKeepTheirName()
    {
        var scene = new MenuScene(MenuScene.Cart);
        var ruka = scene.Add("Ruka");
        scene.Selected = [ruka];
        Assert.Equal(["Pull", "Vehicle info"], scene.Captions());

        scene = new MenuScene(MenuScene.Cart);
        scene.Selected = [scene.Add("Ruka", seat: 0)];
        Assert.Equal(["Change seat", "Let go", "Set combat AI: evade", "Vehicle info"], scene.Captions());
    }

    [Fact]
    public void WithoutASeatForThemTheRowIsUnavailable()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        CharacterId dog = scene.Add("Dog", animal: true), ruka = scene.Add("Ruka"), beep = scene.Add("Beep");
        scene.Selected = [dog];
        Assert.False(scene.Row("Board").Unavailable, "an animal has the bench");

        scene.Add("Hep", MenuScene.Bench);
        Assert.False(scene.Row("Board").Unavailable, "a taken seat is shown in the picker");
        scene.Selected = [ruka];
        Assert.False(scene.Row("Board").Unavailable, "a person has the other seats");
        scene.Selected = [scene.Add("Mai", carrying: dog)];
        Assert.True(scene.Row("Put in").Unavailable, "the only seat for an animal is taken");
        scene.Selected = [ruka];

        scene.Change(v => v with { Broken = true });
        Assert.True(scene.Row("Board").Unavailable, "a broken vehicle seats nobody");
        scene.Selected = [ruka, beep];
        Assert.True(scene.Row("Board").Unavailable, "nor several");
    }

    [Fact]
    public void AWreckOffersNoSeat()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        scene.Selected = [scene.Add("Ruka")];
        scene.Change(v => v with { Destroyed = true, Broken = true, Health = 0 });

        Assert.Equal(["Vehicle info"], scene.Captions());
    }

    [Fact]
    public void AWreckWithSomethingToSalvageOffersItsPickUpAndItsWindow()
    {
        var scene = new MenuScene(MenuScene.ArmedCar with { WreckItem = "test-frame" });
        scene.Selected = [scene.Add("Ruka")];
        scene.Change(v => v with { Destroyed = true, Broken = true, Health = 0, Items = 0 });

        Assert.Equal(["Pick up", "Vehicle info"], scene.Captions());
        Assert.False(scene.Row("Pick up").Unavailable);

        var wreck = (VehicleSnapshot)scene.Shown.Extra<VehicleViews>()!.All[0];
        Assert.Same(wreck, VehicleWindow.Find([wreck], wreck.Id));
        Assert.Equal([VehicleTabs.Of(wreck)[0]], VehicleTabs.Of(wreck));
        Assert.Contains(VehicleTabs.Of(wreck)[0], new[] { VehicleTab.Parts, VehicleTab.Overview });
    }

    [Fact]
    public void AWreckWithAPartLeftIsNotPickedUpYet()
    {
        var salvaged = Simulation.TestVehicles.Rack with { Id = "test-rack-salvage", DamagedItem = "test-rack-damaged" };
        var car = Simulation.TestVehicles.All[Simulation.TestVehicles.Car] with { WreckItem = "test-frame" };
        var scene = new MenuScene(car.With(Simulation.TestVehicles.RackSlot, salvaged));
        scene.Selected = [scene.Add("Ruka")];
        scene.Change(v => v with { Destroyed = true, Broken = true, Health = 0 });

        var row = Assert.Single(scene.Rows(), r => r.Caption.StartsWith("Pick up", StringComparison.Ordinal));
        Assert.True(row.Unavailable);
        Assert.StartsWith("Pick up (take parts out)", row.Caption);

        scene.Change(v => v with { Gone = [Simulation.TestVehicles.RackSlot] });
        Assert.False(scene.Row("Pick up").Unavailable);
    }

    [Fact]
    public void OneInventoryOpensDirectlyAndSeveralInThePicker()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        scene.Selected = [scene.Add("Ruka")];
        Assert.DoesNotContain("Inventory", scene.Captions());

        foreach (var only in new[] { Store("grid"), Store("shells", ammo: true) })
        {
            scene.Change(v => v with { Stores = [only] });
            scene.Row("Inventory").Choose();
            Assert.Equal(only.Key, scene.Opened[^1]);
        }

        Assert.Empty(scene.Pickers);
        scene.Change(v => v with { Stores = [Store("grid"), Store("shells", ammo: true)] });
        scene.Row("Inventory").Choose();
        Assert.IsType<StorePicker>(Assert.Single(scene.Pickers));
        Assert.Equal(2, scene.Opened.Count);
    }

    [Fact]
    public void TheRowsStandInTheirOrder()
    {
        var scene = new MenuScene(MenuScene.ArmedCar with { Lights = [new VehicleLight(default, default)], Ramps = [new RampDefinition(default, 1, 1)] });
        scene.Selected = [scene.Add("Ruka", MenuScene.DriverSeat)];
        scene.Change(v => v with
        {
            Health = 0.5f, Refuelable = true, Recoverable = true, Stores = [Store("grid")],
            Flight = new FlightView(FlightMode.Land, default, 0, 0, 0) { CruiseHeight = 300 },
        });

        Assert.Equal(["Change seat", "Exit vehicle", "Lower ramp", "Turn lights off", "Set mode: fly and hover", "Set flying height: 40 m",
            "Set combat AI: evade", "Repair", "Refuel", "Recover", "Inventory", "Vehicle info"], scene.Captions());
        // The game's sort knows its own captions to the letter: one of the same word would leave its place.
        Assert.All(scene.Rows(), row => Assert.NotEqual(row.Caption.Trim(), row.Caption));
        scene.Row("Vehicle info").Choose();
        Assert.Equal(1, scene.InfoShown);
    }
    [Theory]
    [InlineData("The ramp can only be lowered when the vehicle stands still.", "Lower ramp (moving)")]
    [InlineData("The sea is too rough to lower the ramp: find calmer water near the coast.", "Lower ramp (sea too rough)")]
    [InlineData("The ramp can only be lowered at anchor or aground.", "Lower ramp (not anchored)")]
    [InlineData("A reason of later days.", "Lower ramp (A reason of later days)")]
    public void ARampThatStaysUpSaysWhyInAFewWords(string refusal, string caption)
    {
        var scene = new MenuScene(MenuScene.ArmedCar with { Ramps = [new RampDefinition(default, 1, 1)] });
        scene.Selected = [scene.Add("Ruka", MenuScene.DriverSeat)];
        scene.Change(v => v with { RampRefusal = refusal });

        var row = scene.Rows().Single(r => r.Caption.StartsWith("Lower ramp", StringComparison.Ordinal));

        Assert.Equal(caption, row.Caption.Trim());
        Assert.True(row.Unavailable);
    }

    [Theory]
    [InlineData("The water is too deep to anchor here.", "Drop anchor (too deep)")]
    [InlineData("The anchor can't be weighed while the ramp is down.", "Drop anchor (ramp is down)")]
    public void AnAnchorThatStaysSaysWhyInAFewWords(string refusal, string caption)
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        scene.Selected = [scene.Add("Ruka", MenuScene.DriverSeat)];
        scene.Change(v => v with { Anchors = [new AnchorView(AnchorPhase.Stowed, default, default, default, 0, 0, 0)], AnchorRefusal = refusal });

        Assert.Equal(caption, scene.Rows().Single(r => r.Caption.Contains("anchor", StringComparison.Ordinal)).Caption.Trim());
    }

    [Fact]
    public void WhatTheToolbarSetsIsLeftOutOfTheMenu()
    {
        var ramp = new RampDefinition(default, 1, 1);
        var oneRamp = MenuScene.ArmedCar with { Lights = [new VehicleLight(default, default)], Ramps = [ramp] };
        foreach (var definition in new[] { oneRamp, oneRamp with { Ramps = [ramp with { Name = "Bow" }, ramp with { Name = "Stern" }] } })
        {
            var scene = new MenuScene(definition) { OnToolbar = true };
            scene.Selected = [scene.Add("Ruka", MenuScene.DriverSeat)];
            scene.Change(v => v with
            {
                Flight = new FlightView(FlightMode.Land, default, 0, 0, 0), Anchors = [new AnchorView(AnchorPhase.Stowed, default, default, default, 0, 0, 0)],
            });

            string[] ramps = definition.Ramps.Count == 1 ? [] : ["Lower: Bow", "Lower: Stern"];
            Assert.Equal(["Change seat", "Exit vehicle", .. ramps, "Vehicle info"], scene.Captions());
        }
    }

    [Fact]
    public void ADriverSetsHeightAndCombatAiInTheMenuAndAPassengerDoesNot()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        CharacterId ruka = scene.Add("Ruka", MenuScene.DriverSeat), beep = scene.Add("Beep", MenuScene.Bench);
        scene.Selected = [ruka];
        scene.Change(v => v with { CombatStance = CombatStance.Off, Flight = new FlightView(FlightMode.Land, default, 0, 0, 0) { CruiseHeight = 500 } });

        scene.Row("Set flying height: 10 m").Choose();
        scene.Row("Set combat AI: auto").Choose();
        Assert.Equal(
        [
            new SetFlightHeight(MenuScene.Vehicle, 10) { Tick = MenuScene.Tick },
            new SetCombatStance(MenuScene.Vehicle, CombatStance.Auto) { Tick = MenuScene.Tick },
        ], scene.Sent);

        scene.Selected = [beep];
        Assert.Equal(["Change seat", "Exit vehicle", "Set mode: fly and hover", "Vehicle info"], scene.Captions());
    }

    [Fact]
    public void AVehicleThatPacksIsPickedUpByTheNearestOneSelected()
    {
        var scene = new MenuScene(MenuScene.Cart with { PackedItem = "test-packed" });
        CharacterId far = scene.Add("Ruka"), near = scene.Add("Beep");
        scene.MoveTo(far, 500);
        scene.MoveTo(near, 20);
        scene.Selected = [far, near];

        var row = scene.Row("Pick up");
        Assert.False(row.Unavailable);
        row.Choose();
        var order = Assert.IsType<PickUpVehicleOrder>(Assert.Single(scene.Sent));
        Assert.Equal((near, MenuScene.Vehicle, MenuScene.Tick), (order.Character, order.Vehicle, order.Tick));

        scene.Remote = true;
        scene.Change(v => v with { Owner = scene.Faction });
        scene.Row("Pick up").Choose();
        Assert.Equal(2, scene.Sent.Count);
    }

    [Theory]
    [InlineData("damage", "Pick up (needs repair)")]
    [InlineData("rider", "Pick up (in use)")]
    [InlineData("cargo", "Pick up (not empty)")]
    public void APickUpThatWouldBeRefusedSaysWhy(string how, string caption)
    {
        var scene = new MenuScene(MenuScene.Cart with { PackedItem = "test-packed", Name = "Car" });
        scene.Selected = [scene.Add("Ruka")];
        if (how == "damage") scene.Change(v => v with { Health = 0.5f });
        if (how == "rider") scene.Add("Beep", seat: 0);
        if (how == "cargo") scene.Change(v => v with { Items = 1 });

        var row = scene.Rows().Single(r => r.Caption.StartsWith("Pick up"));
        Assert.Equal(caption, row.Caption.Trim());
        Assert.True(row.Unavailable);
    }

    [Fact]
    public void ThereIsNoPickUpForAVehicleThatPacksIntoNothing()
    {
        var scene = new MenuScene(MenuScene.Cart);
        scene.Selected = [scene.Add("Ruka")];

        Assert.DoesNotContain("Pick up", scene.Captions());
    }

    /// <summary>
    /// A mod's own rows are for the vehicle the menu names, and for no other object.
    /// </summary>
    [Fact]
    public void AModIsToldWhichVehicleAMenuIsFor()
    {
        var id = new VehicleId(12);
        var menu = new UiMenuTarget(UiMenuTargetKind.ModObject, "Car", default) { Id = VehicleMenus.ObjectId(id), Record = VehicleFrameworkMod.Id };
        Assert.Equal(id, VehicleFrameworkMod.MenuVehicle(menu));
        foreach (var other in new[] { menu with { Record = "another mod" }, menu with { Id = "12" }, menu with { Id = null }, menu with { Kind = UiMenuTargetKind.Building } })
            Assert.Null(VehicleFrameworkMod.MenuVehicle(other));
    }

    [Fact]
    public void OfAnAnimalDrawnOneAPersonIsShownNoPlaceInTheShaftsAndAnAnimalNothingElse()
    {
        var scene = new MenuScene(Simulation.TestVehicles.WagonDefinition);
        CharacterId garru = scene.Add("Garru", animal: true), ruka = scene.Add("Ruka");

        scene.Selected = [garru];
        scene.Row("Harness").Choose();
        var picker = Assert.Single(scene.Pickers).Content(scene.View)!;
        Assert.Equal("Harness", picker.Title);
        Assert.Equal(["Shafts"], picker.Groups.SelectMany(g => g.Items).Select(i => i.Text));

        scene.Selected = [ruka];
        Assert.Contains("Board", scene.Captions());
        Assert.DoesNotContain("Harness", scene.Captions());
        scene.Pickers.Clear();
        scene.Row("Board").Choose();
        var seats = Assert.Single(scene.Pickers).Content(scene.View)!;
        Assert.Equal("Board", seats.Title);
        Assert.DoesNotContain("Shafts", seats.Groups.SelectMany(g => g.Items).Select(i => i.Text));
    }

    [Fact]
    public void AHarnessedAnimalIsUnharnessed()
    {
        var scene = new MenuScene(Simulation.TestVehicles.WagonDefinition);
        var garru = scene.Add("Garru", seat: Simulation.TestVehicles.Shafts, animal: true);
        scene.Selected = [garru];

        Assert.Contains("Unharness", scene.Captions());
        Assert.DoesNotContain("Let go", scene.Captions());
        scene.Row("Unharness").Choose();
        Assert.Equal([garru], Assert.IsType<LeaveVehicleOrder>(Assert.Single(scene.Sent)).Characters);
    }

    /// <summary>
    /// The engine draws no mod's row on the menu of animals alone, so a person's has the rows: the animal by name, the nearest that is free.
    /// </summary>
    [Fact]
    public void APersonHarnessesTheClansAnimalThatStandsByIt()
    {
        var scene = new MenuScene(Simulation.TestVehicles.WagonDefinition);
        CharacterId ruka = scene.Add("Ruka"), far = scene.Add("Bruno", animal: true, player: true), near = scene.Add("Nola", animal: true);
        CharacterId wild = scene.Add("Wild bull", animal: true, player: false), down = scene.Add("Grub", animal: true);
        scene.MoveTo(far, 90);
        scene.MoveTo(near, 30);
        scene.KnockOut(down);
        scene.Selected = [ruka];

        Assert.DoesNotContain("Unharness", scene.Captions());
        scene.Row("Harness Nola").Choose();
        var order = Assert.IsType<BoardOrder>(Assert.Single(scene.Sent));
        Assert.Equal([near], order.Characters);
        Assert.Equal((MenuScene.Vehicle, Simulation.TestVehicles.Shafts), (order.Vehicle, order.SeatIndex));

        scene.MoveTo(near, 900);
        scene.MoveTo(far, 900);
        Assert.DoesNotContain(scene.Captions(), c => c.StartsWith("Harness"));
    }

    [Fact]
    public void APersonUnharnessesTheAnimalInTheShafts()
    {
        var scene = new MenuScene(Simulation.TestVehicles.WagonDefinition);
        CharacterId ruka = scene.Add("Ruka"), garru = scene.Add("Garru", seat: Simulation.TestVehicles.Shafts, animal: true);
        scene.Add("Nola", animal: true);
        scene.Selected = [ruka];

        Assert.DoesNotContain(scene.Captions(), c => c.StartsWith("Harness"));
        scene.Row("Unharness").Choose();
        Assert.Equal([garru], Assert.IsType<LeaveVehicleOrder>(Assert.Single(scene.Sent)).Characters);

        // With the animal selected too it is the one row it always was.
        scene.Selected = [ruka, garru];
        Assert.Single(scene.Captions(), "Unharness");
    }

    [Fact]
    public void AVehicleWithoutShaftsHasNoRowForAnAnimal()
    {
        var scene = new MenuScene(MenuScene.ArmedCar);
        CharacterId ruka = scene.Add("Ruka");
        scene.Add("Nola", animal: true);
        scene.Selected = [ruka];

        Assert.DoesNotContain(scene.Captions(), c => c.StartsWith("Harness"));
    }
}
