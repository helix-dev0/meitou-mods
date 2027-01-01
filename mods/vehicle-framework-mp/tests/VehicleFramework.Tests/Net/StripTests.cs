using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// What comes out of a wreck and out of a stolen vehicle, and what a mod does with a whole one.
/// </summary>
public class StripTests
{
    const string NoGarage = "Only at a garage.", Wrecked = "A wreck's components can't be changed.", Parts = "Take its parts out first.";

    const string Plate = "test-wreck-frame";

    static readonly ComponentDefinition Engine = TestVehicles.StrongEngine with { Id = "test-engine-salvage", DamagedItem = "test-engine-damaged" };
    static readonly ComponentDefinition Rack = TestVehicles.Rack with { Id = "test-rack-salvage", DamagedItem = "test-rack-damaged" };
    static readonly ComponentDefinition[] Damaged =
    [
        Engine with { Id = "test-engine-damaged", DamagedItem = null },
        Rack with { Id = "test-rack-damaged", DamagedItem = null },
        new(Plate) { Name = "Wreck frame", Kind = "scrap" },
    ];

    /// <summary>
    /// The car, whose wreck is picked up as two frames.
    /// </summary>
    static Dictionary<string, VehicleDefinition> Definitions => new(TestVehicles.All)
    {
        [TestVehicles.Car] = TestVehicles.All[TestVehicles.Car] with { WreckItem = Plate, WreckCount = 2 },
    };

    static SimWorld World(byte[]? save = null, Func<WorkshopAsk, string?>? workshop = null) =>
        new(definitions: Definitions, components: [Engine, Rack], records: Damaged, save: save, workshop: workshop);

    static VehicleId Fitted(SimWorld sim)
    {
        var id = sim.Spawn(TestVehicles.Car);
        sim.Fit(id, TestVehicles.EngineSlot, Engine);
        sim.Fit(id, TestVehicles.RackSlot, Rack);
        return id;
    }

    /// <summary>
    /// <see cref="Fitted"/> destroyed, and come to rest.
    /// </summary>
    static VehicleId Wreck(SimWorld sim)
    {
        var id = Fitted(sim);
        sim.Hit(id, 100000);
        sim.RunSeconds(12);
        Assert.True(sim.Get(id).Destroyed);
        return id;
    }

    static Vector3 Beside(SimWorld sim, VehicleId id) => sim.Get(id).Position;

    static CharacterId By(SimWorld sim, VehicleId id) => sim.AddCharacter(Beside(sim, id).X - 20, Beside(sim, id).Z, player: true);

    static string? In(SimWorld sim, VehicleId id, string slot) => VehicleComponents.In(sim.Get(id).Components, slot)?.Record;

    static Inventory Own(SimWorld sim, CharacterId who) =>
        sim.World.Characters.TryResolveNext(who, out int slot) ? sim.World.Characters.Cold(slot)!.Inventory! : throw new InvalidOperationException();

    static InventoryItemToken Token(Inventory grid, ItemInstance item) =>
        new(grid.All().ToList().IndexOf(item), item.Record, item.Section, item.X, item.Y, item.Quantity, item.Quality);

    static LiftItem Lift(CharacterId who, Vehicle car, string slot, long tick) =>
        new(who, ItemOwner.AtSite(VehicleComponents.Key(car.Id)), Token(car.Components, VehicleComponents.In(car.Components, slot)!), 1) { Tick = tick };

    static IReadOnlyList<string> Do(SimWorld sim, Func<long, SimCommand> command)
    {
        sim.World.TakeMessages();
        sim.Send(command);
        sim.Run(1);
        return sim.World.TakeMessages();
    }

    [Fact]
    public void AnEmptySpawnHasNoStockParts()
    {
        using var sim = World();
        sim.Send(tick => new SpawnVehicle(TestVehicles.Car, new Vector3(0, SimWorld.Ground, 0), 0) { Components = new Dictionary<string, string>(), Tick = tick });
        sim.Run(1);

        Assert.Empty(Assert.Single(sim.Vehicles.All).Components.Items);
    }

