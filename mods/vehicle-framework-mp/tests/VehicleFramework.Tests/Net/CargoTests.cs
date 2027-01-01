using Meitou.Data.Fcs;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;
using Meitou.Simulation.Trading;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// What is in a vehicle on a server: only its owner's clan moves it in or out, by every way the engine has, it is never made or lost by two who
/// move it at once, and a hand-drawn vehicle that is destroyed drops all of it.
/// </summary>
public class CargoTests
{
    const string Others = "Hand cart belongs to another clan.";

    static ItemInstance Iron(int quantity = 1) => new()
    {
        Record = "test-iron", Name = "Iron", Type = FcsRecordType.Item, Width = 1, Height = 1, StackLimit = 100, Quantity = quantity,
    };

    static int Slot(Clans clans, CharacterId id) => clans.Sim.World.Characters.TryResolveNext(id, out int slot) ? slot : throw new InvalidOperationException();

    static Inventory Own(Clans clans, CharacterId id) => clans.Cold(id).Inventory!;

    static InventoryItemToken Token(Inventory grid, ItemInstance item) =>
        new(grid.Items.IndexOf(item), item.Record, item.Section, item.X, item.Y, item.Quantity, item.Quality);

    static int Units(params Inventory[] inventories) => inventories.Sum(i => i.Items.Sum(item => item.Quantity));

    /// <summary>
    /// Clan A's cart with a stack in it, a character of each clan beside it with a stack of its own, and both seats' windows of it open, as one
    /// left open from before the cart was anybody's would be.
    /// </summary>
    sealed class Scene : IDisposable
    {
        public Clans Clans { get; } = new(production: true);
        public Vehicle Cart { get; }
        public CharacterId Own { get; }
        public CharacterId Thief { get; }
        public string Key { get; }
        public ItemInstance Stored { get; } = Iron(10);
        public ItemInstance Mine { get; } = Iron(3);
        public ItemInstance Theirs { get; } = Iron(4);
        public ItemOwner Store => ItemOwner.AtSite(Key);
        public Inventory Grid => Cart.Inventories[0];

        public Scene()
        {
            Cart = Clans.Sim.Get(Clans.Sim.Spawn(TestVehicles.Puller));
            Own = Clans.Add(Clans.A, 20, 0);
            Thief = Clans.Add(Clans.B, -20, 0);
            Key = VehicleInventories.Key(Cart.Id);
            Clans.Sim.InTick(_ => Assert.True(Grid.Add(Stored) && CargoTests.Own(Clans, Own).Add(Mine) && CargoTests.Own(Clans, Thief).Add(Theirs)));
            Clans.Sim.Vehicles.SetOwner(Clans.Sim.World, Cart.Id, Clans.A.Index);
            Clans.Heard(Clans.A);
            Clans.Heard(Clans.B);
        }

        /// <summary>
        /// Opens the seat's window of the cart behind the framework's back and gives <paramref name="make"/>'s command in the same tick.
        /// </summary>
        public void Give(int seat, CharacterId actor, Func<long, SimCommand> make)
        {
            (Clans.Seat(seat).OpenContainer, Clans.Seat(seat).ContainerOpener) = (Key, actor);
            Clans.Give(seat, make);
        }

        public void Dispose() => Clans.Dispose();
    }

    public static TheoryData<string> Takes => new() { "lift", "click" };

    [Theory]
    [MemberData(nameof(Takes))]
    public void AnotherClanTakesNothingOutAndTheOwnersDo(string how)
    {
        using var scene = new Scene();
        var clans = scene.Clans;
        SimCommand Make(CharacterId who, long tick) => how == "lift"
            ? new LiftItem(who, scene.Store, Token(scene.Grid, scene.Stored), 10) { Tick = tick }
            : new TakeFromMachine(who, scene.Key, -1) { Tick = tick };

        scene.Give(Clans.SeatB, scene.Thief, tick => Make(scene.Thief, tick));

        Assert.Equal([scene.Stored], scene.Grid.Items);
        Assert.Equal(10, scene.Stored.Quantity);
        Assert.Null(clans.Seat(Clans.SeatB).Held);
        Assert.Equal([Others], clans.Heard(clans.B));

        scene.Give(Clans.SeatA, scene.Own, tick => Make(scene.Own, tick));
        Assert.Empty(clans.Heard(clans.A));
        Assert.True(Units(scene.Grid) < 10);
        Assert.Equal(13, Units(scene.Grid, Own(clans, scene.Own)) + (clans.Seat(Clans.SeatA).Held?.Item.Quantity ?? 0));
    }

