using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// Parts moved by hand: on a server only by the vehicle's own clan, from beside it while it stands, and only what a server runs; what a mod's
/// workshop rule says of each move, and what a part keeps on the way.
/// </summary>
public class PartsTests
{
    const string NoGarage = "Only at a garage.";

    static IReadOnlyList<string> Do(SimWorld sim, Func<long, SimCommand> command)
    {
        sim.World.TakeMessages();
        sim.Send(command);
        sim.Run(1);
        return sim.World.TakeMessages();
    }

    static InventoryItemToken Token(Inventory grid, ItemInstance item) =>
        new(grid.All().ToList().IndexOf(item), item.Record, item.Section, item.X, item.Y, item.Quantity, item.Quality);

    static Inventory Own(SimWorld sim, CharacterId who) =>
        sim.World.Characters.TryResolveNext(who, out int slot) ? sim.World.Characters.Cold(slot)!.Inventory! : throw new InvalidOperationException();

    static ItemOwner Parts(Vehicle car) => ItemOwner.AtSite(VehicleComponents.Key(car.Id));

    const string Others = "Car belongs to another clan.";

    /// <summary>
    /// Clan A's car, a character of each clan beside it with a strong engine, and a gun rack in it.
    /// </summary>
    sealed class Scene : IDisposable
    {
        public Clans Clans { get; } = new();
        public Vehicle Car { get; }
        public CharacterId Own { get; }
        public CharacterId Thief { get; }
        public SimWorld Sim => Clans.Sim;

        public Scene()
        {
            Car = Sim.Get(Sim.Spawn(TestVehicles.Car));
            Sim.Fit(Car.Id, TestVehicles.RackSlot, TestVehicles.GunRack);
            Own = Clans.Add(Clans.A, -20, 0);
            Thief = Clans.Add(Clans.B, -20, 10);
            Sim.Vehicles.SetOwner(Sim.World, Car.Id, Clans.A.Index);
            Sim.Run(1);
            Clans.Heard(Clans.A);
            Clans.Heard(Clans.B);
        }

        public ItemInstance Engine => VehicleComponents.In(Car.Components, TestVehicles.EngineSlot)!;

        public void Lift(int seat, CharacterId who, ItemOwner from, Inventory grid, ItemInstance item) =>
            Clans.Give(seat, tick => new LiftItem(who, from, Token(grid, item), 1) { Tick = tick });

        public void LiftOwn(int seat, CharacterId who, ItemInstance item) => Lift(seat, who, ItemOwner.Of(who), Own_(who), item);

        public void Place(int seat, string slot) => Clans.Give(seat, tick => new PlaceHeld(Parts(Car), slot, 0, 0) { Tick = tick });

        public Inventory Own_(CharacterId who) => PartsTests.Own(Sim, who);

        public void Dispose() => Clans.Dispose();
    }

    [Fact]
    public void ItsClanSwapsAnEngineAndTheVehicleFollows()
    {
        using var scene = new Scene();
        var strong = scene.Sim.Give(scene.Own, TestVehicles.StrongEngine);
        var weak = scene.Engine;

        scene.LiftOwn(Clans.SeatA, scene.Own, strong);
        scene.Place(Clans.SeatA, TestVehicles.EngineSlot);
        Assert.Equal(strong.Record, scene.Engine.Record);
        Assert.Equal(weak.Record, scene.Clans.Seat(Clans.SeatA).Held?.Item.Record);
        scene.Sim.Run(1);
        Assert.Equal(TestVehicles.StrongWatts, scene.Car.Definition.Power.Watts);
        Assert.Empty(scene.Clans.Heard(scene.Clans.A));
    }

    [Fact]
    public void AnotherClanNeitherLiftsNorPlacesAndOnlyItIsTold()
    {
        using var scene = new Scene();
        var weak = scene.Engine;
        var strong = scene.Sim.Give(scene.Thief, TestVehicles.StrongEngine);

        scene.Lift(Clans.SeatB, scene.Thief, Parts(scene.Car), scene.Car.Components, weak);
        Assert.Same(weak, scene.Engine);
        Assert.Null(scene.Clans.Seat(Clans.SeatB).Held);
        Assert.Equal([Others], scene.Clans.Heard(scene.Clans.B));

        scene.LiftOwn(Clans.SeatB, scene.Thief, strong);
        scene.Place(Clans.SeatB, TestVehicles.EngineSlot);
        Assert.Same(weak, scene.Engine);
        Assert.Equal([Others], scene.Clans.Heard(scene.Clans.B));
        Assert.Empty(scene.Clans.Heard(scene.Clans.A));
    }

