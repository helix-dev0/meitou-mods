using System.Diagnostics;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.Trees;
using BepuUtilities;
using Meitou.Data.World;
using Meitou.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// What orders cost a server: one sent where no way leads leaves a parked vehicle parked, however many and however often, and a wheel
/// among big rocks tries only what lies under it. Both come from a server that ran at a third of its rate while five cars on a rocky hill
/// were ordered about.
/// </summary>
public class OrderCostTests(ITestOutputHelper output)
{
    /// <summary>
    /// A ridge too steep to drive, right round where the vehicles stand: no way leads to anywhere past it.
    /// </summary>
    static readonly Vector2 Middle = new(160, 150);
    const float RingRadius = 700, RingHigh = 200;

    static readonly Vector3 Nowhere = new(3000, SimWorld.Ground, 150);

    static SimWorld Walled(bool workers = false) =>
        new(shape: (x, z) => MathF.Max(0, RingHigh - MathF.Abs(Vector2.Distance(new(x, z), Middle) - RingRadius)), workers: workers);

    static List<(Vehicle V, CharacterId Driver)> Manned(SimWorld sim, int count)
    {
        var fleet = new List<(Vehicle, CharacterId)>();
        for (int i = 0; i < count; i++)
        {
            float x = i % 5 * 80, z = i / 5 * 100;
            var v = sim.Get(sim.Spawn(TestVehicles.Car, x, z));
            var driver = sim.AddCharacter(x - 30, z, player: true);
            Assert.True(sim.Seat(v.Id, driver));
            fleet.Add((v, driver));
        }

        sim.RunSeconds(5);
        Assert.All(fleet, f => Assert.True(f.Item1.Held, "not parked before its order"));
        sim.World.TakeMessages();
        return fleet;
    }

    static void Order(SimWorld sim, CharacterId driver, Vector3 goal) => sim.Send(tick => new MoveOrder([driver], goal) { Tick = tick });

    /// <summary>
    /// Runs until no vehicle has a goal; the ticks any of them was let go, each counted.
    /// </summary>
    static (int Ticks, int Awake) RunOrders(SimWorld sim, List<(Vehicle V, CharacterId Driver)> fleet, float seconds)
    {
        int ticks = (int)(seconds / sim.World.TickSeconds), awake = 0;
        for (int k = 0; k < ticks; k++)
        {
            sim.Run(1);
            awake += fleet.Count(f => !f.V.Held);
        }

        return (ticks, awake);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(5, false)]
    [InlineData(20, false)]
    [InlineData(5, true)]
    public void OrdersWithNoWayLeaveTheVehiclesParkedAndEachIsTold(int count, bool workers)
    {
        using var sim = Walled(workers);
        var fleet = Manned(sim, count);
        var stood = fleet.Select(f => f.V.Position).ToList();
        for (int round = 0; round < 3; round++)
        {
            foreach (var f in fleet) Order(sim, f.Driver, Nowhere);
            sim.RunClick();
            long began = Stopwatch.GetTimestamp();
            var (ticks, awake) = RunOrders(sim, fleet, 4);
            // A worker's answer comes when it comes: the searches start on the pool's threads, which the suite's other tests share.
            while (workers && Stopwatch.GetElapsedTime(began).TotalSeconds < 120 && fleet.Any(f => f.V.Route.Goal is not null))
            {
                Thread.Sleep(20);
                sim.Run(1);
                awake += fleet.Count(f => !f.V.Held);
            }

            output.WriteLine($"{count} vehicles, round {round}: {Stopwatch.GetElapsedTime(began).TotalMilliseconds / ticks:0.00} ms a tick, answered after {Stopwatch.GetElapsedTime(began).TotalSeconds:0.0} s, awake in {awake} vehicle-ticks");
            Assert.Equal(0, awake);
            Assert.All(fleet, f => Assert.Null(f.V.Route.Goal));
            Assert.Equal(count, sim.World.TakeMessages().Count(m => m.Contains("found no way", StringComparison.Ordinal)));
        }

        for (int i = 0; i < count; i++) Assert.Equal(stood[i], fleet[i].V.Position);
    }

    /// <summary>
    /// An order with a way still sets one off at once after one without, and two runs of it all end the same.
    /// </summary>
    [Fact]
    public void AnOrderWithAWaySetsOffWithinHalfASecondAndARunRepeats()
    {
        (ulong Hash, Vector3 At) Play()
        {
            using var sim = Walled();
            var fleet = Manned(sim, 5);
            foreach (var f in fleet) Order(sim, f.Driver, Nowhere);
            sim.RunSeconds(3);
            var from = fleet[0].V.Position;
            Order(sim, fleet[0].Driver, from + new Vector3(0, 0, 600));
            sim.RunClick();
            sim.RunSeconds(0.5f);
            Assert.False(fleet[0].V.Held);
            Assert.True(fleet[0].V.Speed > 1, $"not off: {fleet[0].V.Speed}");
            sim.RunSeconds(8);
            return (sim.Hash(), fleet[0].V.Position);
        }

        var first = Play();
        Assert.Equal(first, Play());
        output.WriteLine($"ends at {first.At}, hash {first.Hash:x16}");
    }

