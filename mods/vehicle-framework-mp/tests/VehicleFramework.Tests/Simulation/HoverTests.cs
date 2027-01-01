using System.Numerics;
using Meitou.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// A hovering vehicle (<see cref="VehicleDefinition.Hover"/>): it floats at its height, goes straight and round, over rough ground and slopes,
/// over rises at speed but not through a cliff, stops, settles with its engine off, takes a small drop and not a large one, and does all of it the same twice.
/// </summary>
public class HoverTests
{
    static readonly Dictionary<string, VehicleDefinition> s_definitions = new()
    {
        [TestVehicles.Speeder] = TestVehicles.SpeederDefinition,
        [TestVehicles.Car] = TestVehicles.CarDefinition,
    };

    /// <summary>
    /// A load of 100 kg to carry in the pockets.
    /// </summary>
    static readonly ComponentDefinition Ballast = new("test-ballast") { Name = "Ballast", Kind = "ballast", Width = 2, Height = 2, Weight = 100 };

    /// <summary>
    /// The underside's height over the ground it is meant to ride at and to rest at with the lift off (units).
    /// </summary>
    const float Rides = 6, Rests = 2.5f;

    sealed record Ride(SimWorld Sim, Vehicle V, CharacterId Rider) : IDisposable
    {
        public void Dispose() => Sim.Dispose();
    }

    /// <summary>
    /// A speeder at (0, <paramref name="z"/>) with its rider in the seat, after <paramref name="seconds"/>.
    /// </summary>
    static Ride Manned(Func<float, float, float>? shape = null, float z = 0, float seconds = 5, float x = 0)
    {
        var sim = new SimWorld(definitions: s_definitions, shape: shape, components: [Ballast]);
        var id = sim.Vehicles.Spawn(sim.World, TestVehicles.Speeder, new Vector3(x, sim.Walk.GroundHeight(x, z), z), 0);
        Assert.False(id.IsNone);
        var rider = sim.AddCharacter(x - 20, z, player: true);
        Assert.True(sim.Seat(id, rider));
        sim.RunSeconds(seconds);
        return new Ride(sim, sim.Get(id), rider);
    }

    static float Underside(Vehicle v) => v.Position.Y - v.Definition.Size.Y / 2 - SimWorld.Ground;

    static Vector3 Up(Vehicle v) => Vector3.Transform(Vector3.UnitY, v.Rotation);

    static Vector3 Aside(Vehicle v) => Vector3.Transform(Vector3.UnitX, v.Rotation);

    static float Degrees(float radians) => radians * 180 / MathF.PI;

    static float Tilt(Vehicle v) => Degrees(MathF.Acos(Math.Clamp(Up(v).Y, -1, 1)));

    static float Off(Vehicle v, Vector3 goal) => Vector2.Distance(new(v.Position.X, v.Position.Z), new(goal.X, goal.Z));

    static Vector3 At(Ride ride, float x, float z) => new(x, ride.Sim.Walk.GroundHeight(x, z), z);

    static bool Ordered(Vehicle v) => v.Route.Goal is not null || v.Route.Final is not null;

    /// <summary>
    /// Sends it to <paramref name="goal"/> and runs until the order has ended and it stands, <paramref name="most"/> seconds at most, showing
    /// <paramref name="watch"/> every tick.
    /// </summary>
    static void Drive(Ride ride, Vector3 goal, float most, Action? watch = null)
    {
        ride.Sim.Vehicles.DriveTo(ride.V.Id, goal);
        ride.Sim.Run(1);
        for (int i = 0; i < 30 * most && (Ordered(ride.V) || ride.V.GroundSpeed > 1); i++)
        {
            ride.Sim.Run(1);
            watch?.Invoke();
        }
    }

    static void Order(Ride ride, Vector3 goal)
    {
        ride.Sim.Send(tick => new MoveOrder([ride.Rider], goal) { Tick = tick });
        ride.Sim.RunClick();
    }

