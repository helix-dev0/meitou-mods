using System.Numerics;
using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Combat;
using Meitou.Simulation.FirstAid;
using Meitou.Simulation.Player;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// A player who leaves while a clanmate is connected: clan squads are open, so its characters stay in the world. Its cart stops and frees the
/// bar unless a clanmate drives it.
/// </summary>
public class PlayerLeavesTests
{
    /// <summary>
    /// A build against an engine without the mark tells here; in the game it is logged and the last order counts.
    /// </summary>
    [Fact]
    public void TheEngineStillMarksWhoseACharacterIs() => Assert.NotNull(VehicleLeavers.JoinedWith);

    static readonly Vector3 Far = new(0, SimWorld.Ground, 3000);

    static readonly Dictionary<string, VehicleDefinition> Quick = new(TestVehicles.All)
    {
        [TestVehicles.Puller] = TestVehicles.PullerDefinition with
        {
            Power = VehiclePower.Manual() with { ManualWatts = new(TestVehicles.StrongWatts, TestVehicles.StrongWatts) },
        },
    };

    /// <summary>
    /// A cart, clan A's two players, and a character at the bar brought by the first of them, by the second, or nobody's.
    /// </summary>
    static (Clans Clans, Vehicle Cart, CharacterId Puller, int Mate) Set(string whose)
    {
        var clans = new Clans(definitions: Quick);
        int mate = clans.AddMate();
        var (cart, puller) = clans.Pulled();
        if (whose != "nobody") clans.BroughtBy(puller, whose == "mine" ? Clans.SeatA : mate);
        return (clans, cart, puller, mate);
    }

    static void Pull(Clans clans, int seat, CharacterId puller)
    {
        clans.Give(seat, tick => new MoveOrder([puller], Far) { Tick = tick });
        clans.Sim.RunSeconds(3);
    }

    static void Leaves(Clans clans, int seat)
    {
        clans.Seat(seat).Away = true;
        clans.Sim.Run(2);
    }

    static void AssertLetGo(Clans clans, Vehicle cart, CharacterId puller)
    {
        Assert.True(cart.Riders[0].IsNone);
        Assert.Null(cart.Route.Goal);
        clans.AssertFree(puller);
        clans.Sim.RunSeconds(15);
        var (at, stood) = (cart.Position, clans.At(puller));
        clans.Sim.RunSeconds(5);
        Assert.Equal(at, cart.Position);
        Assert.Equal(stood, clans.At(puller));
    }

    [Theory]
    [InlineData("mine")]
    [InlineData("mate's")]
    [InlineData("nobody")]
    public void WhoeverGaveThePullOrderLeavingStopsTheCart(string whose)
    {
        var (clans, cart, puller, mate) = Set(whose);
        using var _ = clans;
        Pull(clans, Clans.SeatA, puller);
        Assert.NotNull(cart.Route.Goal);

        Leaves(clans, Clans.SeatA);

        AssertLetGo(clans, cart, puller);
    }

    [Fact]
    public void APullerAClanmateDrivesIsNotThrownOff()
    {
        var (clans, cart, puller, mate) = Set("mine");
        using var _ = clans;
        Pull(clans, Clans.SeatA, puller);
        Pull(clans, mate, puller);

        Leaves(clans, Clans.SeatA);
        clans.Sim.RunSeconds(1);

        Assert.Equal(puller, cart.Riders[0]);
        Assert.Equal(Far, cart.Route.Goal);
    }

    [Theory]
    [InlineData("mine", true)]
    [InlineData("mate's", false)]
    [InlineData("nobody", true)]
    public void OnceTheCartStandsThePullerGoesByWhoseItIs(string whose, bool letsGo)
    {
        var (clans, cart, puller, mate) = Set(whose);
        using var _ = clans;
        Pull(clans, Clans.SeatA, puller);
        clans.Give(Clans.SeatA, tick => new StopCommand([puller]) { Tick = tick });
        clans.Sim.RunSeconds(10);
        Assert.Null(cart.Route.Goal);
        Assert.Equal(puller, cart.Riders[0]);

        Leaves(clans, Clans.SeatA);

        Assert.Equal(letsGo ? CharacterId.None : puller, cart.Riders[0]);
    }

    [Fact]
    public void APullerNobodyOrderedGoesWithItsOwnPlayerAndNobodysStays()
    {
        var (clans, cart, puller, mate) = Set("mine");
        using var _ = clans;
        Leaves(clans, mate);
        Assert.Equal(puller, cart.Riders[0]);
        Leaves(clans, Clans.SeatA);
        Assert.True(cart.Riders[0].IsNone);

        var (others, theirs, standing, _) = Set("nobody");
        using var __ = others;
        Leaves(others, Clans.SeatA);
        Assert.Equal(standing, theirs.Riders[0]);
    }

