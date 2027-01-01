using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;
using Xunit;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// A motor vehicle across the wire: the definition a joined player's game makes of the server's parts, what of it changes which extra, and how
/// many bytes that takes.
/// </summary>
public class GaugesTests(ITestOutputHelper output)
{
    static readonly IReadOnlyDictionary<string, VehicleDefinition> Definitions = TestVehicles.All.Values
        .Concat([FuelTests.FuelCarDefinition, TestVehicles.PoweredDefinition]).ToDictionary(d => d.Id);

    static SimWorld World(ServerScaling? server = null, bool combat = false) =>
        new(definitions: Definitions, components: [FuelTests.Thirsty, FuelTests.Tank], server: server, combat: combat);

    static byte[] Roster(SimWorld sim) => Wires.Bytes(new RosterCodec(Definitions, TestVehicles.Components), Wires.Of(sim).Views);

    static byte[] Motions(SimWorld sim) => Wires.Bytes(Wires.Motions, Wires.Of(sim).Motions);

    static byte[] Gauges(SimWorld sim) => Wires.Bytes(Wires.Gauges, sim.Vehicles.Gauges());

    static (SimWorld Sim, Vehicle Car, CharacterId Driver) Driving(SimWorld sim, VehicleId car)
    {
        var driver = sim.AddCharacter(-20, 0, player: true);
        Assert.True(sim.Seat(car, driver));
        sim.RunSeconds(1);
        sim.Send(tick => new MoveOrder([driver], new Vector3(0, SimWorld.Ground, 2000)) { Tick = tick });
        sim.RunClick();
        sim.RunSeconds(4);
        Assert.True(sim.Get(car).Speed > 20, $"the car is meant to be under way, at {sim.Get(car).Speed}");
        return (sim, sim.Get(car), driver);
    }

    [Fact]
    public void TheClientBuildsTheDefinitionWithTheServersParts()
    {
        using var sim = World();
        var car = sim.Spawn(TestVehicles.Powered);
        sim.Fit(car, TestVehicles.EngineSlot, TestVehicles.StrongEngine);
        sim.Fit(car, TestVehicles.WheelSlot, TestVehicles.BigWheels);
        sim.Fit(car, TestVehicles.RackSlot, TestVehicles.GunRack);
        sim.Fit(car, TestVehicles.GunSlot1, TestVehicles.Harpoon);
        sim.RunSeconds(1);
        var there = Assert.Single(Wires.Joined(sim, Definitions).Vehicles);
        var here = sim.Get(car).Definition;

        Assert.Equal(here.Power, there.Definition.Power);
        Assert.Equal(here.Wheels, there.Definition.Wheels);
        Assert.Equal(here.Seats.Count, there.Definition.Seats.Count);
        Assert.Equal(here.Seats.Count, there.Riders.Length);
        Assert.Equal(here.Stations.Count, there.Stations.Length);
        Assert.Equal(here.FuelSlots, there.Definition.FuelSlots);
        Assert.Equal(here.Installed.Keys.Order(), there.Definition.Installed.Keys.Order());
        for (int i = 0; i < here.Stations.Count; i++) Assert.Equal(here.Stations[i].Weapons.Count, there.Stations[i].Weapons.Length);
    }

    [Fact]
    public void TheSamePartsGiveTheSameDefinitionObjectAndOtherPartsAnother()
    {
        using var sim = World();
        var car = sim.Spawn(TestVehicles.Powered);
        var codec = new RosterCodec(Definitions, TestVehicles.Components);
        VehicleDefinition Read() => Wires.Read(codec, Wires.Bytes(codec, Wires.Of(sim).Views)).All[0].Definition;

        var first = Read();
        Assert.Same(first, Read());
        sim.Fit(car, TestVehicles.EngineSlot, TestVehicles.StrongEngine);
        var second = Read();
        Assert.NotSame(first, second);
        Assert.Same(second, Read());
    }