    [Fact]
    public void NobodyMovesAPartOfOneUnderWayOrFromTooFar()
    {
        using var scene = new Scene();
        var weak = scene.Engine;
        var far = scene.Clans.Add(scene.Clans.A, -300, 0);
        scene.Lift(Clans.SeatA, far, Parts(scene.Car), scene.Car.Components, weak);
        Assert.Same(weak, scene.Engine);
        Assert.Equal([VehicleReach.OutOfReach], scene.Clans.Heard(scene.Clans.A));

        Assert.True(scene.Sim.Seat(scene.Car.Id, scene.Own, 0));
        scene.Sim.RunSeconds(1);
        scene.Clans.Give(Clans.SeatA, tick => new MoveOrder([scene.Own], new System.Numerics.Vector3(0, SimWorld.Ground, 3000)) { Tick = tick });
        scene.Sim.RunSeconds(3);
        scene.Clans.Heard(scene.Clans.A);
        var rider = scene.Clans.Add(scene.Clans.A, 0, 0);
        Assert.True(scene.Sim.Seat(scene.Car.Id, rider, 1));
        scene.Lift(Clans.SeatA, rider, Parts(scene.Car), scene.Car.Components, weak);
        Assert.Same(weak, scene.Engine);
        Assert.Equal(["Components can't be changed while the vehicle is moving."], scene.Clans.Heard(scene.Clans.A));
    }

    [Fact]
    public void AGunAServerDoesNotRunIsRefusedAndOnePutInAnotherWayGoesOut()
    {
        using var scene = new Scene();
        var rifle = scene.Sim.Give(scene.Own, TestVehicles.Rifle);
        scene.LiftOwn(Clans.SeatA, scene.Own, rifle);
        scene.Place(Clans.SeatA, TestVehicles.GunSlot1);
        Assert.Null(VehicleComponents.In(scene.Car.Components, TestVehicles.GunSlot1));
        Assert.Equal(["Car doesn't work in multiplayer yet."], scene.Clans.Heard(scene.Clans.A));

        int ground = scene.Sim.World.GroundItems.Count;
        scene.Sim.Fit(scene.Car.Id, TestVehicles.GunSlot1, TestVehicles.Rifle);
        scene.Sim.Run(1);
        Assert.Null(VehicleComponents.In(scene.Car.Components, TestVehicles.GunSlot1));
        Assert.Equal(ground + 1, scene.Sim.World.GroundItems.Count);
        Assert.True(VehicleSupport.OnServer(scene.Car.Definition));
    }

    [Fact]
    public void ACrossbowGoesIntoAMountOnAServer()
    {
        using var scene = new Scene();
        var crossbow = scene.Sim.Give(scene.Own, TestVehicles.Crossbow);
        scene.LiftOwn(Clans.SeatA, scene.Own, crossbow);
        scene.Place(Clans.SeatA, TestVehicles.GunSlot1);
        scene.Sim.Run(1);
        Assert.Equal(crossbow.Record, VehicleComponents.In(scene.Car.Components, TestVehicles.GunSlot1)?.Record);
        Assert.Empty(scene.Clans.Heard(scene.Clans.A));
    }