    /// <summary>
    /// What a test measured, in its output.
    /// </summary>
    static void Note(string seen) => TestContext.Current.TestOutputHelper?.WriteLine(seen);

    static void Throw(Ride ride, Vector3 velocity) =>
        ride.Sim.Send(tick => new PlaceVehicle(ride.V.Id, ride.V.Position, ride.V.Rotation) { Velocity = velocity, Tick = tick });

    [Fact]
    public void ItRidesSixUnitsOverTheGround()
    {
        using var ride = Manned();
        var v = ride.V;

        Note($"underside {Underside(v):0.00}, vertical {v.Velocity.Y:0.000}, tilt {Tilt(v):0.00}");
        Assert.InRange(Underside(v), Rides - 0.5f, Rides + 0.5f);
        Assert.True(MathF.Abs(v.Velocity.Y) < 0.5f, $"it bobs at {v.Velocity.Y}");
        Assert.True(Tilt(v) < 1, $"tilted {Tilt(v)}");
    }

    // A long way is planned over cells of 50 units through their middles: a line through x 25 is planned straight, one through x 0 bows
    // 25 units aside for the test car too.
    [Fact]
    public void ItGoesStraightAndFast()
    {
        const float line = 25;
        using var ride = Manned(x: line);
        var v = ride.V;
        var goal = At(ride, line, 10000);
        float peak = 0, off = 0, tilted = 0;
        Drive(ride, goal, 90, () => (peak, off, tilted) = (MathF.Max(peak, v.Speed), MathF.Max(off, MathF.Abs(v.Position.X - line)), MathF.Max(tilted, Tilt(v))));

        string seen = $"peak {peak:0.0}, off the line {off:0.0}, tilted {tilted:0.0}, ended {Off(v, goal):0.0} short";
        Note(seen);
        Assert.True(peak >= 425 && off <= 10, seen);
        Assert.False(Ordered(v));
        Assert.True(Up(v).Y > 0.9f, seen);
        Assert.True(Off(v, goal) <= 50, seen);
    }

    [Fact]
    public void ItTurnsWithoutSlidingOrRolling()
    {
        using var ride = Manned();
        var v = ride.V;
        var goal = At(ride, 1500, 0);
        float roll = 0, aside = 0;
        Drive(ride, goal, 60, () => (roll, aside) = (MathF.Max(roll, Degrees(MathF.Asin(Math.Clamp(MathF.Abs(Aside(v).Y), 0, 1)))),
            MathF.Max(aside, MathF.Abs(Vector3.Dot(v.Velocity, Aside(v))))));

        string seen = $"roll {roll:0.0}, sideways {aside:0.0}, ended {Off(v, goal):0.0} short";
        Note(seen);
        Assert.False(Ordered(v));
        Assert.True(Off(v, goal) <= 50 && roll < 20 && aside < 40, seen);
    }

    [Fact]
    public void ItGoesOverRoughGround()
    {
        using var ride = Manned((_, z) => 3 * MathF.Sin(z / 25));
        var v = ride.V;
        var goal = At(ride, 0, 3000);
        float low = 1;
        Drive(ride, goal, 90, () => low = MathF.Min(low, Up(v).Y));

        string seen = $"least up {low:0.00}, damage {v.Damage:0.0} of {v.Definition.Health}, ended {Off(v, goal):0.0} short";
        Note(seen);
        Assert.True(Off(v, goal) <= 50 && low > 0, seen);
        Assert.Equal(ride.Rider, v.Riders[0]);
        Assert.True(v.Damage <= v.Definition.Health * 0.1f, seen);
    }

    /// <summary>
    /// Level ground, then a hill of <paramref name="length"/> units from z <paramref name="from"/>, then level again.
    /// </summary>
    static Func<float, float, float> Hill(float degrees, float from, float length) =>
        (_, z) => MathF.Tan(degrees * MathF.PI / 180) * Math.Clamp(z - from, 0, length);

