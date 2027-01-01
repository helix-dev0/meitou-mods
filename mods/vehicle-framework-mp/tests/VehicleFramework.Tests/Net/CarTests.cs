using System.Numerics;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Combat;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// A motor car on a server, from its own clan's orders: boarded, driven, refuelled and saved; its turret; and its riders through a log off.
/// </summary>
public class CarTests
{
    static readonly Vector3 Far = new(0, SimWorld.Ground, 3000);

    static readonly Dictionary<string, VehicleDefinition> Definitions = new(TestVehicles.All) { [FuelTests.FuelCar] = FuelTests.FuelCarDefinition };

    static Clans Server(byte[]? save = null) => new(save, definitions: Definitions, components: [FuelTests.Thirsty, FuelTests.Tank]);

    [Fact]
    public void ACarIsBoardedDrivenRefuelledAndComesThroughASave()
    {
        using var clans = Server();
        var sim = clans.Sim;
        var car = sim.Get(sim.Spawn(FuelTests.FuelCar));
        FuelTests.SetFuel(sim, car.Id, 20);
        var driver = clans.Add(clans.A, -30, 0);

        clans.Give(Clans.SeatA, tick => new BoardOrder([driver], car.Id) { Tick = tick });
        sim.RunSeconds(10);
        Assert.Equal(driver, car.Riders[0]);
        Assert.Equal("clan-0", car.Owner);

        clans.Give(Clans.SeatA, tick => new MoveOrder([driver], Far) { Tick = tick });
        sim.RunSeconds(6);
        Assert.True(car.Position.Z > 100, $"it is at {car.Position}");
        clans.Give(Clans.SeatA, tick => new StopVehicle(car.Id) { Tick = tick });
        sim.RunSeconds(15);

        var worker = clans.Add(clans.A, car.Position.X - car.Definition.Size.X, car.Position.Z);
        RefuelTests.Give(sim, RefuelTests.Carried(sim, worker), 4);
        float before = FuelTests.InTanks(car);
        clans.Give(Clans.SeatA, tick => new RefuelVehicleOrder([worker], car.Id) { Tick = tick });
        sim.RunSeconds(60);
        Assert.True(FuelTests.InTanks(car) > before + 3, $"{FuelTests.InTanks(car)} l, {before} l before");

        clans.Give(Clans.SeatA, tick => new SetSpeedLimit(car.Id, SpeedLimit.Half) { Tick = tick });
        clans.Give(Clans.SeatA, tick => new SetCombatStance(car.Id, CombatStance.Off) { Tick = tick });
        clans.Give(Clans.SeatA, tick => new VehicleLightsOrder(car.Id, true) { Tick = tick });
        clans.Give(Clans.SeatA, tick => new SetFuelTap(car.Id, TestVehicles.RackSlot, FuelSwitch.Gives, true) { Tick = tick });
        sim.RunSeconds(1);

        using var after = Server(sim.Save());
        var loaded = Assert.Single(after.Sim.Vehicles.All);
        Assert.Equal(car.Owner, loaded.Owner);
        Assert.Equal(car.Definition.Installed.Select(p => (p.Key, p.Value.Id)).Order(), loaded.Definition.Installed.Select(p => (p.Key, p.Value.Id)).Order());
        Assert.Equal(FuelTests.InTanks(car), FuelTests.InTanks(loaded), 0.001f);
        Assert.Equal((SpeedLimit.Half, CombatStance.Off, true), (loaded.SpeedLimit, loaded.CombatStance, loaded.LightsOff));
        Assert.True(loaded.Taps[0].Gives);
        Assert.Equal(car.Taps, loaded.Taps);
    }

    /// <summary>
    /// A game's data with the turret a <see cref="TestVehicles.Crossbow"/> is.
    /// </summary>
    static TurretCatalog Turrets()
    {
        const uint NewRecord = 0x10;
        var file = new FcsFile();
        var building = new FcsRecord { StringId = "crossbow", Name = "Crossbow", RecordType = FcsRecordType.Building, Flags = NewRecord };
        building.References["gun turret"] = [new FcsReference("test-gun", 0, 0, 0)];
        var gun = new FcsRecord { StringId = "test-gun", Name = "Gun", RecordType = FcsRecordType.GunData, Flags = NewRecord };
        file.Records.Add(building);
        file.Records.Add(gun);
        var db = new GameDatabase();
        db.Apply(file, "test.mod");
        return new TurretCatalog(db);
    }