    [Fact]
    public void AWrecksPartsAreTheirDamagedItemsAndItStaysFittedAsItWas()
    {
        using var sim = World();
        var car = sim.Get(Wreck(sim));

        Assert.Equal("test-engine-damaged", In(sim, car.Id, TestVehicles.EngineSlot));
        Assert.Equal("test-rack-damaged", In(sim, car.Id, TestVehicles.RackSlot));
        Assert.Equal(TestVehicles.SmallWheels.Id, In(sim, car.Id, TestVehicles.WheelSlot));
        Assert.Equal(Engine.Id, car.Definition.Installed[TestVehicles.EngineSlot].Id);
    }

    [Fact]
    public void ADamagedPartComesOutAnywhereNothingElseDoesAndNothingGoesIn()
    {
        var asked = new List<WorkshopAsk>();
        using var sim = World(workshop: ask =>
        {
            asked.Add(ask);
            return NoGarage;
        });
        var car = sim.Get(Wreck(sim));
        var who = By(sim, car.Id);
        asked.Clear();

        Assert.Equal([Wrecked], Do(sim, tick => Lift(who, car, TestVehicles.WheelSlot, tick)));
        Assert.Empty(Do(sim, tick => Lift(who, car, TestVehicles.EngineSlot, tick)));
        Assert.Null(In(sim, car.Id, TestVehicles.EngineSlot));
        Assert.Empty(asked);
        Assert.Empty(Do(sim, tick => new DropHeld { Tick = tick }));
        // A wreck takes none, by a command or by hand.
        var strong = sim.Give(who, TestVehicles.StrongEngine);
        Assert.Equal([Wrecked], Do(sim, tick => new InstallComponent(car.Id, TestVehicles.EngineSlot) { Character = who, Item = strong.Record, Tick = tick }));
        Assert.Empty(Do(sim, tick => new LiftItem(who, ItemOwner.Of(who), Token(Own(sim, who), strong), 1) { Tick = tick }));
        Assert.Equal([Wrecked], Do(sim, tick => new PlaceHeld(ItemOwner.AtSite(VehicleComponents.Key(car.Id)), TestVehicles.EngineSlot, 0, 0) { Tick = tick }));
        Assert.Null(In(sim, car.Id, TestVehicles.EngineSlot));
        Assert.Empty(Do(sim, tick => new RemoveComponent(car.Id, TestVehicles.RackSlot) { Character = who, Tick = tick }));
        Assert.Contains(Own(sim, who).Items, i => i.Record == "test-rack-damaged");
        Assert.Equal([Wrecked], Do(sim, tick => new RemoveComponent(car.Id, TestVehicles.WheelSlot) { Character = who, Tick = tick }));
    }

    [Fact]
    public void AWreckSavesWithItsDamagedPartsAndItsEmptiedSlots()
    {
        byte[] save, emptied;
        VehicleId id;
        ulong fresh;
        using (var sim = World())
        {
            id = Wreck(sim);
            fresh = sim.Hash();
            sim.Swap(id, TestVehicles.RackSlot, null);
            Assert.NotEqual(fresh, sim.Hash());
            save = sim.Save();
            sim.Swap(id, TestVehicles.EngineSlot, null);
            sim.Swap(id, TestVehicles.WheelSlot, null);
            emptied = sim.Save();
        }

        using (var loaded = World(save))
        {
            Assert.Equal("test-engine-damaged", In(loaded, id, TestVehicles.EngineSlot));
            Assert.Null(In(loaded, id, TestVehicles.RackSlot));
            Assert.Equal(TestVehicles.SmallWheels.Id, In(loaded, id, TestVehicles.WheelSlot));
            Assert.Equal(Rack.Id, loaded.Get(id).Definition.Installed[TestVehicles.RackSlot].Id);
        }

        using var bare = World(emptied);
        Assert.Empty(bare.Get(id).Components.Items);
    }

    [Fact]
    public void AWreckSavedBeforeItsPartsHadDamagedItemsGetsThem()
    {
        byte[] save;
        VehicleId id;
        using (var sim = new SimWorld(definitions: Definitions, components: [Engine with { DamagedItem = null }, Rack], records: Damaged))
        {
            id = sim.Spawn(TestVehicles.Car);
            sim.Fit(id, TestVehicles.EngineSlot, Engine with { DamagedItem = null });
            sim.Hit(id, 100000);
            save = sim.Save();
        }

        using var loaded = World(save);
        Assert.Equal("test-engine-damaged", In(loaded, id, TestVehicles.EngineSlot));
    }