    [Fact]
    public void ItGetsOverAHillOfTwentyDegrees()
    {
        using var ride = Manned(Hill(20, 200, 400));
        var goal = At(ride, 0, 900);
        float aside = 0;
        Drive(ride, goal, 90, () => aside = MathF.Max(aside, MathF.Abs(ride.V.Position.X)));

        string seen = $"ended at {ride.V.Position}, went {aside:0} aside, up {Up(ride.V).Y:0.00}";
        Note(seen);
        // Over it, not round it.
        Assert.True(Off(ride.V, goal) <= 50 && aside < 50 && Up(ride.V).Y > 0.9f, seen);
    }

    [Fact]
    public void ItStandsHalfWayUpAHill()
    {
        using var ride = Manned(Hill(20, 200, 400));
        var v = ride.V;
        Order(ride, At(ride, 0, 900));
        for (int i = 0; i < 30 * 30 && v.Position.Z < 300; i++) ride.Sim.Run(1);
        ride.Sim.Send(tick => new StopCommand([ride.Rider]) { Tick = tick });
        for (int i = 0; i < 30 * 30 && (i < 5 || v.GroundSpeed > 1); i++) ride.Sim.Run(1);
        var stood = v.Position;
        ride.Sim.RunSeconds(10);

        string seen = $"stood at {stood}, moved {Vector3.Distance(stood, v.Position):0.00}";
        Note(seen);
        Assert.InRange(stood.Z, 250, 550);
        Assert.True(Vector3.Distance(stood, v.Position) < 5, seen);
    }

    [Fact]
    public void ItIsNotTakenUpAFaceOfFortyDegrees()
    {
        using var ride = Manned(Hill(40, 300, 200));
        var v = ride.V;
        float start = v.Position.Y, climbed = 0;
        Drive(ride, At(ride, 0, 900), 45, () => climbed = MathF.Max(climbed, v.Position.Y - start));

        string seen = $"climbed {climbed:0.0}, ended at {v.Position}";
        Note(seen);
        Assert.True(climbed <= 30, seen);
    }

    [Fact]
    public void LadenItStillClearsTheGround()
    {
        using var ride = Manned(seconds: 1);
        ride.Sim.Give(ride.Rider, Ballast);
        ride.Sim.RunSeconds(5);

        string seen = $"underside {Underside(ride.V):0.00} with a load of {ride.V.Load:0} kg";
        Note(seen);
        Assert.True(ride.V.Load >= 180, seen);
        Assert.True(Underside(ride.V) >= 5, seen);
    }

    [Fact]
    public void AParkedVehicleOnItsLineIsNotRunInto()
    {
        using var ride = Manned();
        var car = ride.Sim.Get(ride.Sim.Spawn(TestVehicles.Car, 0, 800));
        ride.Sim.RunSeconds(3);
        var goal = At(ride, 0, 1600);
        float aside = 0;
        Drive(ride, goal, 60, () => aside = MathF.Max(aside, MathF.Abs(ride.V.Position.X)));

        string seen = $"ended at {ride.V.Position}, went {aside:0.0} aside, damage {ride.V.Damage} and {car.Damage}";
        Note(seen);
        Assert.False(Ordered(ride.V));
        Assert.True(ride.V.Damage == 0 && car.Damage == 0, seen);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(450)]
    public void AStopStandsItWithinAHundredAndFiftyMetres(float from)
    {
        using var ride = Manned();
        var v = ride.V;
        Order(ride, At(ride, 0, 10000));
        for (int i = 0; i < 30 * 40 && v.Speed < from; i++) ride.Sim.Run(1);
        Assert.True(v.Speed >= from, $"only {v.Speed}");
        var at = v.Position;
        ride.Sim.Send(tick => new StopCommand([ride.Rider]) { Tick = tick });
        for (int i = 0; i < 30 * 60 && (i < 5 || v.GroundSpeed > 1); i++) ride.Sim.Run(1);

        string seen = $"from {from}: stood after {Vector3.Distance(at, v.Position):0}, still at {v.GroundSpeed:0.0}";
        Note(seen);
        Assert.True(v.GroundSpeed <= 1 && Vector3.Distance(at, v.Position) <= 1500, seen);
    }

