using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Meitou.Data.Characters;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Movement;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// An animal-drawn vehicle (<see cref="VehicleDefinition.Draught"/>): the animal in its shafts is all that pulls it, only an animal the
/// shafts fit goes there, it goes no faster than that animal, and without one it stands braked.
/// </summary>
public class DraughtTests
{
    static readonly Dictionary<string, VehicleDefinition> s_definitions = new() { [TestVehicles.Wagon] = TestVehicles.WagonDefinition };

    /// <summary>
    /// The wagon's loads, carried in the coachman's pockets.
    /// </summary>
    static readonly ComponentDefinition[] s_loads = [Loaded(800), Loaded(2100)];

    static ComponentDefinition Loaded(float weight) => new($"test-load-{weight}") { Name = "Load", Kind = "load", Width = 2, Height = 2, Weight = weight };

    sealed record Team(SimWorld Sim, Vehicle V, CharacterId Coachman, CharacterId Animal) : IDisposable
    {
        public void Dispose() => Sim.Dispose();
    }

    static CharacterCold Cold(SimWorld sim, CharacterId id)
    {
        Assert.True(sim.World.Characters.TryResolveNext(id, out int slot));
        return sim.World.Characters.Cold(slot)!;
    }

    static CharacterHot Hot(SimWorld sim, CharacterId id)
    {
        Assert.True(sim.World.Characters.TryResolveNext(id, out int slot));
        return sim.World.Characters.Next[slot];
    }

    static CharacterId Person(SimWorld sim, float x, float z, float strength = 0, float load = 0)
    {
        var id = sim.AddCharacter(x, z, player: true);
        var values = new float[StatsInfo.Count];
        values[(int)StatsEnumerated.Strength] = strength;
        Cold(sim, id).Stats = CharacterStats.FromValues(values);
        Cold(sim, id).Medical = new MedicalState([]);
        if (load > 0) sim.Give(id, Loaded(load));
        return id;
    }

    static CharacterId Beast(SimWorld sim, float x, float z, float strength = 50, float speed = 80)
    {
        var id = Person(sim, x, z, strength);
        sim.InTick(world =>
        {
            Assert.True(world.Characters.TryResolveNext(id, out int slot));
            world.Characters.Cold(slot)!.Fighter = new Fighter(null) { IsAnimal = true };
            world.Characters.Next[slot].MaxSpeed = speed;
        });
        return id;
    }

    static SimWorld World(Func<float, float, float>? shape = null) => new(definitions: s_definitions, shape: shape, components: s_loads);

    /// <summary>
    /// A wagon at (0, 0) with its coachman on the bench and, with <paramref name="harnessed"/>, an animal in the shafts.
    /// </summary>
    static Team Wagon(Func<float, float, float>? shape = null, bool harnessed = true, float strength = 50, float speed = 80, float load = 0, float coachman = 100)
    {
        var sim = World(shape);
        var id = sim.Spawn(TestVehicles.Wagon);
        var driver = Person(sim, -30, 0, coachman, load);
        Assert.True(sim.Seat(id, driver, 0));
        var animal = Beast(sim, 30, 0, strength, speed);
        if (harnessed) Assert.True(sim.Seat(id, animal, TestVehicles.Shafts));
        sim.RunSeconds(3);
        return new Team(sim, sim.Get(id), driver, animal);
    }

    static void Order(Team team, float x, float z)
    {
        var goal = new Vector3(x, team.Sim.Walk.GroundHeight(x, z), z);
        team.Sim.Send(tick => new MoveOrder([team.Coachman], goal) { Tick = tick });
        team.Sim.Run(1);
        team.Sim.RunClick();
    }

    static void Arrive(Team team, float most, Action? watch = null)
    {
        for (int i = 0; i < 30 * most && (team.V.Route.Goal is not null || team.V.GroundSpeed > 1); i++)
        {
            team.Sim.Run(1);
            watch?.Invoke();
        }
    }

    static float Off(Vehicle v, float x, float z) => Vector2.Distance(new(v.Position.X, v.Position.Z), new(x, z));

    static float Up(Vehicle v) => Vector3.Transform(Vector3.UnitY, v.Rotation).Y;

    [Fact]
    public void ACoachmanAloneDoesNotMoveIt()
    {
        using var team = Wagon(harnessed: false);
        var start = team.V.Position;
        team.Sim.World.TakeMessages();
        Order(team, 0, 500);

        Assert.Equal(0, team.V.Watts);
        Assert.Contains(team.Sim.World.TakeMessages(), m => m.Contains("needs a garru or a bull in the shafts", StringComparison.Ordinal));
        Assert.Null(team.V.Route.Goal);
        team.Sim.RunSeconds(10);
        Assert.InRange(Off(team.V, start.X, start.Z), 0, 1);
    }