    [Fact]
    public void TheEmptiedWreckIsPickedUpAsItsWreckItems()
    {
        using var sim = World();
        var id = Wreck(sim);
        var who = By(sim, id);

        Assert.Equal([Parts], Do(sim, tick => new PickUpVehicleOrder(who, id) { Tick = tick }));
        Assert.NotNull(sim.Vehicles.Find(id));

        sim.Swap(id, TestVehicles.EngineSlot, null);
        sim.Swap(id, TestVehicles.RackSlot, null);
        Assert.Empty(Do(sim, tick => new PickUpVehicleOrder(who, id) { Tick = tick }));
        sim.RunSeconds(5);

        Assert.Null(sim.Vehicles.Find(id));
        Assert.Equal(2, Own(sim, who).Items.Where(i => i.Record == Plate).Sum(i => i.Quantity));
    }

    [Fact]
    public void AWreckIsNotPickedUpWhileItsLastPartIsOnTheMouse()
    {
        using var sim = World();
        var car = sim.Get(Wreck(sim));
        var who = By(sim, car.Id);
        sim.Swap(car.Id, TestVehicles.RackSlot, null);
        Assert.Empty(Do(sim, tick => Lift(who, car, TestVehicles.EngineSlot, tick)));

        Assert.Equal(["Car can't be picked up until it is empty."], Do(sim, tick => new PickUpVehicleOrder(who, car.Id) { Tick = tick }));
        sim.RunSeconds(5);
        Assert.NotNull(sim.Vehicles.Find(car.Id));

        // Put back, it is where it was; taken out for good, the wreck is picked up.
        Assert.Empty(Do(sim, tick => new ReturnHeld { Tick = tick }));
        Assert.Equal("test-engine-damaged", In(sim, car.Id, TestVehicles.EngineSlot));
        Assert.Empty(Do(sim, tick => Lift(who, car, TestVehicles.EngineSlot, tick)));
        Assert.Empty(Do(sim, tick => new DropHeld { Tick = tick }));
        Assert.Empty(Do(sim, tick => new PickUpVehicleOrder(who, car.Id) { Tick = tick }));
        sim.RunSeconds(5);
        Assert.Null(sim.Vehicles.Find(car.Id));
    }

    /// <summary>
    /// A wreck's part whose mod's code throws as the save loads: left in the slot it is no part of the wreck's, it could not be taken out and
    /// the next save forgot it.
    /// </summary>
    [Fact]
    public void AWrecksPartWhoseCodeThrowsAsASaveLoadsGoesOutAndIsNotLost()
    {
        bool broken = false;
        var touchy = Rack with { Id = "test-rack-touchy-salvage", Apply = d => broken ? throw new InvalidOperationException("a mod's fault") : d };
        SimWorld With(byte[]? save = null) => new(definitions: Definitions, components: [Engine, touchy], records: Damaged, save: save);
        byte[] save;
        VehicleId id;
        using (var sim = With())
        {
            id = sim.Spawn(TestVehicles.Car);
            sim.Fit(id, TestVehicles.EngineSlot, Engine);
            sim.Fit(id, TestVehicles.RackSlot, touchy);
            sim.Hit(id, 100000);
            sim.RunSeconds(12);
            Assert.Equal("test-rack-damaged", In(sim, id, TestVehicles.RackSlot));
            save = sim.Save();
        }

        broken = true;
        byte[] again;
        using (var loaded = With(save))
        {
            loaded.Run(2);
            Assert.Null(In(loaded, id, TestVehicles.RackSlot));
            Assert.Equal("test-rack-damaged", Assert.Single(loaded.World.GroundItems.All).Item.Record);
            Assert.Equal("test-engine-damaged", In(loaded, id, TestVehicles.EngineSlot));
            again = loaded.Save();
        }

        using var second = With(again);
        second.Run(2);
        Assert.Equal("test-engine-damaged", In(second, id, TestVehicles.EngineSlot));
        Assert.Null(In(second, id, TestVehicles.RackSlot));
    }

