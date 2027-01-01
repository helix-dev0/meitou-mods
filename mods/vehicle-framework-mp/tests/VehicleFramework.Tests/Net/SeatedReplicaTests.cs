using HarmonyLib;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Replication;
using VehicleFramework.Display;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// What a joined player's game plays for those a moving vehicle carries: the engine's own replica animations over a server's frames,
/// with the framework's patch on them (<see cref="SeatedReplicas"/>).
/// </summary>
public sealed class SeatedReplicaTests : IDisposable
{
    const string SeatClip = "sitting chair", DrivingClip = "driving", Walking = "test-walking", Swinging = "test-swinging";

    static readonly Dictionary<string, VehicleDefinition> Quick = new(TestVehicles.All)
    {
        [TestVehicles.Puller] = TestVehicles.PullerDefinition with
        {
            Power = VehiclePower.Manual() with { ManualWatts = new(TestVehicles.StrongWatts, TestVehicles.StrongWatts) },
        },
    };

    readonly Harmony _harmony = new(nameof(SeatedReplicaTests));

    public SeatedReplicaTests() => Assert.Null(SeatedReplicas.Patch(_harmony));

    public void Dispose() => _harmony.UnpatchAll(_harmony.Id);

    /// <summary>
    /// The seats' two clips, a walk (its legs and its arms) and an idle.
    /// </summary>
    static (AnimationLibrary Library, AnimationLengths Lengths) Clips()
    {
        const uint NewRecord = 0x10;
        var file = new FcsFile();
        FcsRecord Add(string name, string layer)
        {
            var record = new FcsRecord { StringId = name, Name = name, RecordType = FcsRecordType.Animation, Flags = NewRecord };
            record.Strings["layer"] = layer;
            record.Strings["anim name"] = name;
            record.Bools["loop"] = true;
            record.Floats["L leg damage max"] = record.Floats["R leg damage max"] = 100;
            file.Records.Add(record);
            return record;
        }

        Add(SeatClip, "all");
        Add(DrivingClip, "all");
        Add("test-idle", "all").Bools["idle"] = true;
        Add(Walking, "lower").Floats["move speed"] = 20;
        Add(Swinging, "upper").Floats["move speed"] = 20;
        var db = new Meitou.Data.GameDatabase();
        db.Apply(file, "test.mod");
        return (AnimationLibrary.FromDatabase(db), new AnimationLengths());
    }

    /// <summary>
    /// A server's world and a joined player's animations of it, fed a frame every other tick.
    /// </summary>
    sealed class Joined : IDisposable
    {
        readonly ReplicaAnimations _animations;
        WorldSnapshot? _before;

        public SimWorld Server { get; }
        public WorldSnapshot Shown { get; private set; } = WorldSnapshot.Empty;

        public Joined()
        {
            var (library, lengths) = Clips();
            Server = new SimWorld(definitions: Quick, animation: new AnimationSystem(library, lengths), server: new ServerScaling(), publish: true);
            _animations = new ReplicaAnimations(library, lengths, null);
        }

        public void Run(float seconds)
        {
            for (int i = 0; i < seconds * 15; i++)
            {
                Server.World.RunTick(publish: false);
                Server.World.RunTick(publish: true);
                var now = Server.World.Snapshot with { Extras = Wires.Joined(Server, Quick).Extras };
                Shown = _animations.Take(now, _before ?? now);
                _before = now;
            }
        }

        public string[] Plays(CharacterId id) =>
            [.. Shown.Characters.Single(c => c.Id == id).Animations.Where(a => a.Weight > 0.01f).Select(a => a.Name).Order()];

        public void Dispose() => Server.Dispose();
    }

    [Fact]
    public void RidersOfAMovingCarSitAndSoDoThoseWhoStop()
    {
        using var joined = new Joined();
        var sim = joined.Server;
        var car = sim.Spawn(TestVehicles.Car);
        var driver = sim.AddCharacter(-30, 0, player: true);
        var passenger = sim.AddCharacter(30, 0, player: true);
        Assert.True(sim.Seat(car, driver));
        Assert.True(sim.Seat(car, passenger, 1));
        joined.Run(1);
        Assert.Equal([SeatClip], joined.Plays(passenger));

        sim.Vehicles.DriveTo(car, new(0, SimWorld.Ground, 5000));
        joined.Run(6);
        Assert.True(sim.Get(car).GroundSpeed > 20, $"the car is meant to be under way, at {sim.Get(car).GroundSpeed}");
        Assert.Equal([DrivingClip], joined.Plays(driver));
        Assert.Equal([SeatClip], joined.Plays(passenger));
    }

    [Fact]
    public void ThePullerAndOneOnFootStillWalkAndWhoGetsOutWalksAgain()
    {
        using var joined = new Joined();
        var sim = joined.Server;
        var cart = sim.Spawn(TestVehicles.Puller);
        var puller = sim.AddCharacter(-30, 0, player: true);
        var passenger = sim.AddCharacter(30, 0, player: true);
        var walker = sim.AddCharacter(300, 0, player: true);
        Assert.True(sim.Seat(cart, puller));
        Assert.True(sim.Seat(cart, passenger, 1));
        sim.Vehicles.DriveTo(cart, new(0, SimWorld.Ground, 5000));
        sim.InTick(world => world.GiveOrder(walker, TaskType.MoveCusOrdered, point: new(300, SimWorld.Ground, 5000)));
        joined.Run(6);
        Assert.True(sim.Get(cart).GroundSpeed > 5, $"the cart is meant to be under way, at {sim.Get(cart).GroundSpeed}");
        Assert.Equal([SeatClip], joined.Plays(passenger));
        Assert.Equal([Swinging, Walking], joined.Plays(puller));
        Assert.Equal([Swinging, Walking], joined.Plays(walker));

        sim.InTick(world => Assert.True(sim.Vehicles.Unseat(world, passenger)));
        sim.InTick(world => world.GiveOrder(passenger, TaskType.MoveCusOrdered, point: new(-300, SimWorld.Ground, 5000)));
        joined.Run(3);
        Assert.Equal([Swinging, Walking], joined.Plays(passenger));
    }
}