    [Fact]
    public void TheRuleRefusesAPutAndATakeWithItsText()
    {
        var asked = new List<WorkshopAsk>();
        string? answer = NoGarage;
        using var sim = new SimWorld(workshop: ask =>
        {
            asked.Add(ask);
            return answer;
        });
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        var who = sim.AddCharacter(-20, 0, player: true);
        var strong = sim.Give(who, TestVehicles.StrongEngine);
        var weak = VehicleComponents.In(car.Components, TestVehicles.EngineSlot)!;

        Assert.Equal([NoGarage], Do(sim, tick => new LiftItem(who, Parts(car), Token(car.Components, weak), 1) { Tick = tick }));
        Assert.Same(weak, VehicleComponents.In(car.Components, TestVehicles.EngineSlot));
        var take = asked[^1];
        Assert.Equal((car.Id, TestVehicles.Car, car.Position, who, TestVehicles.EngineSlot, true),
            (take.Vehicle, take.Definition, take.Position, take.Actor, take.Slot, take.TakesOut));
        Assert.Same(sim.World, take.World);

        // On the mouse out of the character's own, then at the slot.
        Assert.Empty(Do(sim, tick => new LiftItem(who, ItemOwner.Of(who), Token(Own(sim, who), strong), 1) { Tick = tick }));
        Assert.Equal([NoGarage], Do(sim, tick => new PlaceHeld(Parts(car), TestVehicles.EngineSlot, 0, 0) { Tick = tick }));
        Assert.Same(weak, VehicleComponents.In(car.Components, TestVehicles.EngineSlot));
        Assert.False(asked[^1].TakesOut);
        // The refused part goes back where it came from.
        Assert.Null(sim.World.Player.Held);
        var back = Assert.Single(Own(sim, who).Items);
        Assert.Equal(strong.Record, back.Record);

        answer = null;
        Assert.Empty(Do(sim, tick => new LiftItem(who, ItemOwner.Of(who), Token(Own(sim, who), back), 1) { Tick = tick }));
        Assert.Empty(Do(sim, tick => new PlaceHeld(Parts(car), TestVehicles.EngineSlot, 0, 0) { Tick = tick }));
        Assert.Equal(strong.Record, VehicleComponents.In(car.Components, TestVehicles.EngineSlot)?.Record);
    }

    [Fact]
    public void ARuleThatThrowsRefusesAndTheSystemGoesOn()
    {
        using var sim = new SimWorld(workshop: _ => throw new InvalidOperationException("no garage list"));
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        var who = sim.AddCharacter(-20, 0, player: true);
        var weak = VehicleComponents.In(car.Components, TestVehicles.EngineSlot)!;

        Assert.Equal(["That component doesn't fit this slot."], Do(sim, tick => new LiftItem(who, Parts(car), Token(car.Components, weak), 1) { Tick = tick }));
        Assert.Same(weak, VehicleComponents.In(car.Components, TestVehicles.EngineSlot));
        sim.Run(10);
        Assert.True(car.Definition.Operable);
    }

    [Fact]
    public void ARifleGoesIntoAMountInSinglePlayer()
    {
        using var sim = new SimWorld();
        var car = sim.Get(sim.Spawn(TestVehicles.Car));
        sim.Fit(car.Id, TestVehicles.RackSlot, TestVehicles.GunRack);
        sim.Run(1);
        var who = sim.AddCharacter(-20, 0, player: true);
        var rifle = sim.Give(who, TestVehicles.Rifle);

        Assert.Empty(Do(sim, tick => new LiftItem(who, ItemOwner.Of(who), Token(Own(sim, who), rifle), 1) { Tick = tick }));
        Assert.Empty(Do(sim, tick => new PlaceHeld(Parts(car), TestVehicles.GunSlot1, 0, 0) { Tick = tick }));
        Assert.Equal(rifle.Record, VehicleComponents.In(car.Components, TestVehicles.GunSlot1)?.Record);
    }

    [Fact]
    public void ATankLiftedAndPutBackHasTheSameLitres()
    {
        using var sim = FuelTests.World();
        var car = sim.Get(sim.Spawn(FuelTests.FuelCar));
        FuelTests.SetFuel(sim, car.Id, 37, TestVehicles.RackSlot);
        var who = sim.AddCharacter(-20, 0, player: true);
        var tank = VehicleComponents.In(car.Components, TestVehicles.RackSlot)!;

        Assert.Empty(Do(sim, tick => new LiftItem(who, Parts(car), Token(car.Components, tank), 1) { Tick = tick }));
        sim.Run(1);
        Assert.Empty(Do(sim, tick => new PlaceHeld(Parts(car), TestVehicles.RackSlot, 0, 0) { Tick = tick }));
        sim.Run(1);

        Assert.Equal(37, FuelTests.Rack(car), 0.001f);
    }
}
