using System.Numerics;
using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Player;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// Players who go and come back, and what a server keeps of their carts meanwhile. A character goes as the engine takes it
/// (<c>OfflineDepartures</c>): marked as departed, then suspended for each tick, so that nothing finds it.
/// </summary>
public class LeaveTests
{
    static readonly Vector3 Far = new(0, SimWorld.Ground, 3000);

    /// <summary>
    /// The hand cart pulled strongly enough to be under way in seconds.
    /// </summary>
    static readonly Dictionary<string, VehicleDefinition> Quick = new(TestVehicles.All)
    {
        [TestVehicles.Puller] = TestVehicles.PullerDefinition with
        {
            Power = VehiclePower.Manual() with { ManualWatts = new(TestVehicles.StrongWatts, TestVehicles.StrongWatts) },
        },
    };

    [Fact]
    public void APullerWhoseClanLogsOffLetsGoAndTheCartStops()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, puller) = clans.Pulled();
        clans.Give(Clans.SeatA, tick => new MoveOrder([puller], Far) { Tick = tick });
        clans.Sim.RunSeconds(5);
        Assert.NotNull(cart.Route.Goal);
        Assert.True(Vector3.Distance(Vector3.Zero with { Y = cart.Position.Y }, cart.Position) > 100);
        var left = clans.At(puller);

        clans.LogOff(Clans.SeatA, puller);
        clans.Sim.Run(1);

        Assert.True(cart.Riders[0].IsNone);
        Assert.Null(cart.Route.Goal);
        clans.AssertFree(puller);
        var at = cart.Position;
        clans.Sim.RunSeconds(15);
        Assert.InRange(Vector3.Distance(at, cart.Position), 0, 150);
        at = cart.Position;
        clans.Sim.RunSeconds(5);
        Assert.Equal(at, cart.Position);

        clans.LogOn(Clans.SeatA);
        clans.Sim.RunSeconds(1);
        Assert.InRange(Vector3.Distance(left, clans.At(puller)), 0, 5);
        AssertWalks(clans, puller);
        Assert.Equal(at, cart.Position);
    }

    [Fact]
    public void APassengerRemovedFromTheWorldFreesItsSeat()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, puller) = clans.Pulled();
        var passenger = clans.Add(clans.A, 20, 0);
        Assert.True(clans.Sim.Seat(cart.Id, passenger, 1));

        Assert.True(clans.Sim.World.Characters.Remove(passenger));
        clans.Sim.Run(1);

        Assert.Equal([puller, CharacterId.None], cart.Riders);
        Assert.Null(cart.Reserved);
    }

    [Fact]
    public void APassengerComesBackToItsPlaceWhereverTheCartIsByThen()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, puller) = clans.Pulled();
        var passenger = clans.Add(clans.A, 20, 0);
        clans.Named(passenger, 1);
        Assert.True(clans.Sim.Seat(cart.Id, passenger, 1));

        clans.Depart(passenger);
        clans.Sim.Run(1);
        Assert.Equal([puller, CharacterId.None], cart.Riders);
        clans.AssertFree(passenger);
        var left = clans.At(passenger);
        clans.Give(Clans.SeatA, tick => new MoveOrder([puller], Far) { Tick = tick });
        clans.Sim.RunSeconds(10);
        Assert.Equal(left, clans.At(passenger));
        Assert.True(Vector3.Distance(left, cart.Position) > 100);

        clans.LogOn(Clans.SeatA);
        clans.Sim.Run(3);

        Assert.Equal([puller, passenger], cart.Riders);
        Assert.Null(cart.Reserved);
        Assert.InRange(Vector3.Distance(clans.At(passenger), cart.Position), 0, 30);
    }

    /// <summary>
    /// Clan A's car with its driver, under way to <see cref="Far"/>.
    /// </summary>
    static (Vehicle Car, CharacterId Driver) Driven(Clans clans)
    {
        var car = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Car));
        var driver = clans.Add(clans.A, -20, 0);
        Assert.True(clans.Sim.Seat(car.Id, driver, 0));
        clans.Sim.RunSeconds(1);
        return (car, driver);
    }

    [Fact]
    public void ABenchPutInWhileAPassengerIsAwayKeepsBothPlaces()
    {
        using var clans = new Clans();
        var (car, driver) = Driven(clans);
        var passenger = clans.Add(clans.A, 20, 0);
        var second = clans.Add(clans.A, 20, 10);
        clans.Named(passenger, 1);
        clans.Named(second, 2);
        Assert.True(clans.Sim.Seat(car.Id, passenger, 1));
        clans.Depart(passenger);
        clans.Sim.Run(1);
        Assert.NotNull(car.Reserved);

        // A rack that brings two seats.
        clans.Sim.Fit(car.Id, TestVehicles.RackSlot, TestVehicles.GunRack);
        clans.Sim.Run(1);
        Assert.Equal(4, car.Riders.Length);
        Assert.True(clans.Sim.Seat(car.Id, second, TestVehicles.Gunner1));
        clans.Depart(second);
        clans.Sim.Run(1);

        Assert.Equal([clans.Cold(passenger).LastingId, clans.Cold(second).LastingId], [car.Reserved![1], car.Reserved[TestVehicles.Gunner1]]);
        clans.LogOn(Clans.SeatA);
        clans.Sim.Run(3);
        Assert.Equal([driver, passenger, second, CharacterId.None], car.Riders);
    }

    [Fact]
    public void AnEngineWhoseDriverLoggedOffStops()
    {
        using var clans = new Clans();
        var (car, driver) = Driven(clans);
        Assert.True(car.EngineOn);

        clans.LogOff(Clans.SeatA, driver);
        clans.Sim.Run(1);
        Assert.True(car.Driver.IsNone);

        clans.Sim.RunSeconds(VehicleEngines.IdleLeast - 1);
        Assert.True(car.EngineOn);
        clans.Sim.RunSeconds(VehicleEngines.IdleMost - VehicleEngines.IdleLeast + 2);
        Assert.False(car.EngineOn);
    }

    [Fact]
    public void InSinglePlayerAnEngineWhoseDriverIsGoneRunsOn()
    {
        using var sim = new SimWorld();
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        var driver = sim.AddCharacter(-20, 0);
        Assert.True(sim.Seat(car.Id, driver));
        sim.RunSeconds(2);
        Assert.True(car.EngineOn);

        Assert.True(sim.World.Characters.Remove(driver));
        sim.RunSeconds(VehicleEngines.IdleMost * 2);

        Assert.True(car.Driver.IsNone);
        Assert.True(car.EngineOn);
    }

    [Fact]
    public void ARefuelRefusalIsToldToItsGiverOnly()
    {
        // A transport tank is the one tank a server's hand cart may have: it takes fuel, and B carries none.
        using var clans = new Clans(definitions: new Dictionary<string, VehicleDefinition>(Quick)
        {
            [TestVehicles.Puller] = Quick[TestVehicles.Puller] with { FuelCargoCapacity = 10 },
        });
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var theirs = clans.Add(clans.B, 20, 0);
        clans.Heard(clans.A);
        clans.Heard(clans.B);

        clans.Give(Clans.SeatB, tick => new RefuelVehicleOrder([theirs], cart.Id) { Tick = tick });

        Assert.Empty(clans.Heard(clans.A));
        Assert.Equal([VehicleRefuels.NoFuelText(cart.Definition)], clans.Heard(clans.B));
    }

    [Fact]
    public void NobodyIsToldOfAVehicleNobodyOwnsOnAServer()
    {
        using var clans = new Clans(definitions: Quick);
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        clans.Heard(clans.A);

        clans.Sim.InTick(world => clans.Sim.Vehicles.Owners.Tell(world, cart, "broke"));
        Assert.Empty(clans.Heard(clans.A));
        Assert.Empty(clans.Heard(clans.B));

        clans.Sim.InTick(world => clans.Sim.Vehicles.SetOwner(world, cart.Id, clans.B.Index));
        clans.Sim.InTick(world => clans.Sim.Vehicles.Owners.Tell(world, cart, "broke"));
        Assert.Empty(clans.Heard(clans.A));
        Assert.Equal(["broke"], clans.Heard(clans.B));
    }

    [Fact]
    public void APullersPlaceIsNotKept()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, puller) = clans.Pulled();
        clans.Named(puller, 1);

        clans.LogOff(Clans.SeatA, puller);
        clans.Sim.Run(1);
        clans.LogOn(Clans.SeatA);
        clans.Sim.RunSeconds(1);

        Assert.Null(cart.Reserved);
        Assert.True(cart.Riders[0].IsNone);
    }

    [Fact]
    public void AKeptPlaceIsSavedAndTheRestartGivesItBackButNoBarAndNoGoal()
    {
        using var before = new Clans(definitions: Quick);
        var (cart, puller) = before.Pulled();
        var passenger = before.Add(before.A, 20, 0);
        before.Named(puller, 1);
        before.Named(passenger, 2);
        Assert.True(before.Sim.Seat(cart.Id, passenger, 1));
        before.Give(Clans.SeatA, tick => new MoveOrder([puller], Far) { Tick = tick });
        before.Sim.RunSeconds(5);
        Assert.NotNull(cart.Route.Goal);
        byte[] moving = before.Sim.Save();

        // A restart: nobody is connected, so everybody's characters are out of the world before the first tick.
        using var after = Restarted(moving, out var theirPuller, out var theirPassenger);
        var loaded = Assert.Single(after.Sim.Vehicles.All);
        after.Sim.Run(1);
        Assert.Equal([CharacterId.None, CharacterId.None], loaded.Riders);
        after.Sim.RunSeconds(20);
        Assert.Null(loaded.Route.Goal);
        var at = loaded.Position;
        after.Sim.RunSeconds(5);
        Assert.Equal(at, loaded.Position);

        // Saved while the passenger is still away, and loaded once more: the place is kept yet.
        using var again = Restarted(after.Sim.Save(), out var lastPuller, out var lastPassenger);
        var cartAgain = Assert.Single(again.Sim.Vehicles.All);
        again.Sim.RunSeconds(1);
        Assert.Equal(before.Cold(passenger).LastingId, cartAgain.Reserved![1]);

        again.LogOn(Clans.SeatA);
        again.Sim.Run(1);
        Assert.Equal([CharacterId.None, lastPassenger], cartAgain.Riders);
        again.AssertFree(lastPuller);
    }

    /// <summary>
    /// A server started from <paramref name="save"/> with the same two characters, out of the world as the load leaves them.
    /// </summary>
    static Clans Restarted(byte[] save, out CharacterId puller, out CharacterId passenger)
    {
        var clans = new Clans(save, definitions: Quick);
        clans.Seat(Clans.SeatA).Away = true;
        puller = clans.Add(clans.A, 0, 30);
        passenger = clans.Add(clans.A, 20, 0);
        clans.Named(puller, 1);
        clans.Named(passenger, 2);
        clans.Depart(puller);
        clans.Depart(passenger);
        return clans;
    }

    [Fact]
    public void AKeptPlaceIsGivenUpToWhoeverTakesItAndWithADestroyedCart()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, _) = clans.Pulled();
        var gone = clans.Add(clans.A, 20, 0);
        var other = clans.Add(clans.A, 20, 10);
        clans.Named(gone, 1);
        Assert.True(clans.Sim.Seat(cart.Id, gone, 1));
        clans.Depart(gone);
        clans.Sim.Run(1);
        var hash = clans.Sim.Hash();
        var whose = cart.Reserved![1];
        cart.Reserved[1] = new LastingId(99);
        Assert.NotEqual(hash, clans.Sim.Hash());
        cart.Reserved[1] = whose;
        Assert.Equal(hash, clans.Sim.Hash());

        Assert.True(clans.Sim.Seat(cart.Id, other, 1));
        clans.Sim.Run(1);
        Assert.Null(cart.Reserved);
        clans.LogOn(Clans.SeatA);
        clans.Sim.Run(1);
        Assert.Equal(other, cart.Riders[1]);
        clans.AssertFree(gone);

        clans.Depart(other);
        clans.Sim.Run(1);
        Assert.NotNull(cart.Reserved);
        clans.Sim.Hit(cart.Id, cart.Definition.Health * 2);
        clans.Sim.Run(1);
        Assert.Null(cart.Reserved);
    }

    [Fact]
    public void ADeadPassengerIsNotKeptAPlace()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, _) = clans.Pulled();
        var passenger = clans.Add(clans.A, 20, 0);
        clans.Named(passenger, 1);
        Assert.True(clans.Sim.Seat(cart.Id, passenger, 1));

        // Dead by the time it is found to be gone.
        clans.Cold(passenger).Medical!.Kill();
        clans.Depart(passenger);
        clans.Sim.Run(1);

        Assert.True(cart.Riders[1].IsNone);
        Assert.Null(cart.Reserved);
    }

    [Fact]
    public void APassengerWhoComesBackInAnotherClanIsLeftWhereItIs()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, _) = clans.Pulled();
        var passenger = clans.Add(clans.A, 20, 0);
        clans.Named(passenger, 1);
        Assert.True(clans.Sim.Seat(cart.Id, passenger, 1));
        clans.Depart(passenger);
        clans.Sim.Run(1);
        var left = clans.At(passenger);
        clans.Cold(passenger).Faction = clans.B.Index;

        clans.LogOn(Clans.SeatA);
        clans.Sim.Run(3);

        Assert.True(cart.Riders[1].IsNone);
        Assert.Null(cart.Reserved);
        Assert.Equal(left, clans.At(passenger));
    }

    [Fact]
    public void ACartInItsOutpostTakesNoDamageWhileItsClanIsOfflineSaveByACommand()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, puller) = clans.Pulled();
        clans.Outpost(clans.A, cart.Position);
        float full = cart.Definition.Health;
        Strike(clans.Sim, cart, 10);
        Assert.Equal(10, cart.Damage);

        clans.LogOff(Clans.SeatA, puller);
        clans.Sim.Run(1);
        Strike(clans.Sim, cart, full * 2);
        Assert.Equal(10, cart.Damage);
        clans.Sim.Send(tick => new DamageVehicle(cart.Id, 5) { Tick = tick });
        clans.Sim.Run(1);
        Assert.Equal(15, cart.Damage);

        // Anybody's cart is nobody's to shield.
        var unowned = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller, x: 300));
        Strike(clans.Sim, unowned, 10);
        Assert.Equal(10, unowned.Damage);

        clans.LogOn(Clans.SeatA);
        Strike(clans.Sim, cart, 5);
        Assert.Equal(20, cart.Damage);
    }

    [Fact]
    public void ARestartedServerShieldsAnOwnedCartInItsOutpostUntilItsClanJoins()
    {
        using var before = new Clans(definitions: Quick);
        before.Pulled();
        byte[] save = before.Sim.Save();

        // Seats are not saved: a server just started has none of the clan's at all.
        using var after = new SimWorld(server: new ServerScaling(), definitions: Quick, save: save);
        Clans.Ids(after.Vehicles);
        after.World.Players.Factions[0].Index = 0;   // the clan, as a server loads it: the first, with no seat
        var cart = Assert.Single(after.Vehicles.All);
        Assert.Equal("clan-0", cart.Owner);
        Assert.DoesNotContain(after.World.Players.Seats, seat => seat.Id > 0);
        // The test's save holds the framework's state alone: the outpost a real save brings back is founded again.
        after.InTick(world => world.Buildings.AddTown(cart.Position, 0));
        Strike(after, cart, 10);
        Assert.Equal(0, cart.Damage);
    }

    [Fact]
    public void ACartWhosePackIsMissingKeepsItsCargoAndComesBackWithIt()
    {
        using var before = new Clans(definitions: Quick);
        var (cart, puller) = before.Pulled();
        before.Named(puller, 1);
        Assert.True(cart.Inventories[0].Add(new Meitou.Simulation.Items.ItemInstance { Record = "test-ammo", Width = 1, Height = 1 }));
        before.Sim.Run(1);
        var at = cart.Position;
        byte[] save = before.Sim.Save();
        var others = TestVehicles.Without(TestVehicles.Puller);

        using var without = new SimWorld(definitions: others, save: save);
        Assert.Empty(without.Vehicles.All);
        without.Run(1);
        var hash = without.Hash();
        byte[] again = without.Save();
        Assert.Contains("\"Format\":1", Json(again));
        using var stillWithout = new SimWorld(definitions: others, save: again);
        stillWithout.Run(1);
        Assert.Equal(hash, stillWithout.Hash());

        // The same world with nothing kept is another.
        using var empty = new SimWorld(definitions: others);
        empty.Run(1);
        Assert.NotEqual(empty.Hash(), hash);

        // The cargo is as it was saved, to the letter (the test world has no game data to make items from).
        Assert.Contains("test-ammo", ItemsOf(save));
        Assert.Equal(ItemsOf(save), ItemsOf(stillWithout.Save()));

        using var back = new Clans(stillWithout.Save(), definitions: Quick);
        var walker = back.Add(back.A, 500, 0);
        back.Named(walker, 1);
        var loaded = Assert.Single(back.Sim.Vehicles.All);
        back.Sim.Run(1);
        Assert.Equal("clan-0", loaded.Owner);
        Assert.InRange(Vector3.Distance(at, loaded.Position), 0, 5);
        // Who pulled it has been elsewhere since: it is not fetched back to the bar.
        Assert.True(loaded.Riders[0].IsNone);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void ARecoveryToAPointThatIsNoNumberDoesNothing(float x)
    {
        using var sim = new SimWorld(server: new ServerScaling());
        var cart = sim.Spawn(TestVehicles.Puller);
        sim.Run(1);
        var at = sim.Get(cart).Position;

        sim.Send(tick => new RecoverVehicle(cart) { At = new Vector3(x, SimWorld.Ground, 0), Tick = tick });
        sim.Run(1);

        Assert.InRange(Vector3.Distance(at, sim.Get(cart).Position), 0, 1);
    }

    [Fact]
    public void APullerWhoIsKnockedOutLetsGoAndAPassengerStays()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, puller) = clans.Pulled();
        var passenger = clans.Add(clans.A, 20, 0);
        Assert.True(clans.Sim.Seat(cart.Id, passenger, 1));

        clans.Sim.InTick(_ =>
        {
            clans.Cold(puller).Medical!.KnockOut(600);
            clans.Cold(passenger).Medical!.KnockOut(600);
        });
        clans.Sim.Run(3);

        Assert.Equal([CharacterId.None, passenger], cart.Riders);
        clans.AssertFree(puller);
        Assert.Null(cart.Reserved);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void OneWhoIsCarriedOffTheCartIsReleasedAndKeptNoPlace(int seat)
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, rider) = clans.Pulled();
        if (seat == 1)
        {
            rider = clans.Add(clans.A, 20, 0);
            Assert.True(clans.Sim.Seat(cart.Id, rider, seat));
        }

        var carrier = clans.Add(clans.A, 12, -3);
        clans.Sim.InTick(_ => (clans.Cold(carrier).Carrying, clans.Cold(rider).CarriedBy) = (rider, carrier));
        clans.Sim.Run(2);

        Assert.True(cart.Riders[seat].IsNone);
        clans.AssertFree(rider);
        Assert.Null(cart.Reserved);
    }

    [Fact]
    public void AServerReleasesACharacterHeldByASeatThatHasItNoLonger()
    {
        using var clans = new Clans(definitions: Quick);
        var (cart, _) = clans.Pulled();
        var stray = clans.Add(clans.A, 200, 0);
        clans.Sim.InTick(_ =>
        {
            var cold = clans.Cold(stray);
            cold.SetMod(new VehicleSeat(cart.Id, 1));
            cold.ModHold = new Meitou.Simulation.Carriers.CharacterHold(cart.Id.Carrier);
        });

        clans.Sim.RunSeconds(1.5f);

        clans.AssertFree(stray);
    }

    [Fact]
    public void TheOwnerSurvivesASaveAndASaveWithoutOneIsWrittenAsBefore()
    {
        using var clans = new Clans(definitions: Quick);
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        var unowned = Json(clans.Sim.Save());
        Assert.DoesNotContain("\"Owner\"", unowned);
        Assert.DoesNotContain("\"Format\"", unowned);

        clans.Sim.Vehicles.SetOwner(clans.Sim.World, cart.Id, clans.B.Index);
        var save = clans.Sim.Save();
        Assert.Contains("\"Format\":1", Json(save));

        using var after = new Clans(save, definitions: Quick);
        var loaded = Assert.Single(after.Sim.Vehicles.All);
        Assert.Equal("clan-1", loaded.Owner);
        Assert.Equal(1, after.Sim.Vehicles.View(after.Sim.World, loaded.Id)!.Owner);
    }

    [Fact]
    public void ASaveFromBeforeTheOwnersLoadsAsNobodys()
    {
        var old = System.Text.Encoding.UTF8.GetBytes(
            "{\"Notice\":0,\"Vehicles\":[{\"Definition\":\"test-hand-puller\",\"Pose\":[0,1010,0,0,0,0,1],\"Riders\":[\"0\",\"0\"],\"RampDown\":false,\"Damage\":3}]}");

        using var sim = new SimWorld(save: old);

        var cart = Assert.Single(sim.Vehicles.All);
        Assert.Null(cart.Owner);
        Assert.Equal(3, cart.Damage);
    }

    /// <summary>
    /// A blow of the world's, not an administrator's command.
    /// </summary>
    static void Strike(SimWorld sim, Vehicle v, float damage) => sim.InTick(world => sim.Vehicles.Hurt(world, v, damage));

    static string ItemsOf(byte[] save) => Assert.Single(VehicleSave.Read(new MemoryStream(save)).Vehicles).Items!;

    static string Json(byte[] save) => System.Text.Encoding.UTF8.GetString(save);

    static void AssertWalks(Clans clans, CharacterId id)
    {
        clans.AssertFree(id);
        var from = clans.At(id);
        clans.Give(Clans.SeatA, tick => new MoveOrder([id], from + new Vector3(300, 0, 0)) { Tick = tick });
        clans.Sim.RunSeconds(3);
        Assert.True(Vector3.Distance(from, clans.At(id)) > 50, $"it did not walk: {from} to {clans.At(id)}");
    }
}