    /// <summary>
    /// Rock faces as a hill of them has: big ones, lying just under the ground, each reaching over dozens of the scene's tiles.
    /// </summary>
    static IEnumerable<Vector3> Rocks(int count)
    {
        for (int i = 0; i < count; i++)
        {
            float y = SimWorld.Ground + 0.2f + i % 5 * 0.2f, turn = i * 2.4f;
            Vector3 middle = new(i % 7 * 20 - 60, y, i % 11 * 20 - 100);
            for (int k = 0; k < 3; k++)
                yield return middle + 150 * new Vector3(MathF.Sin(turn + k * 2.1f), k * 0.004f, MathF.Cos(turn + k * 2.1f));
        }
    }

    /// <summary>
    /// A wheel's sweep with the triangles it tries counted.
    /// </summary>
    struct Counted(WheelSweep inner) : ISweepHitHandler
    {
        public WheelSweep Inner = inner;
        public int Tried;

        public readonly bool AllowTest(CollidableReference collidable) => Inner.AllowTest(collidable);

        public bool AllowTest(CollidableReference collidable, int child)
        {
            Tried++;
            return Inner.AllowTest(collidable, child);
        }

        public void OnHit(ref float maximumT, float t, in Vector3 location, in Vector3 normal, CollidableReference collidable) =>
            Inner.OnHit(ref maximumT, t, location, normal, collidable);

        public void OnHitAtZeroT(ref float maximumT, CollidableReference collidable) { }
    }

    [Fact]
    public void AWheelAmongBigRocksTriesOnlyThoseUnderIt()
    {
        using var sim = new SimWorld();
        sim.Environment.Grow(Rocks(40));
        var id = sim.Spawn(TestVehicles.Car);
        sim.RunSeconds(3);
        var v = sim.Get(id);
        var physics = sim.Vehicles.Scene!;
        const float Radius = 4, Width = 3, Length = 6;
        var axle = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2);
        var cylinder = new Cylinder(Radius, Width);
        var random = new Random(1);
        int most = 0, hits = 0;
        for (int k = 0; k < 40; k++)
        {
            var from = v.Position with { Y = SimWorld.Ground + Radius + 2 } + new Vector3(random.NextSingle() * 30 - 15, random.NextSingle() * 2, random.NextSingle() * 30 - 15);
            var under = new Counted(physics.Wheel(from, -Vector3.UnitY, Length, Radius, Width, id.Value));
            var every = under;
            (every.Inner.Low, every.Inner.High) = (new(float.MinValue), new(float.MaxValue));
            physics.Simulation.Sweep(cylinder, new RigidPose(from, axle), new BodyVelocity(-Vector3.UnitY), Length, physics.Pool, ref under);
            physics.Simulation.Sweep(cylinder, new RigidPose(from, axle), new BodyVelocity(-Vector3.UnitY), Length, physics.Pool, ref every);

            Assert.Equal(every.Inner.T <= Length, under.Inner.T <= Length);
            if (under.Inner.T <= Length)
            {
                hits++;
                // The same rock face in another tile: its corners round off differently.
                Assert.Equal(every.Inner.T, under.Inner.T, 0.05f);
                Assert.True(Vector3.Distance(every.Inner.Normal, under.Inner.Normal) < 0.02f);
            }

            output.WriteLine($"tried {under.Tried} of {every.Tried}");
            most = Math.Max(most, under.Tried);
        }

        Assert.True(hits > 20, $"{hits} sweeps hit");
        // Forty faces, each two-sided, in the four tiles a wheel may lie over at most, and the ground's own.
        Assert.InRange(most, 1, 40 * 2 * 4 + 40);
    }

    /// <summary>
    /// The figure: five cars driven among the rocks (no bound: a machine's speed).
    /// </summary>
    [Fact]
    public void FiveCarsDrivingAmongRocksTimed()
    {
        using var sim = new SimWorld();
        sim.Environment.Grow(Rocks(40));
        var fleet = Manned(sim, 5);
        var starts = fleet.Select(f => f.V.Position).ToList();
        foreach (var f in fleet) Order(sim, f.Driver, f.V.Position + new Vector3(0, 0, 700));
        sim.RunClick();
        sim.Run(5);    // past what is done once
        long began = Stopwatch.GetTimestamp();
        sim.Run(150);
        output.WriteLine($"{Stopwatch.GetElapsedTime(began).TotalMilliseconds / 150:0.00} ms a tick; ends " +
            string.Join(" ", fleet.Select(f => $"({f.V.Position.X:0.0},{f.V.Position.Z:0.0})")));
        Assert.All(fleet.Zip(starts), f => Assert.True(Vector3.Distance(f.First.V.Position, f.Second) > 100));
    }
}
