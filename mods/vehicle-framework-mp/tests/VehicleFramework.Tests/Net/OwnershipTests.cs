using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// Whose a vehicle is on a server (<see cref="VehicleOwners"/>), and that another clan can do nothing with it, whatever its game sends.
/// </summary>
public class OwnershipTests
{
    static readonly Vector3 Far = new(0, SimWorld.Ground, 3000);
    const string Others = "Hand cart belongs to another clan.";

    [Theory]
    [InlineData(-1, 0, true)]
    [InlineData(-1, -1, true)]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, -1, false)]
    public void OnlyItsClanOrAnybodyWhileItIsNobodys(int owner, int faction, bool may) => Assert.Equal(may, VehicleOwners.Allows(owner, faction));

    [Fact]
    public void TakingTheBarMakesItTheClansAndARiderOnTheBedDoesNot()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var rider = clans.Add(clans.B, 20, 0);
        Assert.True(clans.Sim.Seat(cart.Id, rider, 1));
        Assert.Null(cart.Owner);
        Assert.Equal(-1, clans.Sim.Vehicles.View(clans.Sim.World, cart.Id)!.Owner);

        var puller = clans.Add(clans.A, 0, 30);
        Assert.True(clans.Sim.Seat(cart.Id, puller, 0));
        Assert.Equal("clan-0", cart.Owner);
        Assert.Equal(0, clans.Sim.Vehicles.View(clans.Sim.World, cart.Id)!.Owner);
        // The other clan's rider was on the bed before it was anybody's: it gets out.
        clans.Sim.Run(1);
        Assert.Equal([puller, CharacterId.None], cart.Riders);
    }

    [Fact]
    public void ACarriedInjuredOfAnotherClanStaysOnTheBed()
    {
        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        var hurt = clans.Add(clans.B, 20, 0);
        clans.Sim.InTick(_ => clans.Cold(hurt).Medical!.KnockOut(600));
        clans.Sim.InTick(world => VehicleRiders.Seat(world, cart, 1, Slot(clans, hurt)));
        clans.Sim.RunSeconds(1);
        Assert.Equal([puller, hurt], cart.Riders);
    }

    [Fact]
    public void NothingIsClaimedOutsideAServerAndAnOwnerIsHashedOnlyWhereThereIsOne()
    {
        using var sim = new SimWorld();
        Clans.Ids(sim.Vehicles);
        var cart = sim.Get(sim.Spawn(TestVehicles.Puller));
        Assert.True(sim.Seat(cart.Id, sim.AddCharacter(0, 30, player: true), 0));
        Assert.Null(cart.Owner);

        var (hash, save) = (sim.Hash(), sim.Save());
        cart.Owner = "clan-7";
        Assert.NotEqual(hash, sim.Hash());
        Assert.NotEqual(save, sim.Save());
        cart.Owner = null;
        Assert.Equal(hash, sim.Hash());
        Assert.Equal(save, sim.Save());
    }

    [Fact]
    public void SetOwnerNamesAClanByItsPlaceAndNobodyByNone()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, 1);
        Assert.Equal("clan-1", cart.Owner);
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, -1);
        Assert.Null(cart.Owner);
    }

    [Fact]
    public void AnotherClanCannotBoardItAndOnlyItIsTold()
    {
        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        var thief = clans.Add(clans.B, 40, 0);
        var at = clans.At(thief);

        clans.Give(Clans.SeatB, tick => new BoardOrder([thief], cart.Id) { Tick = tick });
        clans.Sim.RunSeconds(8);

        Assert.Equal([puller, CharacterId.None], cart.Riders);
        Assert.Equal(at, clans.At(thief));
        Assert.Equal(["Somebody is guarding it."], clans.Heard(clans.B));
        Assert.Empty(clans.Heard(clans.A));
    }

    [Fact]
    public void AWalkToACartThatBecameAnothersEndsWithoutASeat()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var walker = clans.Add(clans.B, 150, 0);
        clans.Give(Clans.SeatB, tick => new BoardOrder([walker], cart.Id) { SeatIndex = 1, Tick = tick });
        Assert.True(clans.Sim.Vehicles.Orders.Boards(cart.Id));

        Assert.True(clans.Sim.Seat(cart.Id, clans.Add(clans.A, 0, 30), 0));
        clans.Sim.RunSeconds(20);

        Assert.True(cart.Riders[1].IsNone);
        Assert.False(clans.Sim.Vehicles.Orders.Boards(cart.Id));
        Assert.Equal([Others], clans.Heard(clans.B));
    }

    [Fact]
    public void AWalkerItsSeatMayOrderNoMoreTakesNoSeat()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var walker = clans.Add(clans.A, 150, 0);
        clans.Give(Clans.SeatA, tick => new BoardOrder([walker], cart.Id) { SeatIndex = 1, Tick = tick });
        Assert.True(clans.Sim.Vehicles.Orders.Boards(cart.Id));

        clans.Cold(walker).Faction = clans.B.Index;
        clans.Sim.RunSeconds(20);

        Assert.True(cart.Riders[1].IsNone);
    }

    public static TheoryData<string> Orders => new() { "move", "stop", "leave", "unstuck" };

    [Theory]
    [MemberData(nameof(Orders))]
    public void NoOrderOfAnotherClansNamingThePullerMakesItLetGoOrStop(string order)
    {
        SimCommand Make(CharacterId id, long tick) => order switch
        {
            "move" => new MoveOrder([id], new Vector3(3000, SimWorld.Ground, 0)) { Tick = tick },
            "stop" => new StopCommand([id]) { Tick = tick },
            "leave" => new LeaveVehicleOrder([id]) { Tick = tick },
            _ => new UnstuckCommand([id]) { Tick = tick },
        };

        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        clans.Give(Clans.SeatA, tick => new MoveOrder([puller], Far) { Tick = tick });
        clans.Sim.RunSeconds(3);
        Assert.Equal(Far, cart.Route.Goal);

        for (int i = 0; i < 3; i++) clans.Give(Clans.SeatB, tick => Make(puller, tick));
        clans.Sim.RunSeconds(1);

        Assert.Equal(puller, cart.Riders[0]);
        Assert.Equal(Far, cart.Route.Goal);
    }

    [Fact]
    public void ASeatsOrdersToItsOwnStillWorkAndAnEmptyListIsItsOwnSelection()
    {
        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        clans.Seat(Clans.SeatA).Selection.Add(puller);
        clans.Give(Clans.SeatA, tick => new MoveOrder([], Far) { Tick = tick });
        clans.Sim.RunSeconds(1);
        Assert.Equal(Far, cart.Route.Goal);
        clans.Give(Clans.SeatA, tick => new LeaveVehicleOrder([]) { Tick = tick });
        clans.Sim.RunSeconds(3);
        Assert.True(cart.Riders[0].IsNone);
    }

    [Fact]
    public void AnotherClanCannotOpenItsStorage()
    {
        using var clans = new Clans();
        var (cart, _) = clans.Pulled();
        var thief = clans.Add(clans.B, 2000, 0);
        string key = VehicleInventories.Key(cart.Id);

        clans.Give(Clans.SeatB, tick => new OpenContainerOrder([thief], key) { Tick = tick });
        clans.Give(Clans.SeatB, tick => new OpenContainerOrder([thief], VehicleComponents.Key(cart.Id)) { Tick = tick });

        Assert.Null(clans.Seat(Clans.SeatB).OpenContainer);
        Assert.Null(clans.Seat(Clans.SeatB).OpeningContainer);
        Assert.Equal([Others, Others], clans.Heard(clans.B));

        var own = clans.Add(clans.A, 2000, 20);
        clans.Give(Clans.SeatA, tick => new OpenContainerOrder([own], key) { Tick = tick });
        Assert.Equal(key, clans.Seat(Clans.SeatA).OpenContainer);
    }

    [Fact]
    public void AStorageOpenedBeforeItWasAnybodysIsClosedOnce()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var early = clans.Add(clans.B, 2000, 0);
        string key = VehicleInventories.Key(cart.Id);
        clans.Give(Clans.SeatB, tick => new OpenContainerOrder([early], key) { Tick = tick });
        Assert.Equal(key, clans.Seat(Clans.SeatB).OpenContainer);

        Assert.True(clans.Sim.Seat(cart.Id, clans.Add(clans.A, 0, 30), 0));
        clans.Sim.Run(1);

        Assert.Null(clans.Seat(Clans.SeatB).OpenContainer);
    }

    [Fact]
    public void TheEngineTakesItsInventoriesForTheOwners()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        int Owner() => VehicleInventories.Find(clans.Sim.World, VehicleInventories.Key(cart.Id))!.Owner;

        Assert.Equal(-1, Owner());
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, 1);
        Assert.Equal(1, Owner());
        Assert.Equal(1, VehicleComponents.Find(clans.Sim.World, VehicleComponents.Key(cart.Id))!.Owner);

        using var alone = new SimWorld();
        var own = alone.Spawn(TestVehicles.Puller);
        Assert.Equal(alone.World.Player.Faction, VehicleInventories.Find(alone.World, VehicleInventories.Key(own))!.Owner);
    }

    [Fact]
    public void AnotherClanNeitherRepairsItByOrderNorByItsEngineerJob()
    {
        using var clans = new Clans();
        var (cart, _) = clans.Pulled();
        clans.Sim.Hit(cart.Id, 100);
        float damage = cart.Damage;
        var mender = clans.Add(clans.B, 20, 0);

        clans.Give(Clans.SeatB, tick => new RepairVehicleOrder([mender], cart.Id) { Tick = tick });
        clans.Sim.InTick(_ => Meitou.Simulation.Production.PermaJobs.Give(clans.Cold(mender), TaskType.JobBuilder,
            Meitou.Simulation.Production.PermaJob.Untargeted(TaskType.JobBuilder)));
        Assert.False(clans.Sim.Vehicles.Repairs.CanRun(clans.Sim.World, Slot(clans, mender), 0).Can);
        clans.Sim.InTick(world => clans.Sim.Vehicles.Repairs.Start(world, Slot(clans, mender), 0));
        clans.Sim.RunSeconds(5);
        Assert.Equal(0, clans.Sim.Vehicles.Repairs.Count);
        Assert.Equal(damage, cart.Damage);

        var own = clans.Add(clans.A, 20, 10);
        clans.Give(Clans.SeatA, tick => new RepairVehicleOrder([own], cart.Id) { Tick = tick });
        Assert.Equal(1, clans.Sim.Vehicles.Repairs.Count);
    }

    static int Slot(Clans clans, CharacterId id)
    {
        Assert.True(clans.Sim.World.Characters.TryResolveNext(id, out int slot));
        return slot;
    }

    [Fact]
    public void ARepairUnderWayEndsWhenTheCartBecomesAnothers()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        clans.Sim.Hit(cart.Id, 100);
        var mender = clans.Add(clans.B, 20, 0);
        clans.Give(Clans.SeatB, tick => new RepairVehicleOrder([mender], cart.Id) { Tick = tick });
        Assert.Equal(1, clans.Sim.Vehicles.Repairs.Count);

        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);
        clans.Sim.Run(1);
        Assert.Equal(0, clans.Sim.Vehicles.Repairs.Count);
    }

    [Fact]
    public void APullerWhoChangesClanLetsGoAndItsSeatJobDoesNotTakeItBack()
    {
        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        clans.Give(0, tick => new SeatJobOrder([puller], cart.Id, 0) { Tick = tick });
        Assert.Single(clans.Cold(puller).Jobs);

        clans.Cold(puller).Faction = clans.B.Index;
        clans.Sim.RunSeconds(5);

        Assert.True(cart.Riders[0].IsNone);
        Assert.False(clans.Sim.Vehicles.SeatJobs.CanRun(clans.Sim.World, Slot(clans, puller), 0).Can);
    }

    [Fact]
    public void ARiderCarriedOrPutAtTheBarClaimsNothingAndALaterOneTakesNothingOverWhileItsClanIsThere()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var hurt = clans.Add(clans.B, 0, 25);
        var other = clans.Add(clans.B, 0, 30);
        clans.Sim.InTick(world =>
        {
            clans.Cold(hurt).Medical!.KnockOut(600);
            VehicleRiders.Seat(world, cart, 0, Slot(clans, hurt));
        });
        Assert.Null(cart.Owner);

        clans.Sim.InTick(world => VehicleRiders.Leave(world, cart, 0, Slot(clans, hurt), LeaveReason.Order));
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);
        clans.Add(clans.A, 60, 0);
        clans.Sim.Run(1);
        clans.Sim.InTick(world => Assert.False(VehicleRiders.Seat(world, cart, 0, Slot(clans, other))));
        Assert.Equal(("clan-0", null), (cart.Owner, cart.Holder));
    }

    [Fact]
    public void NoRouteToTheJobsGoesPastTheClan()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        clans.Sim.Hit(cart.Id, 100);
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);
        var mender = clans.Add(clans.B, 20, 0);
        var puller = clans.Add(clans.B, 0, 25);
        var jobs = clans.Sim.Vehicles.SeatJobs;

        clans.Sim.InTick(world =>
        {
            clans.Sim.Vehicles.Repairs.Order(world, [mender], cart.Id);
            Assert.Equal(0, clans.Sim.Vehicles.Repairs.Count);

            jobs.Give(world, [puller], cart.Id, 0);
            jobs.Start(world, Slot(clans, puller), 0);
            Assert.True(cart.Riders[0].IsNone);
        });
    }

    [Fact]
    public void AWalkToASeatJobEndsWhenTheCartBecomesAnothers()
    {
        var told = new RecordingListener();
        using var clans = new Clans(listener: told);
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var walker = clans.Add(clans.B, 0, 60);
        var jobs = clans.Sim.Vehicles.SeatJobs;
        clans.Sim.InTick(world =>
        {
            jobs.Give(world, [walker], cart.Id, 0);
            jobs.Start(world, Slot(clans, walker), 0);
        });
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);

        clans.Sim.RunSeconds(10);
        Assert.Equal(0, told.Count("Boarded"));   // never sat down, not even to be thrown off again
    }

    [Fact]
    public void AnotherClanCannotRecoverIt()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.A.Index);
        var tipped = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 2.6f);
        clans.Give(0, tick => new PlaceVehicle(cart.Id, cart.Position + new Vector3(0, 10, 0), tipped) { Tick = tick });
        clans.Sim.RunSeconds(5);
        Assert.True(clans.Sim.Vehicles.View(clans.Sim.World, cart.Id)!.Recoverable);
        var lies = cart.Position;

        clans.Give(Clans.SeatB, tick => new RecoverVehicle(cart.Id) { Tick = tick });
        clans.Sim.Run(2);
        Assert.True(clans.Sim.Vehicles.View(clans.Sim.World, cart.Id)!.Recoverable);
        Assert.Equal([Others], clans.Heard(clans.B));

        clans.Give(Clans.SeatA, tick => new RecoverVehicle(cart.Id) { Tick = tick });
        clans.Sim.Run(2);
        Assert.False(clans.Sim.Vehicles.View(clans.Sim.World, cart.Id)!.Recoverable);
    }

    [Fact]
    public void WhatHappensToACartIsToldToItsClan()
    {
        using var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.B.Index);
        clans.Sim.Hit(cart.Id, cart.Definition.Health * 2);

        Assert.Contains(clans.Heard(clans.B), m => m.Contains("Hand cart"));
        Assert.Empty(clans.Heard(clans.A));
    }
}