/// <summary>
/// A player of <see cref="Clans"/> going and coming back, as the replication hub and the engine's departures do it.
/// </summary>
static class Leaving
{
    public static void LogOff(this Clans clans, int seat, params CharacterId[] theirs)
    {
        clans.Seat(seat).Away = true;
        foreach (var id in theirs) clans.Depart(id);
    }

    public static void Depart(this Clans clans, CharacterId id)
    {
        var departures = Of(clans.Sim.World);
        departures.GetType().GetMethod("Depart", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(departures, [clans.Sim.World, id, clans.Cold(id)]);
    }

    public static void LogOn(this Clans clans, int seat)
    {
        clans.Seat(seat).Away = false;
        var departures = Of(clans.Sim.World);
        departures.GetType().GetMethod("Return", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(departures, [clans.Sim.World]);
    }

    /// <summary>
    /// Gives a character the lasting id a save names it by, the same in every world it is made in.
    /// </summary>
    public static void Named(this Clans clans, CharacterId id, ulong name)
    {
        var lasting = new LastingId(name);
        typeof(CharacterCold).GetProperty("LastingId")!.SetValue(clans.Cold(id), lasting);
        typeof(CharacterTable).GetMethod("IndexLasting", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(clans.Sim.World.Characters, [lasting, id]);
    }

    static object Of(World world) => typeof(World).GetProperty("Departures", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(world)!;

    /// <summary>
    /// Nothing of a seat is left on the character.
    /// </summary>
    public static void AssertFree(this Clans clans, CharacterId id)
    {
        var cold = clans.Cold(id);
        Assert.Null(cold.Riding);
        Assert.Null(cold.ModHold);
        Assert.Null(cold.ModClip);
    }
}
