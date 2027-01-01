using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// Which vehicles a server runs (<see cref="VehicleSupport"/>): what runs over the ground or is moved by hand, with no legs, hull, wings, deck,
/// ramps or guns of the framework's.
/// </summary>
public class SupportTests
{
    static readonly string[] Supported =
        [TestVehicles.Cart, TestVehicles.Puller, TestVehicles.Runner, TestVehicles.Car, TestVehicles.Crawler, TestVehicles.Bike];
    const string Unsupported = "Heli doesn't work in multiplayer yet.";

    [Fact]
    public void EveryTestVehicleIsOfOneKind()
    {
        foreach (var (id, d) in TestVehicles.All) Assert.True(VehicleSupport.OnServer(d) == Supported.Contains(id), id);
    }

    [Fact]
    public void AWagonAnAnimalDrawsAndAHoveringOneWork()
    {
        Assert.True(VehicleSupport.OnServer(TestVehicles.WagonDefinition));
        Assert.True(VehicleSupport.OnServer(TestVehicles.SpeederDefinition));
    }

    [Fact]
    public void EachThingItMustNotHaveRulesItOut()
    {
        var car = TestVehicles.CarDefinition.Stocked;
        Assert.True(VehicleSupport.OnServer(car));
        VehicleDefinition[] others =
        [
            car with { Medium = VehicleMedium.Water }, car with { Hull = TestVehicles.BoatDefinition.Hull },
            car with { Flight = TestVehicles.HeliDefinition.Flight }, car with { Walker = TestVehicles.WalkerDefinition.Walker },
            car with { Deck = TestVehicles.AirshipDefinition.Deck }, car with { Ramp = TestVehicles.AirshipDefinition.Ramp },
        ];
        Assert.All(others, d => Assert.False(VehicleSupport.OnServer(d)));
    }

    [Fact]
    public void AMountTakesTheGamesTurretsAndNoGun()
    {
        var car = TestVehicles.CarDefinition.Stocked.With(TestVehicles.RackSlot, TestVehicles.GunRack);
        // An empty mount is fine.
        Assert.True(VehicleSupport.OnServer(car));
        Assert.True(VehicleSupport.OnServer(car.With(TestVehicles.GunSlot1, TestVehicles.Crossbow).With(TestVehicles.GunSlot2, TestVehicles.Harpoon)));
        Assert.False(VehicleSupport.OnServer(car.With(TestVehicles.GunSlot1, TestVehicles.Rifle)));
        Assert.False(VehicleSupport.OnServer(car.With(TestVehicles.GunSlot1, TestVehicles.Crossbow).With(TestVehicles.GunSlot2, TestVehicles.Rifle)));
    }

    [Fact]
    public void AServerMakesOnlyWhatItRunsAndSaysWhyNot()
    {
        using var clans = new Clans();
        var (sim, world) = (clans.Sim, clans.Sim.World);
        foreach (var (id, _) in TestVehicles.All)
            Assert.Equal(!Supported.Contains(id), sim.Vehicles.Spawn(world, id, new Vector3(0, SimWorld.Ground, 0), 0).IsNone);

        int count = sim.Vehicles.Count;
        clans.Give(Clans.SeatB, tick => new SpawnVehicle(TestVehicles.Heli, new Vector3(500, SimWorld.Ground, 0), 0) { Tick = tick });
        Assert.Equal(count, sim.Vehicles.Count);
        Assert.Equal([Unsupported], clans.Heard(clans.B));
        Assert.Empty(clans.Heard(clans.A));
    }

    [Fact]
    public void ASinglePlayersWorldMakesThemAll()
    {
        using var sim = new SimWorld(lakeBed: -100);
        Assert.False(sim.Vehicles.Spawn(sim.World, TestVehicles.Car, new Vector3(0, SimWorld.Ground, 0), 0).IsNone);
        Assert.False(sim.Vehicles.Spawn(sim.World, TestVehicles.Bike, new Vector3(100, SimWorld.Ground, 0), 0).IsNone);
    }

    /// <summary>
    /// A server's world loaded from a single player's: a helicopter, which no server runs, with its driver, and a cart.
    /// </summary>
    static (Clans Server, Vehicle Car, CharacterId Driver) Loaded()
    {
        byte[] save;
        using (var alone = new SimWorld())
        {
            alone.Spawn(TestVehicles.Heli);
            alone.Spawn(TestVehicles.Puller, x: 300);
            save = alone.Save();
        }

        var clans = new Clans(save);
        var car = clans.Sim.Get(new VehicleId(1));
        var driver = clans.Add(clans.A, 20, 0);
        return (clans, car, driver);
    }

    [Fact]
    public void WhatASaveBroughtIsKeptButNotSent()
    {
        var (clans, car, _) = Loaded();
        using var _ = clans;
        clans.Sim.Run(1);

        Assert.Equal(2, clans.Sim.Vehicles.Count);
        var views = Assert.IsType<VehicleViews>(clans.Sim.Vehicles.Publish(clans.Sim.World));
        Assert.Equal([TestVehicles.Puller], views.All.Select(v => v.Definition.Id));
        var motions = Assert.IsType<VehicleMotions>(new VehicleMotionSource().Publish(clans.Sim.World));
        Assert.Equal([views.All[0].Id], motions.All.Select(m => m.Id));
        Assert.DoesNotContain(car.Id, Wires.Joined(clans.Sim).Vehicles.Select(v => v.Id));

        // The save of the server still holds it.
        using var alone = new SimWorld(save: clans.Sim.Save());
        Assert.Equal(2, alone.Vehicles.Count);
    }

    [Fact]
    public void NobodyUsesWhatASaveBrought()
    {
        var (clans, car, driver) = Loaded();
        using var _ = clans;

        clans.Give(Clans.SeatA, tick => new BoardOrder([driver], car.Id) { Tick = tick });
        clans.Give(Clans.SeatA, tick => new OpenContainerOrder([driver], VehicleComponents.Key(car.Id)) { Tick = tick });
        clans.Give(0, tick => new RecoverVehicle(car.Id) { Tick = tick });
        clans.Sim.RunSeconds(5);
        Assert.All(car.Riders, r => Assert.True(r.IsNone));
        Assert.Null(clans.Seat(Clans.SeatA).OpeningContainer);
        Assert.Equal([Unsupported, Unsupported, Unsupported], clans.Heard(clans.A));   // the server's own seat plays the first clan

        // Seated by another mod, it is out on the next tick.
        Assert.True(clans.Sim.Seat(car.Id, driver, 0));
        clans.Sim.Run(1);
        Assert.True(car.Riders[0].IsNone);
    }

    [Fact]
    public void ASeatJobOnWhatDoesNotWorkIsNotRun()
    {
        var (clans, car, driver) = Loaded();
        using var _ = clans;
        clans.Sim.InTick(world => clans.Sim.Vehicles.SeatJobs.Give(world, [driver], car.Id, 0));
        Assert.True(clans.Sim.World.Characters.TryResolveNext(driver, out int slot));
        Assert.Single(clans.Cold(driver).Jobs);
        Assert.False(clans.Sim.Vehicles.SeatJobs.CanRun(clans.Sim.World, slot, 0).Can);
    }
}