    public static TheoryData<string> Puts => new() { "drag", "swap", "click" };

    [Theory]
    [MemberData(nameof(Puts))]
    public void AnotherClanPutsNothingInAndTheOwnersDo(string how)
    {
        using var scene = new Scene();
        var clans = scene.Clans;
        // A swap: onto a cell of the cart's that holds something of another kind.
        var other = new ItemInstance { Record = "test-plate", Name = "Plate", Type = FcsRecordType.Item, Width = 1, Height = 1 };
        if (how == "swap")
            clans.Sim.InTick(_ =>
            {
                (other.Section, other.X, other.Y) = ("main", 3, 3);
                scene.Grid.Items.Add(other);
            });
        var before = scene.Grid.Items.ToArray();
        int units = Units(scene.Grid);

        void Put(int seat, CharacterId who, ItemInstance item)
        {
            if (how == "click")
            {
                scene.Give(seat, who, tick => new PutInMachine(who, Token(Own(clans, who), item), scene.Key, -1, -1) { Tick = tick });
                return;
            }

            scene.Give(seat, who, tick => new LiftItem(who, ItemOwner.Of(who), Token(Own(clans, who), item), item.Quantity) { Tick = tick });
            Assert.Same(item, clans.Seat(seat).Held?.Item);
            var (x, y) = how == "swap" ? (3, 3) : (2, 2);
            scene.Give(seat, who, tick => new PlaceHeld(scene.Store, "main", x, y) { Tick = tick });
        }

        Put(Clans.SeatB, scene.Thief, scene.Theirs);

        Assert.Equal(before, scene.Grid.Items);
        Assert.Equal(4, Units(Own(clans, scene.Thief)));
        Assert.Equal([Others], clans.Heard(clans.B));

        Put(Clans.SeatA, scene.Own, scene.Mine);
        Assert.Empty(clans.Heard(clans.A));
        Assert.True(Units(scene.Grid) > units);
    }

    public static TheoryData<string> Ways => new() { "arrange", "read" };

    [Theory]
    [MemberData(nameof(Ways))]
    public void TheWaysThatAskNoModAreRefusedBeforeTheEngineSeesThem(string how)
    {
        using var scene = new Scene();
        var clans = scene.Clans;
        SimCommand Make(CharacterId who, long tick, int seat) => (how == "arrange"
            ? (SimCommand)new ArrangeMachine(scene.Key) { Tick = tick }
            : new ReadBlueprint(who, scene.Store, Token(scene.Grid, scene.Stored)) { Tick = tick }) with { Seat = seat };

        clans.Sim.InTick(world =>
        {
            Assert.Empty(clans.Sim.Vehicles.Take(world, [Make(scene.Thief, world.Tick, Clans.SeatB)]));
            Assert.Single(clans.Sim.Vehicles.Take(world, [Make(scene.Own, world.Tick, Clans.SeatA)]));
        });
        Assert.Equal([Others], clans.Heard(clans.B));
    }

    public static TheoryData<string> Ends => new() { "place", "give", "drop" };