    [Fact]
    public void OnAServerOnlyItsOwnersClanPicksUpAWreckAndNotAStolenOne()
    {
        using var clans = new Clans(definitions: Definitions, components: [Engine, Rack], records: Damaged);
        var sim = clans.Sim;
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        car.Owner = "clan-0";
        sim.Hit(car.Id, 100000);
        sim.RunSeconds(12);
        var own = clans.Add(clans.A, car.Position.X - 20, car.Position.Z);
        var other = clans.Add(clans.B, car.Position.X - 20, car.Position.Z + 5);
        clans.Heard(clans.A);
        clans.Heard(clans.B);

        clans.Give(Clans.SeatB, tick => new PickUpVehicleOrder(other, car.Id) { Tick = tick });
        Assert.Equal(["Car belongs to another clan."], clans.Heard(clans.B));

        Assert.True(sim.Vehicles.Take(sim.World, car.Id, clans.B.Index, other));
        clans.Heard(clans.A);
        clans.Heard(clans.B);
        clans.Give(Clans.SeatB, tick => new PickUpVehicleOrder(other, car.Id) { Tick = tick });
        Assert.Equal([VehiclePacking.StolenText()], clans.Heard(clans.B));
        Assert.NotNull(sim.Vehicles.Find(car.Id));

        VehicleOwners.ClearTheft(car);
        clans.Give(Clans.SeatA, tick => new PickUpVehicleOrder(own, car.Id) { Tick = tick });
        sim.RunSeconds(5);
        Assert.Null(sim.Vehicles.Find(car.Id));
    }

    /// <summary>
    /// Clan A's car with an engine and a rack, stolen by clan B, and a character of each beside it.
    /// </summary>
    sealed class Stolen : IDisposable
    {
        public Clans Clans { get; }
        public Vehicle Car { get; }
        public CharacterId Own { get; }
        public CharacterId Thief { get; }
        public SimWorld Sim => Clans.Sim;

        public Stolen(float partHours = 24, Func<WorkshopAsk, string?>? workshop = null, bool rareEngine = false)
        {
            Clans = new(definitions: Definitions, components: [Engine with { StrippedLast = rareEngine }, Rack], records: Damaged, workshop: workshop);
            Sim.Vehicles.TheftSettings = () => new TheftRules(true, 500, 240, partHours);
            Car = Sim.Get(Fitted(Sim));
            Car.Owner = "clan-0";
            Own = Clans.Add(Clans.A, -20, 30);
            Thief = Clans.Add(Clans.B, -20, 0);
            Sim.Run(1);
            Assert.True(Sim.Vehicles.Take(Sim.World, Car.Id, Clans.B.Index, Thief));
            Heard();
        }

        public string Heard()
        {
            Clans.Heard(Clans.A);
            return string.Join('|', Clans.Heard(Clans.B));
        }

        public string? At(string slot) => VehicleComponents.In(Car.Components, slot)?.Record;

        /// <summary>
        /// The thief lifts the part of <paramref name="slot"/> and puts it down beside itself; what it was told.
        /// </summary>
        public string Take(string slot)
        {
            Clans.Give(Clans.SeatB, tick => Lift(Thief, Car, slot, tick));
            string told = Heard();
            Clans.Give(Clans.SeatB, tick => new DropHeld { Tick = tick });
            return told;
        }

        public void Dispose() => Clans.Dispose();
    }

    static string Next(int hours) => $"You can take the next part in {hours} {(hours == 1 ? "hour" : "hours")}.";

    [Fact]
    public void TheHolderTakesOnePartForEveryDayItHasHeldIt()
    {
        using var stolen = new Stolen();

        stolen.Car.HeldHours = 23.9;
        Assert.Equal(Next(1), stolen.Take(TestVehicles.RackSlot));
        Assert.Equal(Rack.Id, stolen.At(TestVehicles.RackSlot));

        stolen.Car.HeldHours = 24;
        Assert.Equal("", stolen.Take(TestVehicles.RackSlot));
        Assert.Null(stolen.At(TestVehicles.RackSlot));
        Assert.Equal(1, stolen.Car.Stripped);
        Assert.Equal(Next(24), stolen.Take(TestVehicles.EngineSlot));

        stolen.Car.HeldHours = 48;
        Assert.Equal("", stolen.Take(TestVehicles.EngineSlot));
        Assert.Equal(2, stolen.Car.Stripped);
    }