    [Fact]
    public void AnUnknownPartLeavesItsSlotEmpty()
    {
        using var sim = World();
        var car = sim.Spawn(TestVehicles.Powered);
        sim.Fit(car, TestVehicles.RackSlot, TestVehicles.Rack);
        sim.RunSeconds(1);
        // A game without the mod the rack is of.
        var codec = new RosterCodec(Definitions, TestVehicles.Components.Where(c => c.Key != TestVehicles.Rack.Id).ToDictionary());
        var read = Wires.Read(codec, Wires.Bytes(codec, Wires.Of(sim).Views)).All[0];
        Assert.False(read.Definition.Installed.ContainsKey(TestVehicles.RackSlot));
        Assert.True(read.Definition.Installed.ContainsKey(TestVehicles.EngineSlot));
    }

    [Fact]
    public void APartThatThrowsGivesTheStockedVehicle()
    {
        using var sim = World();
        var car = sim.Spawn(TestVehicles.Powered);
        sim.Fit(car, TestVehicles.RackSlot, TestVehicles.Rack);
        sim.RunSeconds(1);
        var broken = TestVehicles.Rack with { Apply = _ => throw new InvalidOperationException("no such wheel") };
        var codec = new RosterCodec(Definitions, TestVehicles.Components.Values.Select(c => c.Id == broken.Id ? broken : c).ToDictionary(c => c.Id));
        var read = Wires.Read(codec, Wires.Bytes(codec, Wires.Of(sim).Views)).All[0];
        Assert.False(read.Definition.Installed.ContainsKey(TestVehicles.RackSlot));
        Assert.Equal(TestVehicles.PoweredDefinition.Stocked.Installed.Keys.Order(), read.Definition.Installed.Keys.Order());
    }

    [Fact]
    public void TheSwitchesComeAcross()
    {
        using var sim = World();
        var car = sim.Spawn(TestVehicles.Powered);
        sim.Fit(car, TestVehicles.RackSlot, TestVehicles.GunRack);
        sim.Fit(car, TestVehicles.GunSlot1, TestVehicles.Rifle);
        sim.RunSeconds(1);
        string station = sim.Get(car).Definition.Stations[0].Id;
        sim.Send(tick => new SetWeaponSwitch(car, station, 0, WeaponSwitch.Armed, false) { Tick = tick });
        sim.Send(tick => new SetSpeedLimit(car, SpeedLimit.Half) { Tick = tick });
        sim.Send(tick => new SetCombatStance(car, CombatStance.Off) { Tick = tick });
        sim.Send(tick => new VehicleLightsOrder(car, true) { Tick = tick });
        sim.RunSeconds(1);

        var there = Assert.Single(Wires.Joined(sim, Definitions).Vehicles);
        Assert.Equal((SpeedLimit.Half, CombatStance.Off, true), (there.SpeedLimit, there.CombatStance, there.LightsOff));
        var weapon = Assert.Single(there.Stations[0].Weapons);
        Assert.Equal((false, true, WeaponStatus.Disarmed), (weapon.Armed, weapon.AtWill, weapon.Status));
    }