    /// <summary>
    /// As the engine reads the mark: the owner's characters in a squad only one other member controls are that member's to drive.
    /// </summary>
    [Fact]
    public void TheOwnersLeavingDoesNotTakeAPullerItsSquadOnlyAClanmateControls()
    {
        var (clans, cart, puller, mate) = Set("mine");
        using var _ = clans;
        var roles = clans.A.Roles;
        typeof(FactionRoles).GetProperty("Owner")!.SetValue(roles, clans.Seat(Clans.SeatA).MemberKey);
        var lists = (Dictionary<int, List<string>>)typeof(FactionRoles).GetField("_squads", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(roles)!;
        lists[clans.Cold(puller).SquadId] = [clans.Seat(mate).MemberKey];

        Leaves(clans, Clans.SeatA);

        Assert.Equal(puller, cart.Riders[0]);
    }

    [Fact]
    public void APassengerStaysAboardWhenItsPlayerLeaves()
    {
        var (clans, cart, puller, mate) = Set("mate's");
        using var _ = clans;
        var passenger = clans.Add(clans.A, 20, 0);
        clans.BroughtBy(passenger, Clans.SeatA);
        Assert.True(clans.Sim.Seat(cart.Id, passenger, 1));

        Leaves(clans, Clans.SeatA);
        // The engine's rest order to the characters of a clan's last player, which finds those still in the world.
        clans.Give(Clans.SeatA, tick => new RestOrder([passenger]) { Tick = tick });
        clans.Sim.RunSeconds(3);

        Assert.Equal([puller, passenger], cart.Riders);
    }

    static readonly Dictionary<string, VehicleDefinition> Wagons = new() { [TestVehicles.Wagon] = TestVehicles.WagonDefinition };

    /// <summary>
    /// A wagon on a server with clan A's coachman on its bench and clan A's animal in the shafts, both brought by its first player; the two of
    /// them named as a save names them.
    /// </summary>
    static (Clans Clans, Vehicle Wagon, CharacterId Coachman, CharacterId Animal) Harnessed()
    {
        var clans = new Clans(definitions: Wagons);
        clans.AddMate();
        var wagon = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Wagon));
        var coachman = clans.Add(clans.A, -20, 0);
        var animal = clans.Add(clans.A, 20, 30);
        clans.Cold(animal).Fighter = new Fighter(null) { IsAnimal = true };
        clans.BroughtBy(coachman, Clans.SeatA);
        clans.BroughtBy(animal, Clans.SeatA);
        clans.Named(coachman, 1);
        clans.Named(animal, 2);
        Assert.True(clans.Sim.Seat(wagon.Id, coachman, 0));
        Assert.True(clans.Sim.Seat(wagon.Id, animal, TestVehicles.Shafts));
        clans.Sim.RunSeconds(1);
        return (clans, wagon, coachman, animal);
    }

    [Fact]
    public void AHarnessedAnimalStaysWhenItsPlayerLeaves()
    {
        var (clans, wagon, coachman, animal) = Harnessed();
        using var _ = clans;
        clans.Give(Clans.SeatA, tick => new MoveOrder([coachman], Far) { Tick = tick });
        clans.Sim.RunSeconds(3);
        Assert.NotNull(wagon.Route.Goal);

        Leaves(clans, Clans.SeatA);
        clans.Sim.RunSeconds(3);

        Assert.Equal(animal, wagon.Riders[TestVehicles.Shafts]);
        Assert.True(wagon.Watts > 0);
    }

    [Fact]
    public void AnAnimalTakenOutOfTheWorldIsHarnessedAgainOnItsReturn()
    {
        var (clans, wagon, _, animal) = Harnessed();
        using var _ = clans;
        clans.Seat(Clans.SeatA).Away = true;
        clans.Depart(animal);
        clans.Sim.Run(2);
        Assert.True(wagon.Riders[TestVehicles.Shafts].IsNone);
        Assert.Equal(clans.Cold(animal).LastingId, wagon.Reserved![TestVehicles.Shafts]);
        Assert.Equal(0, wagon.Watts);

        clans.LogOn(Clans.SeatA);
        clans.Sim.Run(2);

        Assert.Equal(animal, wagon.Riders[TestVehicles.Shafts]);
        Assert.Null(wagon.Reserved);
        Assert.True(wagon.Watts > 0);
    }

    [Fact]
    public void AfterAServersSaveAndLoadTheAnimalIsStillHitched()
    {
        byte[] save;
        var (before, _, _, _) = Harnessed();
        using (before) save = before.Sim.Save();

        // A restart: nobody is connected, so the characters are out of the world before the first tick.
        using var after = new Clans(save, definitions: Wagons);
        after.Seat(Clans.SeatA).Away = true;
        var coachman = after.Add(after.A, -20, 0);
        var animal = after.Add(after.A, 20, 30);
        after.Cold(animal).Fighter = new Fighter(null) { IsAnimal = true };
        after.Named(coachman, 1);
        after.Named(animal, 2);
        after.Depart(coachman);
        after.Depart(animal);
        after.Sim.RunSeconds(1);
        var wagon = Assert.Single(after.Sim.Vehicles.All);
        Assert.Equal(after.Cold(animal).LastingId, wagon.Reserved![TestVehicles.Shafts]);

        after.LogOn(Clans.SeatA);
        after.Sim.Run(2);

        Assert.Equal(animal, wagon.Riders[TestVehicles.Shafts]);
        Assert.Equal(coachman, wagon.Riders[0]);
        Assert.True(wagon.Watts > 0);
    }

    [Fact]
    public void WhoeverLastOrderedTheCartAnswersForNoLaterPuller()
    {
        var (clans, cart, puller, mate) = Set("mine");
        using var _ = clans;
        Pull(clans, Clans.SeatA, puller);
        clans.Give(Clans.SeatA, tick => new LeaveVehicleOrder([puller]) { Tick = tick });
        clans.Sim.RunSeconds(10);
        Assert.True(cart.Riders[0].IsNone);
        var next = clans.Add(clans.A, cart.Position.X, cart.Position.Z);
        Assert.True(clans.Sim.Seat(cart.Id, next, 0));
        clans.Sim.Run(2);

        Leaves(clans, Clans.SeatA);

        Assert.Equal(next, cart.Riders[0]);
    }
}

static class Brought
{
    /// <summary>
    /// Marks a character as the engine does one a player brought into a clan (<c>CharacterCold.JoinedWith</c>).
    /// </summary>
    public static void BroughtBy(this Clans clans, CharacterId id, int seat) =>
        typeof(CharacterCold).GetProperty("JoinedWith", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(clans.Cold(id), clans.Seat(seat).MemberKey);
}