    [Fact]
    public void TheAnimalAloneGivesThePower()
    {
        using var team = Wagon(coachman: 80);

        Assert.InRange(team.V.Watts, 5399, 5401);
        Assert.True(team.V.Passive[TestVehicles.Shafts]);
        Assert.Equal(team.Coachman, team.V.Driver);
    }

    [Fact]
    public void AnAnimalDownOnItsBellyPullsNothing()
    {
        using var team = Wagon();
        var cold = Cold(team.Sim, team.Animal);

        Assert.True(Draught.Pulls(cold));
        cold.Fighter = new Fighter(null) { IsAnimal = false };
        Assert.False(Draught.Pulls(cold));
    }

    [Fact]
    public void APersonDoesNotGoInTheShaftsNorAnAnimalOnTheBench()
    {
        using var sim = World();
        var id = sim.Spawn(TestVehicles.Wagon);
        var person = Person(sim, -30, 30);
        var animal = Beast(sim, 30, 30);

        Assert.False(sim.Seat(id, person, TestVehicles.Shafts));
        Assert.False(sim.Seat(id, animal, 0));
        Assert.False(sim.Seat(id, animal, 1));

        sim.World.TakeMessages();
        sim.Send(tick => new BoardOrder([person], id) { SeatIndex = TestVehicles.Shafts, Tick = tick });
        sim.Run(1);
        Assert.Contains("Only a garru or a bull goes in the shafts.", sim.World.TakeMessages());
        sim.Send(tick => new BoardOrder([animal], id) { SeatIndex = 1, Tick = tick });
        sim.RunSeconds(15);

        var v = sim.Get(id);
        Assert.Equal(animal, v.Riders[TestVehicles.Shafts]);
        Assert.DoesNotContain(person, v.Riders);
        Assert.True(v.Riders[1].IsNone);
    }

    [Fact]
    public void AnAnimalHarnessedByOrderWalksThereAndPulls()
    {
        using var sim = World();
        var id = sim.Spawn(TestVehicles.Wagon);
        var animal = Beast(sim, 40, 40);
        sim.Send(tick => new BoardOrder([animal], id) { SeatIndex = TestVehicles.Shafts, Tick = tick });
        sim.RunSeconds(15);

        Assert.Equal(animal, sim.Get(id).Riders[TestVehicles.Shafts]);
        Assert.InRange(sim.Get(id).Watts, 5399, 5401);
    }

    [Theory]
    [InlineData(0, 1500)]
    [InlineData(900, 0)]
    public void ItGoesWhereItIsSent(float x, float z)
    {
        using var team = Wagon(speed: 60);
        float fastest = 0, up = 1;
        Order(team, x, z);
        Arrive(team, 90, () => (fastest, up) = (MathF.Max(fastest, team.V.GroundSpeed), MathF.Min(up, Up(team.V))));
        TestContext.Current.TestOutputHelper!.WriteLine($"short {Off(team.V, x, z):0.0}, fastest {fastest:0.0}, least up {up:0.000}");

        Assert.Null(team.V.Route.Goal);
        Assert.InRange(Off(team.V, x, z), 0, 60);
        Assert.InRange(fastest, 40, 62);
        Assert.InRange(up, 0.9f, 1);
        Assert.Equal(team.Animal, team.V.Riders[TestVehicles.Shafts]);
    }

    [Fact]
    public void LadenItGetsUpAHillOfEightDegrees()
    {
        using var team = Wagon(shape: (x, z) => MathF.Tan(8 * MathF.PI / 180) * Math.Clamp(z - 100, 0, 400), load: 800);
        Assert.InRange(team.V.Mass, 335 + 800, 335 + 800 + 300);
        float up = 1;
        Order(team, 0, 700);
        Arrive(team, 200, () => up = MathF.Min(up, Up(team.V)));
        TestContext.Current.TestOutputHelper!.WriteLine($"mass {team.V.Mass:0}, short {Off(team.V, 0, 700):0.0}, least up {up:0.000}");

        Assert.Null(team.V.Route.Goal);
        Assert.InRange(Off(team.V, 0, 700), 0, 60);
        Assert.InRange(up, 0.9f, 1);
    }