    // Its engine idles off by itself with the rider in the seat, the weight the resting height is meant for.
    [Fact]
    public void WithItsEngineOffItSettlesAndParks()
    {
        using var ride = Manned();
        var v = ride.V;
        Assert.True(v.EngineOn);
        for (int i = 0; i < 30 * 40 && v.EngineOn; i++) ride.Sim.Run(1);
        Assert.False(v.EngineOn);
        ride.Sim.RunSeconds(4);
        float rests = Underside(v);
        ride.Sim.RunSeconds(4);
        bool held = v.Held;

        ride.Sim.Vehicles.DriveTo(v.Id, At(ride, 0, 600));
        float rising = 0;
        for (int i = 0; i < 30 * 6; i++)
        {
            ride.Sim.Run(1);
            rising = MathF.Max(rising, v.Velocity.Y);
        }

        string seen = $"rested at {rests:0.00}, held {held}, rose at {rising:0.0} at most to {Underside(v):0.00}";
        Note(seen);
        Assert.InRange(rests, Rests - 0.5f, Rests + 0.5f);
        Assert.True(held, seen);
        Assert.True(rising < 40, seen);
        Assert.InRange(Underside(v), Rides - 0.5f, Rides + 0.5f);
    }

    // Lighter than it is sprung for, it rests a little higher, as it floats a little higher.
    [Fact]
    public void LeftByItsRiderItSettlesAndParks()
    {
        using var ride = Manned();
        var v = ride.V;
        ride.Sim.InTick(world => Assert.True(ride.Sim.Vehicles.Unseat(world, ride.Rider)));
        ride.Sim.RunSeconds(8);

        string seen = $"empty it rests at {Underside(v):0.00}, held {v.Held}";
        Note(seen);
        Assert.InRange(Underside(v), 2, 3.5f);
        Assert.True(v.Held, seen);
    }

    /// <summary>
    /// A speeder standing at the top of an edge <paramref name="high"/> units high, then sent over it at 100 units a second.
    /// </summary>
    static Ride Over(float high)
    {
        var ride = Manned((_, z) => z < 92 ? high : 0, z: 80);
        Throw(ride, new Vector3(0, 0, 100));
        return ride;
    }

    [Fact]
    public void ItTakesASmallDrop()
    {
        using var ride = Over(15);
        var v = ride.V;
        ride.Sim.RunSeconds(3);

        string seen = $"at {v.Position}, tilted {Tilt(v):0.0}, damage {v.Damage:0.0}";
        Note(seen);
        Assert.True(v.Position.Z > 110 && v.Position.Y < SimWorld.Ground + 15, seen);
        Assert.True(Tilt(v) < 10, seen);
        Assert.Equal(ride.Rider, v.Riders[0]);
        Assert.True(v.Damage <= v.Definition.Health * 0.1f, seen);
    }

    [Fact]
    public void ALongDropBreaksIt()
    {
        using var ride = Over(300);
        ride.Sim.RunSeconds(6);

        string seen = $"at {ride.V.Position}, damage {ride.V.Damage:0.0}, broken {ride.V.Broken}, destroyed {ride.V.Destroyed}";
        Note(seen);
        Assert.True(ride.V.Broken || ride.V.Destroyed, seen);
    }