    [Fact]
    public void AMotorVehicleUnderWayIsJoinedWithItsEngineFuelAndFigures()
    {
        using var sim = World();
        var (_, car, driver) = Driving(sim, sim.Spawn(FuelTests.FuelCar));
        var here = Assert.Single(Assert.IsType<VehicleViews>(sim.Vehicles.Publish(sim.World)).All);
        var there = Assert.Single(Wires.Joined(sim, Definitions).Vehicles);

        Assert.True(there.EngineOn);
        Assert.Equal(2, there.EngineAge);
        Assert.Equal(here.Throttle, there.Throttle, 0.006f);
        Assert.Equal(here.Health, there.Health, 4);
        Assert.Equal(here.Load, there.Load, 0.51f);
        Assert.Equal(here.Fuel, there.Fuel, 0.051f);
        Assert.Equal(here.FuelRate, there.FuelRate, 0.051f);
        Assert.Equal(here.EngineLoad, there.EngineLoad, 0.0051f);
        Assert.Equal(here.Tanks.Length, there.Tanks.Length);
        for (int i = 0; i < here.Tanks.Length; i++)
        {
            Assert.Equal((here.Tanks[i].Slot, here.Tanks[i].Capacity, here.Tanks[i].Tap), (there.Tanks[i].Slot, there.Tanks[i].Capacity, there.Tanks[i].Tap));
            Assert.Equal(here.Tanks[i].Litres, there.Tanks[i].Litres, 0.051f);
        }

        Assert.Equal((here.Night, here.Dry, here.Refuelable, here.HornTick), (there.Night, there.Dry, there.Refuelable, there.HornTick));
        Assert.Equal(here.Daylight, there.Daylight, 1 / 32f);
        Assert.Equal(here.Course is null, there.Course is null);
        Assert.Equal(here.Steer, there.Steer, 0.001f);
        Assert.Equal(driver, there.Riders[0]);
    }

    [Fact]
    public void ATurretsGunnerAimAndStateComeAcross()
    {
        using var sim = World(combat: true);
        var car = sim.Spawn(TestVehicles.Powered);
        sim.Fit(car, TestVehicles.RackSlot, TestVehicles.GunRack);
        sim.Fit(car, TestVehicles.GunSlot1, TestVehicles.Rifle);
        var gunner = sim.AddCharacter(-20, 0, player: true);
        Assert.True(sim.Seat(car, gunner, TestVehicles.Gunner1));
        var enemy = sim.AddCharacter(0, 300);
        sim.Send(tick => new Meitou.Simulation.Combat.AttackOrder([gunner], enemy) { Tick = tick, Picked = true });
        sim.RunSeconds(3);
        var here = Assert.Single(Assert.IsType<VehicleViews>(sim.Vehicles.Publish(sim.World)).All).Stations[0];
        var there = Assert.Single(Wires.Joined(sim, Definitions).Vehicles).Stations[0];

        Assert.Equal(gunner, there.Operator);
        Assert.Equal((here.Worked, here.Unpowered, here.Aiming, here.Bears, here.Target), (there.Worked, there.Unpowered, there.Aiming, there.Bears, there.Target));
        Assert.Equal(enemy, there.Target);
        Assert.Equal(here.Weapons, there.Weapons);
        Assert.Equal(here.Angles.Length, there.Angles.Length);
        for (int a = 0; a < here.Angles.Length; a++) Assert.Equal(0, MathF.IEEERemainder(here.Angles[a] - there.Angles[a], MathF.Tau), 0.0001f);
        Assert.Equal((here.Fired.Length, here.Weapons.Length, here.Weapons.Length), (there.Fired.Length, there.Shots.Length, there.Looks.Length));
    }

    [Fact]
    public void DrivingAndBurningFuelChangesNoRosterByte()
    {
        using var sim = World();
        var (_, car, _) = Driving(sim, sim.Spawn(FuelTests.FuelCar));
        var roster = Roster(sim);
        var motions = Motions(sim);
        var gauges = Gauges(sim);
        float fuel = FuelTests.InTanks(car);
        sim.RunSeconds(3);
        Assert.True(FuelTests.InTanks(car) < fuel);
        Assert.Equal(roster, Roster(sim));
        Assert.NotEqual(motions, Motions(sim));
        Assert.NotEqual(gauges, Gauges(sim));
    }

    [Fact]
    public void ABlowChangesNoRosterByteUnlessItBreaks()
    {
        using var sim = World();
        var car = sim.Spawn(FuelTests.FuelCar);
        sim.RunSeconds(1);
        var roster = Roster(sim);
        var gauges = Gauges(sim);
        sim.Hit(car, 5);
        sim.Run(1);
        Assert.Equal(roster, Roster(sim));
        Assert.NotEqual(gauges, Gauges(sim));
        sim.Hit(car, 5000);
        sim.Run(1);
        Assert.NotEqual(roster, Roster(sim));
    }