    [Theory]
    [MemberData(nameof(Ends))]
    public void WhatWasOnTheMouseWhenTheCartBecameAnothersGoesBackIntoIt(string how)
    {
        using var clans = new Clans(production: true);
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var early = clans.Add(clans.B, 20, 0);
        var mate = clans.Add(clans.B, 25, 0);
        var stored = Iron(10);
        clans.Sim.InTick(_ => Assert.True(cart.Inventories[0].Add(stored)));
        string key = VehicleInventories.Key(cart.Id);
        var seat = clans.Seat(Clans.SeatB);
        (seat.OpenContainer, seat.ContainerOpener) = (key, early);
        clans.Give(Clans.SeatB, tick => new LiftItem(early, ItemOwner.AtSite(key), Token(cart.Inventories[0], stored), 10) { Tick = tick });
        Assert.NotNull(seat.Held);

        // The cart becomes clan A's, and the other's drop arrives before the framework's step has closed the window.
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);
        clans.Give(Clans.SeatB, tick => how switch
        {
            "place" => new PlaceHeld(ItemOwner.Of(early), "main", 0, 0) { Serial = 7, Tick = tick },
            "give" => new GiveHeld(mate) { Serial = 7, Tick = tick },
            _ => new DropHeld { Serial = 7, Tick = tick },
        });