    [Fact]
    public void TwoTakesInOneTickSpendOneAllowance()
    {
        using var stolen = new Stolen();
        stolen.Car.HeldHours = 24;

        stolen.Sim.Send(tick => new RemoveComponent(stolen.Car.Id, TestVehicles.RackSlot) { Character = stolen.Thief, Seat = Clans.SeatB, Tick = tick });
        stolen.Sim.Send(tick => new RemoveComponent(stolen.Car.Id, TestVehicles.EngineSlot) { Character = stolen.Thief, Seat = Clans.SeatB, Tick = tick });
        stolen.Sim.Run(1);

        Assert.Null(stolen.At(TestVehicles.RackSlot));
        Assert.Equal(Engine.Id, stolen.At(TestVehicles.EngineSlot));
        Assert.Equal(Next(24), stolen.Heard());
    }

    [Fact]
    public void ASwapTakesAPartOutAndAnInstallIntoAnEmptySlotDoesNot()
    {
        using var stolen = new Stolen();
        var weak = stolen.Sim.Give(stolen.Thief, TestVehicles.WeakEngine);
        stolen.Clans.Give(Clans.SeatB, tick => new InstallComponent(stolen.Car.Id, TestVehicles.EngineSlot)
            { Character = stolen.Thief, Item = weak.Record, Tick = tick });
        Assert.Equal(Next(24), stolen.Heard());
        Assert.Equal(Engine.Id, stolen.At(TestVehicles.EngineSlot));

        stolen.Sim.Swap(stolen.Car.Id, TestVehicles.RackSlot, null);
        stolen.Car.Stripped = 0;
        var rack = stolen.Sim.Give(stolen.Thief, TestVehicles.Rack);
        stolen.Clans.Give(Clans.SeatB, tick => new InstallComponent(stolen.Car.Id, TestVehicles.RackSlot)
            { Character = stolen.Thief, Item = rack.Record, Tick = tick });
        Assert.Equal("", stolen.Heard());
        Assert.Equal(TestVehicles.Rack.Id, stolen.At(TestVehicles.RackSlot));
    }

    [Fact]
    public void ACommandIsAskedWhatADragIs()
    {
        string? answer = null;
        using var stolen = new Stolen(partHours: 0, workshop: _ => answer);
        string Remove(int seat, CharacterId who)
        {
            stolen.Clans.Give(seat, tick => new RemoveComponent(stolen.Car.Id, TestVehicles.RackSlot) { Character = who, Tick = tick });
            var told = stolen.Clans.Heard(seat == Clans.SeatA ? stolen.Clans.A : stolen.Clans.B);
            return string.Join('|', told);
        }

        // Held by B: its owner's command is another clan's.
        Assert.Equal("Car belongs to another clan.", Remove(Clans.SeatA, stolen.Own));
        var far = stolen.Clans.Add(stolen.Clans.B, -300, 0);
        Assert.Equal(VehicleReach.OutOfReach, Remove(Clans.SeatB, far));
        answer = NoGarage;
        Assert.Equal(NoGarage, Remove(Clans.SeatB, stolen.Thief));
        Assert.Equal(Rack.Id, stolen.At(TestVehicles.RackSlot));
        answer = null;
        Assert.Equal("", Remove(Clans.SeatB, stolen.Thief));
        Assert.Null(stolen.At(TestVehicles.RackSlot));
    }

    [Fact]
    public void StripTakesOnePartByTheSameHoursTheRequiredOnesLast()
    {
        using var stolen = new Stolen();
        var world = stolen.Sim.World;
        ItemInstance? Strip()
        {
            ItemInstance? part = null;
            stolen.Sim.InTick(_ => part = stolen.Sim.Vehicles.Strip(world, stolen.Car.Id));
            return part;
        }

        stolen.Car.HeldHours = 23.9;
        Assert.Null(Strip());

        stolen.Car.HeldHours = 24 * 3;
        Assert.Equal(Rack.Id, Strip()?.Record);
        Assert.Equal(Engine.Id, Strip()?.Record);
        Assert.False(stolen.Car.Definition.Operable);
        Assert.Equal(TestVehicles.SmallWheels.Id, Strip()?.Record);
        Assert.Equal(3, stolen.Car.Stripped);
        Assert.Null(Strip());
        Assert.Empty(world.GroundItems.All);

        VehicleOwners.ClearTheft(stolen.Car);
        stolen.Car.HeldHours = 1000;
        stolen.Sim.Fit(stolen.Car.Id, TestVehicles.RackSlot, Rack);
        Assert.Null(Strip());
    }