    [Fact]
    public void AParkedCarAddsNoBytes()
    {
        using var sim = World(new ServerScaling());
        sim.Spawn(FuelTests.FuelCar);
        sim.RunSeconds(10);
        var before = (Roster(sim), Motions(sim), Gauges(sim));
        sim.RunSeconds(3);
        Assert.Equal(before.Item1, Roster(sim));
        Assert.Equal(before.Item2, Motions(sim));
        Assert.Equal(before.Item3, Gauges(sim));
    }

    [Fact]
    public void GaugesChangeAtMostOnceASecond()
    {
        using var sim = World(new ServerScaling());
        var source = new VehicleGaugeSource();
        var car = sim.Spawn(FuelTests.FuelCar);
        sim.Run(1);
        var first = source.Publish(sim.World);
        Assert.IsType<VehicleGauges>(first);
        // A blow shows with the next second's.
        sim.Hit(car, 5);
        sim.Run(10);
        Assert.Same(first, source.Publish(sim.World));
        sim.Run(25);
        var second = Assert.IsType<VehicleGauges>(source.Publish(sim.World));
        Assert.NotSame(first, second);
        Assert.True(second.All[0].Health < 1);
    }

    [Fact]
    public void ARefitOrANewVehicleChangesThemAtOnce()
    {
        using var sim = World(new ServerScaling());
        var source = new VehicleGaugeSource();
        var car = sim.Spawn(TestVehicles.Car);
        sim.Run(1);
        var first = source.Publish(sim.World);
        sim.Fit(car, TestVehicles.EngineSlot, TestVehicles.StrongEngine);
        var second = source.Publish(sim.World);
        Assert.NotSame(first, second);
        sim.Spawn(TestVehicles.Cart, x: 300);
        sim.Run(1);
        Assert.Equal(2, Assert.IsType<VehicleGauges>(source.Publish(sim.World)).All.Count);
    }

    [Fact]
    public void OnlyAServerPublishesGauges()
    {
        using var alone = World();
        alone.Spawn(TestVehicles.Cart);
        alone.Run(1);
        Assert.Null(new VehicleGaugeSource().Publish(alone.World));
    }

    [Theory]
    [InlineData(false, 60)]
    [InlineData(true, 72)]
    public void TheBytesOfAFourWheelCar(bool turret, int mostMotion)
    {
        using var sim = World();
        var car = sim.Spawn(TestVehicles.Powered);
        if (turret)
        {
            sim.Fit(car, TestVehicles.RackSlot, TestVehicles.GunRack);
            sim.Fit(car, TestVehicles.GunSlot1, TestVehicles.Harpoon);
        }

        sim.RunSeconds(5);
        Assert.Equal(4, sim.Get(car).Definition.Wheels.Count);
        // An extra's own bytes, of which the format, the count and the light of day are once for all the vehicles.
        void Print(string when) => output.WriteLine(
            $"4-wheel car {(turret ? "with a turret" : "without a turret")}, {when}: roster {Roster(sim).Length} B, motions {Motions(sim).Length - 1} B, gauges {Gauges(sim).Length - 3} B");
        Print("parked");
        Assert.True(Motions(sim).Length - 1 <= mostMotion, $"{Motions(sim).Length - 1} B");

        Driving(sim, car);
        sim.Send(tick => new VehicleLightsOrder(car, false) { Tick = tick });
        sim.Run(1);
        Print("driving");
        Assert.True(Motions(sim).Length - 1 <= mostMotion, $"{Motions(sim).Length - 1} B");
        Assert.True(Gauges(sim).Length - 3 <= 68, $"{Gauges(sim).Length - 3} B");
    }
}