        Assert.Null(seat.Held);
        Assert.Null(seat.OpenContainer);
        Assert.Equal(7, seat.HeldSerial);
        Assert.Equal([stored], cart.Inventories[0].Items);
        Assert.Empty(Own(clans, early).Items);
        Assert.Empty(Own(clans, mate).Items);
        Assert.Equal(0, clans.Sim.World.GroundItems.Count);
        Assert.Contains(Others, clans.Heard(clans.B));
    }

    [Fact]
    public void AClosedWindowGivesBackWhatWasLiftedOutOfIt()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var early = clans.Add(clans.B, 20, 0);
        var stored = Iron(10);
        clans.Sim.InTick(_ => Assert.True(cart.Inventories[0].Add(stored)));
        string key = VehicleInventories.Key(cart.Id);
        var seat = clans.Seat(Clans.SeatB);
        clans.Give(Clans.SeatB, tick => new OpenContainerOrder([early], key) { Tick = tick });
        clans.Give(Clans.SeatB, tick => new LiftItem(early, ItemOwner.AtSite(key), Token(cart.Inventories[0], stored), 10) { Tick = tick });
        Assert.NotNull(seat.Held);

        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);
        clans.Sim.Run(2);

        Assert.Null(seat.OpenContainer);
        Assert.Null(seat.Held);
        Assert.Equal([stored], cart.Inventories[0].Items);
    }

    [Fact]
    public void TwoWhoLiftOneStackInOneTickNeitherCopyNorLoseIt()
    {
        using var clans = new Clans();
        var (cart, _) = clans.Pulled();
        var (one, two) = (clans.Add(clans.A, 20, 0), clans.Add(clans.A, -20, 0));
        string key = VehicleInventories.Key(cart.Id);
        var seat = clans.Seat(Clans.SeatA);
        // A second player of the same clan.
        var second = (PlayerSeat)typeof(PlayerRoster).GetMethod("AddSeat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            [typeof(PlayerFaction)])!.Invoke(clans.Sim.World.Players, [clans.A])!;
        (seat.OpenContainer, seat.ContainerOpener) = (key, one);
        (second.OpenContainer, second.ContainerOpener) = (key, two);
        clans.Sim.InTick(_ => Assert.True(cart.Inventories[0].Add(Iron(10))));
        int Total() => Units(cart.Inventories[0], Own(clans, one), Own(clans, two)) + (seat.Held?.Item.Quantity ?? 0) + (second.Held?.Item.Quantity ?? 0);

        for (int round = 0; round < 50; round++)
        {
            var stored = cart.Inventories[0].Items[0];
            var token = Token(cart.Inventories[0], stored);
            int count = round % 2 == 0 ? stored.Quantity : 1;
            clans.Sim.Send(tick => new LiftItem(one, ItemOwner.AtSite(key), token, count) { Tick = tick, Seat = Clans.SeatA });
            clans.Sim.Send(tick => new LiftItem(two, ItemOwner.AtSite(key), token, count) { Tick = tick, Seat = second.Id });
            clans.Sim.Run(1);
            Assert.Equal(10, Total());

            clans.Sim.Send(tick => new PlaceHeld(ItemOwner.AtSite(key), "main", 0, 0) { Tick = tick, Seat = Clans.SeatA });
            clans.Sim.Send(tick => new PlaceHeld(ItemOwner.AtSite(key), "main", 1, 1) { Tick = tick, Seat = second.Id });
            clans.Sim.Run(1);
            Assert.Equal(10, Total());
            Assert.Null(seat.Held);
        }
    }

    [Fact]
    public void ADestroyedHandCartDropsEveryStackWholeAndWhatWasOnTheMouse()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var holder = clans.Add(clans.A, 20, 0);
        var heavy = new ItemInstance { Record = "test-plate", Name = "Plate", Type = FcsRecordType.Item, Width = 1, Height = 1, UnitWeight = 500, StackLimit = 100, Quantity = 30 };
        var light = Iron(10);
        clans.Sim.InTick(_ => Assert.True(cart.Inventories[0].Add(heavy) && cart.Inventories[0].Add(light)));
        var seat = clans.Seat(Clans.SeatA);
        (seat.OpenContainer, seat.ContainerOpener) = (VehicleInventories.Key(cart.Id), holder);
        clans.Give(Clans.SeatA, tick => new LiftItem(holder, ItemOwner.AtSite(VehicleInventories.Key(cart.Id)), Token(cart.Inventories[0], light), 4) { Tick = tick });
        var held = seat.Held!.Item;
        Assert.Equal(4, held.Quantity);

        clans.Sim.Hit(cart.Id, cart.Definition.Health * 2);
        clans.Sim.Run(2);

        Assert.True(cart.Destroyed);
        Assert.Empty(cart.Inventories);
        Assert.Null(seat.Held);
        var lying = clans.Sim.World.GroundItems.All.Select(g => g.Item).ToList();
        Assert.Equal(3, lying.Count);
        Assert.Contains(heavy, lying);
        Assert.Contains(light, lying);
        Assert.Contains(held, lying);
        Assert.Equal(40, lying.Sum(i => i.Quantity));
    }

    [Fact]
    public void OutsideAServerNothingIsRefused()
    {
        using var sim = new SimWorld();
        Clans.Ids(sim.Vehicles);
        sim.World.Players.Factions[0].Index = 0;
        var cart = sim.Get(sim.Spawn(TestVehicles.Puller));
        cart.Owner = "clan-0";
        var actor = sim.AddCharacter(20, 0, player: true);
        Assert.True(sim.World.Characters.TryResolveNext(actor, out int slot));
        sim.World.Characters.Cold(slot)!.Faction = 1;
        sim.Run(1);
        Assert.Equal(0, sim.Vehicles.Owners.Controller(sim.World, cart));   // a clan the actor is not of

        Assert.Null(sim.Vehicles.Owners.Refusal(sim.World, VehicleInventories.Key(cart.Id), actor));
    }

    [Fact]
    public void AServerShowsNothingOfAVehicleThroughItsSections()
    {
        byte[] save;
        using (var alone = new SimWorld())
        {
            // A car with a gun of the framework's, which no server runs.
            var car = alone.Spawn(TestVehicles.Car);
            alone.Fit(car, TestVehicles.RackSlot, TestVehicles.GunRack);
            alone.Fit(car, TestVehicles.GunSlot1, TestVehicles.Rifle);
            alone.Spawn(TestVehicles.Puller, x: 500);
            alone.Run(1);
            Assert.NotEmpty(alone.Vehicles.Sections(alone.World, VehicleComponents.Key(car)));
            save = alone.Save();
        }

        using var clans = new Clans(save);
        Assert.Equal(2, clans.Sim.Vehicles.Count);
        Assert.All(clans.Sim.Vehicles.All, v =>
        {
            Assert.Empty(clans.Sim.Vehicles.Sections(clans.Sim.World, VehicleInventories.Key(v.Id)));
            Assert.Empty(clans.Sim.Vehicles.Sections(clans.Sim.World, VehicleAmmo.Key(v.Id)));
            Assert.Empty(clans.Sim.Vehicles.Sections(clans.Sim.World, VehicleComponents.Key(v.Id)));
        });
    }
}
