using System.Numerics;
using Meitou.Data.Fcs;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// Picking a vehicle up as the item it packs into (<see cref="PickUpVehicleOrder"/>, <see cref="VehiclePacking"/>): only an undamaged, empty one
/// with nobody at it, only by its owner's clan, and the vehicle goes as the item comes, in one tick.
/// </summary>
public class PackTests
{
    const string Packed = "test-packed-cart", Packable = "test-packable";

    static readonly Dictionary<string, VehicleDefinition> Definitions = new(TestVehicles.All)
    {
        [Packable] = TestVehicles.PullerDefinition with { Id = Packable, PackedItem = Packed },
    };

    static readonly ComponentDefinition Item = new(Packed) { Name = "Packed cart", Width = 4, Height = 3 };

    static Clans World(IVehicleListener? listener = null) => new(listener: listener, definitions: Definitions, components: [Item]);

    static Vehicle Cart(Clans clans, int? owner)
    {
        var cart = clans.Sim.Get(clans.Sim.Spawn(Packable));
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, owner ?? -1);
        return cart;
    }

    static int Count(Clans clans, CharacterId who) => clans.Cold(who).Inventory!.Items.Count(i => i.Record == Packed);

    static void PickUp(Clans clans, int seat, CharacterId who, Vehicle cart) =>
        clans.Give(seat, tick => new PickUpVehicleOrder(who, cart.Id) { Tick = tick });

    static ItemInstance Iron() => new() { Record = "test-iron", Name = "Iron", Type = FcsRecordType.Item, Width = 1, Height = 1 };

    sealed class Watch : IVehicleListener
    {
        public Func<bool>? Holds;
        public List<bool> HeldAtRemoval { get; } = [];
        public void Removed(World world, VehicleSystem vehicles, VehicleId vehicle) => HeldAtRemoval.Add(Holds!());
    }

    [Fact]
    public void OneAtItPicksItUpInOneTick()
    {
        var watch = new Watch();
        using var clans = World(watch);
        var cart = Cart(clans, clans.A.Index);
        var who = clans.Add(clans.A, 20, 0);
        watch.Holds = () => Count(clans, who) == 1;

        PickUp(clans, Clans.SeatA, who, cart);

        Assert.Equal(0, clans.Sim.Vehicles.Count);
        Assert.Equal(1, Count(clans, who));
        Assert.Equal([true], watch.HeldAtRemoval);
        Assert.Empty(clans.Heard(clans.A));
    }

    [Fact]
    public void OneAwayWalksToItAndPicksItUpThere()
    {
        using var clans = World();
        var cart = Cart(clans, null);
        var who = clans.Add(clans.A, 300, 0);

        PickUp(clans, Clans.SeatA, who, cart);
        Assert.Equal(1, clans.Sim.Vehicles.Orders.BoardingCount);
        Assert.Equal((1, 0), (clans.Sim.Vehicles.Count, Count(clans, who)));
        clans.Sim.RunSeconds(30);

        Assert.Equal((0, 1), (clans.Sim.Vehicles.Count, Count(clans, who)));
        Assert.True(clans.At(who).X < 100);
    }

    public static TheoryData<string, string> Why => new()
    {
        { "cargo", "Hand cart can't be picked up until it is empty." },
        { "held", "Hand cart can't be picked up until it is empty." },
        { "puller", "Hand cart can't be picked up while somebody pulls it or rides on it." },
        { "damage", "Hand cart must be repaired before it is picked up." },
        { "room", " has no room for Packed cart." },
    };

    static void Spoil(Clans clans, Vehicle cart, CharacterId who, string how)
    {
        switch (how)
        {
            case "cargo":
                clans.Sim.InTick(_ => Assert.True(cart.Inventories[0].Add(Iron())));
                break;
            case "held":
                // Lifted out of it by one of the clan who stands at it: the cart is empty, but the item would go back.
                var mate = clans.Add(clans.A, -20, 0);
                var iron = Iron();
                string key = VehicleInventories.Key(cart.Id);
                clans.Sim.InTick(_ => Assert.True(cart.Inventories[0].Add(iron)));
                (clans.Seat(Clans.SeatA).OpenContainer, clans.Seat(Clans.SeatA).ContainerOpener) = (key, mate);
                clans.Give(Clans.SeatA, tick => new LiftItem(mate, ItemOwner.AtSite(key), new InventoryItemToken(0, iron.Record, iron.Section,
                    iron.X, iron.Y, iron.Quantity, iron.Quality), 1) { Tick = tick });
                Assert.Empty(cart.Inventories[0].Items);
                Assert.NotNull(clans.Seat(Clans.SeatA).Held);
                break;
            case "puller":
                var puller = clans.Add(clans.A, 0, 30);
                Assert.True(clans.Sim.Seat(cart.Id, puller, 0));
                break;
            case "damage":
                clans.Sim.Hit(cart.Id, 1);
                clans.Sim.Run(1);
                break;
            case "room":
                clans.Sim.InTick(_ =>
                {
                    var bag = clans.Cold(who).Inventory!;
                    while (bag.Add(Iron())) { }
                });
                break;
        }
    }

    [Theory]
    [MemberData(nameof(Why))]
    public void AnythingLostWithItRefusesItWithTheReason(string how, string told)
    {
        using var clans = World();
        var cart = Cart(clans, clans.A.Index);
        var who = clans.Add(clans.A, 20, 0);
        Spoil(clans, cart, who, how);
        clans.Heard(clans.A);

        PickUp(clans, Clans.SeatA, who, cart);
        clans.Sim.Run(2);

        Assert.Equal((1, 0), (clans.Sim.Vehicles.Count, Count(clans, who)));
        Assert.EndsWith(told, Assert.Single(clans.Heard(clans.A)));
        Assert.Equal(0, clans.Sim.Vehicles.Orders.BoardingCount);
    }

    [Theory]
    [MemberData(nameof(Why))]
    public void ItIsCheckedAgainWhenTheWalkerArrives(string how, string told)
    {
        using var clans = World();
        var cart = Cart(clans, clans.A.Index);
        var who = clans.Add(clans.A, 300, 0);
        PickUp(clans, Clans.SeatA, who, cart);
        Assert.Equal(1, clans.Sim.Vehicles.Orders.BoardingCount);

        Spoil(clans, cart, who, how);
        clans.Sim.RunSeconds(30);

        Assert.Equal((1, 0), (clans.Sim.Vehicles.Count, Count(clans, who)));
        Assert.EndsWith(told, Assert.Single(clans.Heard(clans.A)));
    }

    [Fact]
    public void AnotherClanPicksUpNeitherTheCartNorOneClaimedOnTheWay()
    {
        using var clans = World();
        var cart = Cart(clans, clans.A.Index);
        var near = clans.Add(clans.B, 20, 0);

        PickUp(clans, Clans.SeatB, near, cart);
        Assert.Equal(["Hand cart belongs to another clan."], clans.Heard(clans.B));

        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, -1);
        var far = clans.Add(clans.B, -300, 0);
        PickUp(clans, Clans.SeatB, far, cart);
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);
        clans.Sim.RunSeconds(30);

        Assert.Equal((1, 0, 0), (clans.Sim.Vehicles.Count, Count(clans, near), Count(clans, far)));
    }

    [Fact]
    public void TwoWhoPickItUpInOneTickGetOneItemBetweenThem()
    {
        using var clans = World();
        var cart = Cart(clans, clans.A.Index);
        var (one, two) = (clans.Add(clans.A, 20, 0), clans.Add(clans.A, -20, 0));

        clans.Sim.Send(tick => new PickUpVehicleOrder(one, cart.Id) { Tick = tick, Seat = Clans.SeatA });
        clans.Sim.Send(tick => new PickUpVehicleOrder(two, cart.Id) { Tick = tick, Seat = Clans.SeatA });
        clans.Sim.Run(2);

        Assert.Equal(0, clans.Sim.Vehicles.Count);
        Assert.Equal(1, Count(clans, one) + Count(clans, two));
    }

    public static TheoryData<string, string?> AtOnce => new()
    {
        { "another clan's", "Hand cart belongs to another clan." },
        { "somebody else's character", null },
        { "not empty", "Hand cart can't be picked up until it is empty." },
        { "packs into nothing", null },
    };

    [Theory]
    [MemberData(nameof(AtOnce))]
    public void WhatIsRefusedAtOnceSendsNobodyWalking(string why, string? told)
    {
        using var clans = World();
        var cart = why == "packs into nothing" ? clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller)) : Cart(clans, clans.A.Index);
        var who = why == "another clan's" ? clans.Add(clans.B, 300, 0) : clans.Add(clans.A, 300, 0);
        int seat = why is "another clan's" or "somebody else's character" ? Clans.SeatB : Clans.SeatA;
        if (why == "somebody else's character") clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, -1);
        if (why == "not empty") clans.Sim.InTick(_ => Assert.True(cart.Inventories[0].Add(Iron())));
        var from = clans.At(who);

        PickUp(clans, seat, who, cart);
        Assert.Equal(0, clans.Sim.Vehicles.Orders.BoardingCount);
        clans.Sim.RunSeconds(3);

        Assert.Equal(from, clans.At(who));
        Assert.Equal((1, 0), (clans.Sim.Vehicles.Count, Count(clans, who)));
        Assert.Equal(told is null ? [] : [told], clans.Heard(seat == Clans.SeatA ? clans.A : clans.B));
    }

    [Fact]
    public void ASinglePlayerPicksItUpTooAndNobodyOwnsAVehicleThere()
    {
        using var sim = new SimWorld(definitions: Definitions, components: [Item]);
        var cart = sim.Get(sim.Spawn(Packable));
        Clans.Ids(sim.Vehicles);
        sim.Vehicles.SetOwner(sim.World, cart.Id, 0);
        Assert.Null(cart.Owner);
        var who = sim.AddCharacter(20, 0, player: true);

        sim.Send(tick => new PickUpVehicleOrder(who, cart.Id) { Tick = tick });
        sim.Run(1);

        Assert.Equal(0, sim.Vehicles.Count);
        Assert.True(sim.World.Characters.TryResolveNext(who, out int slot));
        Assert.Equal(Packed, Assert.Single(sim.World.Characters.Cold(slot)!.Inventory!.Items).Record);
    }
}