    [Fact]
    public void AFullLoadGoesAtAWalk()
    {
        using var team = Wagon(load: 2100);
        float fastest = 0;
        Order(team, 0, 1200);
        Arrive(team, 120, () => fastest = MathF.Max(fastest, team.V.GroundSpeed));
        TestContext.Current.TestOutputHelper!.WriteLine($"mass {team.V.Mass:0}, ground {team.V.Wheels[0].Ground}, fastest {fastest:0.0}");

        Assert.InRange(team.V.Mass, 335 + 2100, 335 + 2100 + 300);
        Assert.InRange(fastest, 45, 60);
    }

    [Fact]
    public void KnockedOutAtSpeedTheAnimalIsOutAndItStands()
    {
        using var team = Wagon();
        Order(team, 0, 3000);
        team.Sim.RunSeconds(10);
        Assert.InRange(team.V.GroundSpeed, 40, 82);

        team.Sim.World.TakeMessages();
        team.Sim.InTick(_ => Cold(team.Sim, team.Animal).Medical!.KnockOut(600));
        team.Sim.RunSeconds(5);
        TestContext.Current.TestOutputHelper!.WriteLine($"speed after 5 s {team.V.GroundSpeed:0.00}");

        Assert.True(team.V.Riders[TestVehicles.Shafts].IsNone);
        Assert.InRange(team.V.GroundSpeed, 0, 1);
        Assert.Contains(team.Sim.World.TakeMessages(), m => m.Contains("needs a garru or a bull in the shafts", StringComparison.Ordinal));
        Order(team, 0, 3000);
        Assert.Null(team.V.Route.Goal);
    }

    [Fact]
    public void WithoutAnAnimalItStandsBrakedOnASlope()
    {
        using var team = Wagon(shape: (x, z) => MathF.Tan(8 * MathF.PI / 180) * (z + 500), harnessed: false);
        var start = team.V.Position;
        team.Sim.RunSeconds(20);
        TestContext.Current.TestOutputHelper!.WriteLine($"moved {Off(team.V, start.X, start.Z):0.00}");

        Assert.InRange(Off(team.V, start.X, start.Z), 0, 1);
    }

    [Fact]
    public void AnAnimalInTheShaftsDoesNotFight()
    {
        using var team = Wagon();
        Assert.True(team.Sim.World.Characters.TryResolveNext(team.Animal, out int slot));
        team.Sim.InTick(world => world.Characters.Next[slot].Task = (byte)CharacterTask.Attack);
        team.Sim.Run(2);

        Assert.NotEqual((byte)CharacterTask.Attack, Hot(team.Sim, team.Animal).Task);
        Assert.Equal(team.Animal, team.V.Riders[TestVehicles.Shafts]);
    }

    [Fact]
    public void TwoWorldsAlikeStayAlike()
    {
        static Team Started()
        {
            var team = Wagon(shape: (x, z) => 3 * MathF.Sin(x / 40) * MathF.Cos(z / 55), load: 500);
            Order(team, 400, 700);
            return team;
        }

        using var one = Started();
        using var other = Started();
        for (int i = 0; i < 600; i++)
        {
            one.Sim.Run(1);
            other.Sim.Run(1);
            Assert.Equal(one.Sim.Hash(), other.Sim.Hash());
        }
    }

    /// <summary>
    /// A character with a body of the mesh <paramref name="mesh"/> at <paramref name="age"/>, an animal unless not. The appearance is the
    /// engine's, which only its game data builds: made empty here, with the one thing the shafts read.
    /// </summary>
    static CharacterCold Body(string mesh, float age, bool animal = true)
    {
        var look = (CharacterAppearance)RuntimeHelpers.GetUninitializedObject(typeof(CharacterAppearance));
        typeof(CharacterAppearance).GetProperty(nameof(CharacterAppearance.BodyMesh))!.GetSetMethod(nonPublic: true)!.Invoke(look, [mesh]);
        return new CharacterCold
        {
            Name = "Bo", Appearance = look, ShownAge = age, Fighter = new Fighter(null) { IsAnimal = animal },
            Animal = new AnimalData { StringId = "test", ScaleMin = 0.5f, ScaleMax = 1 },
        };
    }