    /// <summary>
    /// Holds the move button far ahead until it passes z <paramref name="to"/> or its rider is gone, 30 s at most; the fastest it went.
    /// </summary>
    static float Held(Ride ride, float to)
    {
        var goal = new Vector3(0, SimWorld.Ground, 100_000);
        float peak = 0;
        for (int i = 0; i < 30 * 30 && ride.V.Position.Z < to && ride.V.Riders[0] == ride.Rider; i++)
        {
            ride.Sim.Send(tick => new MoveOrder([ride.Rider], goal) { Tick = tick });
            ride.Sim.Run(1);
            peak = MathF.Max(peak, ride.V.Speed);
        }

        return peak;
    }

    /// <summary>
    /// The height a slope of <paramref name="slope"/> from <paramref name="from"/> to <paramref name="to"/> has reached at <paramref name="z"/>.
    /// </summary>
    static float Risen(float z, float from, float to, float slope) => Math.Clamp(z - from, 0, to - from) * slope;

    static Func<float, float, float> Ground(string shape) => shape switch
    {
        "a crest" => (_, z) => Risen(z, 2000, 2250, 0.15f) - Risen(z, 2250, 2500, 0.15f),
        "a sharp crest" => (_, z) => Risen(z, 2000, 2200, 0.25f) - Risen(z, 2200, 2400, 0.25f),
        "a dip" => (_, z) => Risen(z, 2200, 2400, 0.15f) - Risen(z, 2000, 2200, 0.15f),
        "a step of 1 m" => (_, z) => z < 2000 ? 0 : 10,
        "rolling" => (_, z) => z < 1000 ? 0 : 20 * MathF.Sin((z - 1000) / 110) + 5 * MathF.Sin((z - 1000) / 37),
        "a steep face" => (_, z) => Risen(z, 2000, 2060, 1),
        "a cliff" => (_, z) => z < 2000 ? 0 : 80,
        _ => (_, _) => 0,
    };

    /// <summary>
    /// Nothing slows it under direct control, so its lift unit has to keep the body off what comes: rises, crests and dips at 100 km/h and more.
    /// </summary>
    [Theory]
    [InlineData("a crest")]
    [InlineData("a sharp crest")]
    [InlineData("a dip")]
    [InlineData("a step of 1 m")]
    [InlineData("rolling")]
    public void HeldOverRisingGroundItIsNotWrecked(string shape)
    {
        using var ride = Manned(Ground(shape));

        float peak = Held(ride, 4000);

        string seen = $"peak {peak * 0.36f:0} km/h, at {ride.V.Position.Z:0}, damage {ride.V.Damage:0}";
        Note(seen);
        Assert.True(ride.V.Position.Z >= 4000 && ride.V.Riders[0] == ride.Rider && ride.V.Damage == 0, seen);
        Assert.True(peak * 0.36f > 100, seen);
    }

    [Fact]
    public void HeldOnFlatGroundItPasses150()
    {
        using var ride = Manned();

        float peak = Held(ride, 6000);

        Note($"peak {peak * 0.36f:0} km/h");
        Assert.True(peak * 0.36f > 150, $"peak {peak * 0.36f:0} km/h");
    }

    /// <summary>
    /// The unit lifts over ground, not over a cliff nor a wall: run into at speed, each wrecks it and throws its rider.
    /// </summary>
    [Theory]
    [InlineData("a steep face")]
    [InlineData("a cliff")]
    [InlineData("a wall")]
    public void HeldIntoACliffOrAWallItIsWrecked(string shape)
    {
        using var ride = Manned(shape == "a wall" ? null : Ground(shape));
        if (shape == "a wall") ride.Sim.Environment.Build(new Vector3(-100, SimWorld.Ground, 2000), new Vector3(100, SimWorld.Ground + 60, 2040));

        float peak = Held(ride, 4000);

        string seen = $"peak {peak * 0.36f:0} km/h, at {ride.V.Position.Z:0}, damage {ride.V.Damage:0}";
        Note(seen);
        Assert.True(ride.V.Destroyed && ride.V.Riders[0] != ride.Rider && ride.V.Position.Z < 2100, seen);
    }