    [Fact]
    public void StripLeavesARarePartUntilNothingElseIsLeft()
    {
        using var stolen = new Stolen(rareEngine: true);
        stolen.Car.HeldHours = 24 * 3;
        var order = new List<string?>();
        for (int i = 0; i < 3; i++) stolen.Sim.InTick(_ => order.Add(stolen.Sim.Vehicles.Strip(stolen.Sim.World, stolen.Car.Id)?.Record));

        Assert.Equal([Rack.Id, TestVehicles.SmallWheels.Id, Engine.Id], order);
    }

    [Fact]
    public void AStolenWrecksPartsComeOutByTheHoursToo()
    {
        using var stolen = new Stolen(workshop: _ => NoGarage);
        stolen.Sim.Hit(stolen.Car.Id, 100000);
        stolen.Sim.RunSeconds(12);
        var thief = stolen.Clans.Add(stolen.Clans.B, stolen.Car.Position.X - 20, stolen.Car.Position.Z);
        stolen.Heard();

        stolen.Clans.Give(Clans.SeatB, tick => Lift(thief, stolen.Car, TestVehicles.EngineSlot, tick));
        Assert.Equal(Next(24), stolen.Heard());

        stolen.Car.HeldHours = 25;
        stolen.Clans.Give(Clans.SeatB, tick => Lift(thief, stolen.Car, TestVehicles.EngineSlot, tick));
        Assert.Equal("", stolen.Heard());
        Assert.Null(stolen.At(TestVehicles.EngineSlot));
        Assert.Equal(1, stolen.Car.Stripped);
    }

    [Fact]
    public void WhatWasTakenCountsAfterASaveToo()
    {
        byte[] save;
        VehicleId id;
        using (var stolen = new Stolen())
        {
            id = stolen.Car.Id;
            stolen.Car.HeldHours = 24;
            Assert.Equal("", stolen.Take(TestVehicles.RackSlot));
            save = stolen.Sim.Save();
        }

        using var clans = new Clans(save, definitions: Definitions, components: [Engine, Rack], records: Damaged);
        Assert.Equal(1, clans.Sim.Get(id).Stripped);
        Assert.NotNull(clans.Sim.Vehicles.Owners.TooSoon(clans.Sim.World, clans.Sim.Get(id)));
    }

    [Fact]
    public void MoveToKeepsItsCargoAndOwnersAndRefusesOneWithSomebodyAboard()
    {
        using var clans = new Clans();
        var sim = clans.Sim;
        var (cart, puller) = clans.Pulled();
        sim.InTick(_ => cart.Inventories[0].Add(VehicleComponents.Item(sim.Vehicles.Factory, TestVehicles.Rack)));
        var to = new Vector3(2000, SimWorld.Ground, 2000);
        bool Move(Vector3 at)
        {
            bool moved = false;
            sim.InTick(world => moved = sim.Vehicles.MoveTo(world, cart.Id, at, 1));
            return moved;
        }

        var was = cart.Position;
        Assert.False(Move(to));
        Assert.True(Vector3.Distance(was, cart.Position) < 5);

        clans.Give(Clans.SeatA, tick => new LeaveVehicleOrder([puller]) { Tick = tick });
        sim.RunSeconds(2);
        Assert.False(Move(new Vector3(float.NaN, 0, 0)));
        Assert.True(Move(to));

        Assert.True(Vector2.Distance(new(cart.Position.X, cart.Position.Z), new(to.X, to.Z)) < 1, $"at {cart.Position}");
        Assert.Equal("clan-0", cart.Owner);
        Assert.Single(cart.Inventories[0].Items);
        Assert.Same(cart, sim.Vehicles.Find(cart.Id));
        sim.RunSeconds(3);
        Assert.True(Vector2.Distance(new(cart.Position.X, cart.Position.Z), new(to.X, to.Z)) < 5, $"at rest at {cart.Position}");

        // Another stands there: it goes beside it.
        var other = sim.Get(sim.Spawn(TestVehicles.Puller, 4000, 4000));
        Assert.True(Move(other.Position));
        Assert.True(Vector3.Distance(cart.Position, other.Position) > cart.Definition.Radius, $"on top of it at {cart.Position}");
    }