    [Theory]
    [InlineData(@".\data\character\pack_beast.mesh", 1, true, null)]
    [InlineData("data/character/BULL.mesh", 1, true, null)]
    [InlineData("bull_nohorns.mesh", 1, true, null)]
    [InlineData("bull.mesh", 0.5f, true, "Bo is too small for the shafts.")]   // 13.6 at three quarters
    [InlineData("pack_beast.mesh", 2, true, "Bo is too big for the shafts.")]   // 17.4 at one and a half
    [InlineData("goat.mesh", 1, true, "Only a garru or a bull goes in the shafts.")]
    [InlineData("pack_beast.mesh", 1, false, "Only a garru or a bull goes in the shafts.")]
    public void TheShaftsFitAGarruOrABullOfTheirWidth(string mesh, float age, bool animal, string? refusal)
    {
        var wagon = TestVehicles.WagonDefinition with { Draught = new DraughtDefinition() };

        Assert.Equal(refusal, Draught.Refusal(wagon, Body(mesh, age, animal)));
    }

    [Fact]
    public void OnlyAWagonWithASeatedDriverIsDrawn()
    {
        var wagon = TestVehicles.WagonDefinition;
        Assert.Null(wagon.Problem());
        Assert.NotNull((wagon with { Power = VehiclePower.Engine(5000) }).Problem());
        Assert.NotNull((TestVehicles.HandCartDefinition with { Draught = new DraughtDefinition() }).Problem());
    }

    /// <summary>
    /// Let go or sent elsewhere while it pulls: nothing would be left to pull, so the wagon's order ends, it stands, and then the animal is out.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnAnimalToldToLeaveARollingWagonStopsItFirst(bool sentElsewhere)
    {
        using var team = Wagon();
        Order(team, 0, 3000);
        team.Sim.RunSeconds(8);
        Assert.True(team.V.Speed > 40, $"speed {team.V.Speed:0}");
        var told = team.V.Position;

        var elsewhere = new Vector3(300, SimWorld.Ground, told.Z);
        team.Sim.Send(tick => sentElsewhere
            ? new MoveOrder([team.Animal], elsewhere) { Tick = tick }
            : new LeaveVehicleOrder([team.Animal]) { Tick = tick });
        team.Sim.Run(2);

        Assert.Null(team.V.Route.Goal);
        Assert.Equal(team.Animal, team.V.Riders[TestVehicles.Shafts]);
        // The coachman can't have it drive on with an animal that is getting out.
        Order(team, 0, 3000);
        Assert.Null(team.V.Route.Goal);
        for (int i = 0; i < 30 * 20 && !team.V.Riders[TestVehicles.Shafts].IsNone; i++) team.Sim.Run(1);

        Assert.Equal(CharacterId.None, team.V.Riders[TestVehicles.Shafts]);
        Assert.InRange(team.V.GroundSpeed, 0, VehicleExits.ExitSpeed);
        Assert.InRange(Off(team.V, told.X, told.Z), 0, 150);
        var stood = team.V.Position;
        if (sentElsewhere)
        {
            for (int i = 0; i < 30 * 40 && Vector2.Distance(Flat(Hot(team.Sim, team.Animal).Position), Flat(elsewhere)) > 30; i++) team.Sim.Run(1);
            Assert.InRange(Vector2.Distance(Flat(Hot(team.Sim, team.Animal).Position), Flat(elsewhere)), 0, 30);
        }
        else team.Sim.RunSeconds(5);
        Assert.InRange(Off(team.V, stood.X, stood.Z), 0, 5);
    }

    static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    /// <summary>
    /// A hand cart's puller steers it too: let go on the way, the cart stops first, with no rule of its own.
    /// </summary>
    [Fact]
    public void APullerToldToLetGoStopsTheCartFirst()
    {
        var cart = TestVehicles.HandCartDefinition;
        using var sim = new SimWorld(definitions: new Dictionary<string, VehicleDefinition> { [TestVehicles.HandCart] = cart });
        var id = sim.Spawn(TestVehicles.HandCart);
        var puller = Person(sim, -30, 0, strength: 50);
        Assert.True(sim.Seat(id, puller, 0));
        sim.RunSeconds(1);
        var v = sim.Get(id);
        sim.Send(tick => new MoveOrder([puller], new Vector3(0, SimWorld.Ground, 3000)) { Tick = tick });
        sim.RunSeconds(8);
        Assert.True(v.Speed > VehicleExits.ExitSpeed, $"speed {v.Speed:0}");
        var told = v.Position;

        sim.Send(tick => new LeaveVehicleOrder([puller]) { Tick = tick });
        sim.Run(2);
        Assert.Null(v.Route.Goal);
        for (int i = 0; i < 30 * 20 && !v.Riders[0].IsNone; i++) sim.Run(1);

        Assert.Equal(CharacterId.None, v.Riders[0]);
        Assert.InRange(Off(v, told.X, told.Z), 0, 150);
    }
}