    [Fact]
    public void ATurretsGunnerShootsWhoItsOwnPlayerOrdersAndNotThroughItsOwnClan()
    {
        using var clans = new Clans(combat: true, turrets: Turrets());
        var sim = clans.Sim;
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        sim.Fit(car.Id, TestVehicles.RackSlot, TestVehicles.GunRack);
        sim.Fit(car.Id, TestVehicles.GunSlot1, TestVehicles.Crossbow);
        var gunner = clans.Add(clans.A, -20, 0);
        sim.Run(1);
        Assert.True(sim.Seat(car.Id, gunner, TestVehicles.Gunner1));
        var enemy = sim.AddCharacter(0, 300);
        clans.Cold(enemy).Medical = new MedicalState([]);
        clans.Cold(enemy).Faction = clans.B.Index;
        var friend = clans.Add(clans.A, 0, 150);
        // The game's line of fire meets only a character with a race.
        foreach (var id in (CharacterId[])[enemy, friend]) clans.Cold(id).Race = new Meitou.Data.Gameplay.Bodies.RaceData { StringId = "test-race" };
        var gun = car.Stations[0];

        // Another clan's seat orders nobody of this one's.
        clans.Give(Clans.SeatB, tick => new AttackOrder([gunner], enemy) { Tick = tick, Picked = true });
        sim.RunSeconds(2);
        Assert.True(gun.Ordered.IsNone);

        clans.Give(Clans.SeatA, tick => new AttackOrder([gunner], enemy) { Tick = tick, Picked = true });
        sim.RunSeconds(8);
        Assert.Equal(enemy, car.Stations[0].Ordered);
        Assert.True(car.Stations[0].Weapons[0].FiredTick < 0, "shot through its own clan's");

        sim.InTick(world =>
        {
            Assert.True(world.Characters.TryResolveNext(friend, out int slot));
            world.Characters.Next[slot].Position = new Vector3(600, SimWorld.Ground, 0);
        });
        sim.RunSeconds(8);
        Assert.True(car.Stations[0].Weapons[0].FiredTick >= 0, "never shot");
    }

    [Fact]
    public void ADriverAndAPassengerWhoLogOffComeBackToTheirSeats()
    {
        using var clans = Server();
        var sim = clans.Sim;
        var car = sim.Get(sim.Spawn(FuelTests.FuelCar));
        var driver = clans.Add(clans.A, -20, 0);
        var passenger = clans.Add(clans.A, -20, 10);
        clans.Named(driver, 1);
        clans.Named(passenger, 2);
        Assert.True(sim.Seat(car.Id, driver, 0));
        Assert.True(sim.Seat(car.Id, passenger, 1));
        sim.RunSeconds(1);
        clans.Give(Clans.SeatA, tick => new MoveOrder([driver], Far) { Tick = tick });
        sim.RunSeconds(5);
        Assert.True(car.Speed > 20);

        clans.LogOff(Clans.SeatA, driver);
        clans.Depart(passenger);
        sim.RunSeconds(VehicleEngines.IdleMost + 10);

        Assert.Equal([CharacterId.None, CharacterId.None], car.Riders);
        Assert.Null(car.Route.Goal);
        Assert.False(car.EngineOn);
        Assert.Equal(0, car.Speed, 1f);
        var (at, fuel) = (car.Position, FuelTests.InTanks(car));
        sim.RunSeconds(5);
        Assert.Equal((at, fuel), (car.Position, FuelTests.InTanks(car)));

        clans.LogOn(Clans.SeatA);
        sim.Run(3);
        Assert.Equal([driver, passenger], car.Riders);
        Assert.Null(car.Reserved);
    }
}