    /// <summary>
    /// A turn over rough ground, then over an edge: two worlds alike stay alike every tick.
    /// </summary>
    [Fact]
    public void ItsLiftIsHashed()
    {
        using var ride = Manned();
        ulong hash = ride.Sim.Hash();

        ride.V.HoverLift = 0.5f;

        Assert.NotEqual(hash, ride.Sim.Hash());
    }

    /// <summary>
    /// A save does not hold the lift: it comes back by the engine, which it does hold, so that a loaded one neither sinks nor jumps.
    /// </summary>
    [Theory]
    [InlineData(false, false)]   // standing, its engine on
    [InlineData(false, true)]    // settled, its engine off
    [InlineData(true, false)]    // under way
    public void LoadedItStaysAtItsHeight(bool underWay, bool off)
    {
        var at = new Vector3(-20, SimWorld.Ground, 0);
        var (height, save, engine) = (0f, Array.Empty<byte>(), false);
        using (var before = new SimWorld(definitions: s_definitions, components: [Ballast]))
        {
            // The lasting id first, at the same game time as the loaded world's: it is made from the time.
            var rider = before.AddCharacter(at.X, at.Z, player: true);
            before.World.LastingIds.GetOrGive(rider);
            var id = before.Spawn(TestVehicles.Speeder);
            Assert.True(before.Seat(id, rider));
            var v = before.Get(id);
            before.RunSeconds(5);
            if (underWay)
            {
                before.Vehicles.DriveTo(id, new Vector3(25, SimWorld.Ground, 3000));
                before.RunSeconds(4);
                Assert.InRange(v.GroundSpeed, 100, 1000);
            }

            if (off)
            {
                for (int i = 0; i < 30 * 120 && (v.EngineOn || !v.Held); i++) before.Run(1);
                Assert.False(v.EngineOn);
                Assert.True(v.Held);
            }

            (height, save, engine) = (v.Position.Y, before.Save(), v.EngineOn);
        }

        using var after = new SimWorld(definitions: s_definitions, save: save, components: [Ballast]);
        var again = after.AddCharacter(at.X, at.Z, player: true);
        after.World.LastingIds.GetOrGive(again);
        var loaded = Assert.Single(after.Vehicles.All);
        float most = 0;
        for (int i = 0; i < 30; i++)
        {
            after.Run(1);
            most = MathF.Max(most, MathF.Abs(loaded.Position.Y - height));
        }

        TestContext.Current.TestOutputHelper!.WriteLine($"engine {engine}, moved {most:0.00} in height, speed {loaded.GroundSpeed:0}");
        Assert.Contains(again, loaded.Riders);
        Assert.Equal(engine, loaded.EngineOn);
        Assert.InRange(most, 0, 0.5f);
    }

    [Fact]
    public void TwoWorldsAlikeStayAlike()
    {
        Func<float, float, float> shape = (_, z) => 3 * MathF.Sin(z / 25) - (z < -300 ? 15 : 0);
        using var one = Manned(shape, seconds: 0);
        using var other = Manned(shape, seconds: 0);
        Ride[] both = [one, other];
        foreach (var ride in both) ride.Sim.Vehicles.DriveTo(ride.V.Id, At(ride, 800, 0));

        for (int tick = 0; tick < 600; tick++)
        {
            foreach (var ride in both)
            {
                if (tick == 300)
                {
                    ride.Sim.Vehicles.DriveTo(ride.V.Id, null);
                    ride.Sim.Send(t => new PlaceVehicle(ride.V.Id, new Vector3(0, SimWorld.Ground + 9, -280), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI)) { Tick = t });
                }

                if (tick == 303) Throw(ride, new Vector3(0, 0, -100));
                ride.Sim.Run(1);
            }

            Assert.True(one.Sim.Hash() == other.Sim.Hash(), $"apart at tick {tick}");
        }

        Assert.True(one.V.Position.Z < -300, $"never over the edge: {one.V.Position}");
    }
}