    [Fact]
    public void AWrecksEmptiedSlotsCrossAndItsViewShowsNothingInThem()
    {
        var wreck = Wires.Cart(3) with { Destroyed = true, Gone = ["bed", "side"] };
        var across = Assert.Single(Wires.Across(new VehicleViews([wreck, Wires.Cart(4) with { TitleOwner = 2 }])).All, v => v.Id.Value == 3);
        Assert.Equal(["bed", "side"], across.Gone);
        Assert.Equal(-1, across.TitleOwner);

        using var sim = World();
        var car = sim.Get(Wreck(sim));
        sim.Swap(car.Id, TestVehicles.RackSlot, null);
        var view = Assert.Single(((VehicleViews)sim.Vehicles.Publish(sim.World)!).All);
        Assert.Equal([TestVehicles.RackSlot], view.Gone);
        Assert.Null(view.Slots.Single(s => s.Slot.Id == TestVehicles.RackSlot).Component);
        Assert.NotNull(view.Slots.Single(s => s.Slot.Id == TestVehicles.EngineSlot).Component);
        Assert.True(view.PartsLeft);
        Assert.True((view with { Gone = [TestVehicles.RackSlot, TestVehicles.EngineSlot] }) is { PartsLeft: false, Salvageable: true });
    }

    [Fact]
    public void BlankDamagedAndWreckItemsAreRefused()
    {
        Assert.NotNull((Engine with { DamagedItem = " " }).Problem());
        Assert.NotNull((Engine with { DamagedItem = Engine.Id }).Problem());
        Assert.NotNull((TestVehicles.All[TestVehicles.Car] with { WreckItem = "" }).Problem());
        Assert.NotNull((TestVehicles.All[TestVehicles.Car] with { WreckItem = Plate, WreckCount = 0 }).Problem());
        Assert.Null(Definitions[TestVehicles.Car].Problem());
    }

    [Fact]
    public void AClickThatTakesFromTheContainerIsAskedAsATakeOutOfThePartsSlot()
    {
        string? answer = NoGarage;
        var asked = new List<WorkshopAsk>();
        using var sim = new SimWorld(production: true, workshop: ask =>
        {
            asked.Add(ask);
            return answer;
        });
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        var who = sim.AddCharacter(-20, 0, player: true);
        int engine = car.Components.Items.FindIndex(i => i.Section == TestVehicles.EngineSlot);
        void Take()
        {
            sim.Send(tick => new TakeFromMachine(who, VehicleComponents.Key(car.Id), -1, engine) { Tick = tick });
            sim.Run(1);
        }

        Take();
        Assert.NotNull(VehicleComponents.In(car.Components, TestVehicles.EngineSlot));
        Assert.Equal((TestVehicles.EngineSlot, true), (asked[^1].Slot, asked[^1].TakesOut));

        answer = null;
        Take();
        Assert.Null(VehicleComponents.In(car.Components, TestVehicles.EngineSlot));
    }

    [Fact]
    public void APartWhoseCodeThrowsAsASaveLoadsGoesOutAndTheVehicleKeepsTheRest()
    {
        bool broken = false;
        var touchy = TestVehicles.Rack with { Id = "test-rack-touchy", Apply = d => broken ? throw new InvalidOperationException("a mod's fault") : d };
        byte[] save;
        VehicleId id;
        using (var sim = new SimWorld(components: [touchy]))
        {
            id = sim.Spawn(TestVehicles.Car);
            sim.Fit(id, TestVehicles.RackSlot, touchy);
            sim.Fit(id, TestVehicles.EngineSlot, TestVehicles.StrongEngine);
            save = sim.Save();
        }

        broken = true;
        using var loaded = new SimWorld(save: save, components: [touchy]);

        var car = loaded.Get(id);
        Assert.Equal(TestVehicles.StrongEngine.Id, car.Definition.Installed[TestVehicles.EngineSlot].Id);
        Assert.False(car.Definition.Installed.ContainsKey(TestVehicles.RackSlot));
        loaded.Run(2);
        Assert.Null(VehicleComponents.In(car.Components, TestVehicles.RackSlot));
        Assert.Equal(touchy.Id, Assert.Single(loaded.World.GroundItems.All).Item.Record);
        Assert.True(car.Definition.Operable);
    }
}
