using System.Numerics;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Network;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// The three snapshot extras across the wire: what comes back is what was sent, and nothing else gets through.
/// </summary>
public class CodecTests
{
    [Fact]
    public void EveryRosterFieldSentComesBack()
    {
        var one = new CharacterId(7, 3);
        var sent = Wires.Cart(5) with
        {
            Owner = 3, Held = true, Broken = true, Destroyed = true, Burning = true, Down = true, Recoverable = true, Ordered = true, Steered = true,
            LightsOff = true, LampsDead = true, Dry = true, Refuelable = true, SpeedLimit = SpeedLimit.Quarter, CombatStance = CombatStance.Off,
            Items = 300, Riders = [one, CharacterId.None], Passive = [true, false],
            Stores = [new StoreView(VehicleInventories.Key(new VehicleId(5), 0), false, 8, 6, 12, 90.5f), new StoreView(VehicleAmmo.Key(new VehicleId(5)), true, 4, 4, 2, 3)],
            BrokeTick = 1L << 40, BlastTick = 77, WreckedTick = 76, BlastPoint = new Vector3(1, 2, 3),
        };

        var read = Assert.Single(Wires.Across(new VehicleViews([sent])).All);

        Assert.Equal(sent.Id, read.Id);
        Assert.Equal(sent.Definition.Id, read.Definition.Id);
        Assert.Equal(3, read.Owner);
        Assert.True(read is { Held: true, Broken: true, Destroyed: true, Burning: true, Down: true, Recoverable: true, Ordered: true, Steered: true });
        Assert.True(read is { LightsOff: true, LampsDead: true, Dry: true, Refuelable: true, SpeedLimit: SpeedLimit.Quarter, CombatStance: CombatStance.Off });
        Assert.Equal(300, read.Items);
        Assert.Equal(sent.Riders, read.Riders);
        Assert.Equal(sent.Passive, read.Passive);
        Assert.Equal(sent.Stores, read.Stores);
        Assert.Equal((sent.BrokeTick, sent.BlastTick, sent.WreckedTick, sent.BlastPoint), (read.BrokeTick, read.BlastTick, read.WreckedTick, read.BlastPoint));
    }

    [Fact]
    public void EachFlagComesBackAlone()
    {
        var none = Wires.Cart(1);
        VehicleSnapshot[] each =
        [
            none with { Held = true }, none with { Broken = true }, none with { Destroyed = true }, none with { Burning = true },
            none with { Down = true }, none with { Recoverable = true }, none with { Ordered = true }, none with { Steered = true },
            none with { LightsOff = true }, none with { LampsDead = true }, none with { Dry = true }, none with { Refuelable = true },
        ];
        static bool[] Flags(VehicleSnapshot v) =>
            [v.Held, v.Broken, v.Destroyed, v.Burning, v.Down, v.Recoverable, v.Ordered, v.Steered, v.LightsOff, v.LampsDead, v.Dry, v.Refuelable];

        foreach (var sent in each) Assert.Equal(Flags(sent), Flags(Assert.Single(Wires.Across(new VehicleViews([sent])).All)));
    }

    [Fact]
    public void TheRosterReadIsOfAJoinedPlayersGameAndNobodyOwnsByDefault()
    {
        var read = Wires.Across(new VehicleViews([Wires.Cart(1)]));
        Assert.Equal(VehicleRole.Remote, read.Role);
        Assert.Equal(-1, read.All[0].Owner);
    }

    [Theory]
    [InlineData(1f, true)]
    [InlineData(0.9999999f, false)]
    [InlineData(0.999999f, false)]
    [InlineData(0f, false)]
    public void HealthJustUnderFullStaysUnderFull(float health, bool whole)
    {
        var read = Wires.Across(new VehicleGauges([new VehicleGauge(new VehicleId(1), health, 0)], false, 1));
        Assert.Equal(whole, read.All[0].Health >= 1);
    }

    [Fact]
    public void EveryGaugeSentComesBack()
    {
        var gauge = new VehicleGauge(new VehicleId(9), 0.25f, 1234)
        {
            Fuel = 12.3f, FuelCargo = 45.6f, Litres = [1.5f, 0, 200], FuelRate = 7.2f, FuelPer100Km = 0, ElectricAsked = 3.4f, ElectricLoad = 2.1f,
            EngineLoad = 0.55f, AmmoItems = 3, AmmoRounds = 300, AmmoFill = 0.25f, Watts = 450,
            Stations =
            [
                new StationGauge(true, false, true, new CharacterId(4, 2), new CharacterId(5, 1),
                    [new WeaponGauge(WeaponStatus.Reloading, 12, 30), new WeaponGauge(WeaponStatus.NoOperator, -1, -1)]),
                new StationGauge(false, true, false, CharacterId.None, CharacterId.None, []),
            ],
        };
        var bare = new VehicleGauge(new VehicleId(10), 1, 0);

        var read = Wires.Across(new VehicleGauges([gauge, bare], true, 0.5f));

        Assert.Equal((true, 0.5f), (read.Night, read.Daylight));
        var (a, b) = (read.All[0], read.All[1]);
        Assert.Equal(gauge.Id, a.Id);
        Assert.Equal(0.25f, a.Health, 4);
        Assert.Equal((1234f, 12.3f, 45.6f, 7.2f, 0f), (a.Load, a.Fuel, a.FuelCargo, a.FuelRate, a.FuelPer100Km));
        Assert.Equal(gauge.Litres, a.Litres);
        Assert.Equal((3.4f, 2.1f, 0.55f, 3, 300, 450f), (a.ElectricAsked, a.ElectricLoad, a.EngineLoad, a.AmmoItems, a.AmmoRounds, a.Watts));
        Assert.Equal(0.25f, a.AmmoFill);
        Assert.Equal(2, a.Stations.Length);
        for (int i = 0; i < 2; i++)
        {
            var (s, t) = (gauge.Stations[i], a.Stations[i]);
            Assert.Equal((s.Worked, s.Unpowered, s.Bears, s.Target, s.Ordered), (t.Worked, t.Unpowered, t.Bears, t.Target, t.Ordered));
            Assert.Equal(s.Weapons, t.Weapons);
        }

        // None of what has no value gets one.
        Assert.Equal((-1f, -1f, (float?)null), (b.FuelRate, b.FuelPer100Km, b.AmmoFill));
        Assert.Empty(b.Stations);
    }

    [Fact]
    public void EveryMotionPartSentComesBack()
    {
        var sent = new VehicleMotion(new VehicleId(9), Vector3.One, Quaternion.Identity, 1, [])
        {
            EngineOn = true, EngineAge = 1.23f, Throttle = -0.5f, HornTick = 1L << 40, Angles = [[1.5f, -0.25f], [], [7]],
            Course = new SteeredCourse(Vector2.Normalize(new Vector2(1, 2)), new Vector2(-1, 0)) { Power = 0.5f },
        };

        var read = Assert.Single(Wires.Across(new VehicleMotions([sent])).All);

        Assert.Equal((true, 1.2f, -0.5f, 1L << 40), (read.EngineOn, read.EngineAge, read.Throttle, read.HornTick));
        Assert.Equal(3, read.Angles.Length);
        Assert.Equal(1.5f, read.Angles[0][0], 0.0001f);
        Assert.Equal(-0.25f, read.Angles[0][1], 0.0001f);
        Assert.Empty(read.Angles[1]);
        Assert.Equal(7 - MathF.Tau, read.Angles[2][0], 0.0001f);
        var course = Assert.NotNull(read.Course);
        Assert.Equal(0, Vector2.Distance(sent.Course!.Value.SetsOff, course.SetsOff), 0.001f);
        Assert.Equal(0, Vector2.Distance(sent.Course.Value.EndsUp, course.EndsUp), 0.001f);
        Assert.Equal(0.5f, course.Power);

        // A vehicle with none of them: only their flags' byte.
        var bare = Assert.Single(Wires.Across(new VehicleMotions([new VehicleMotion(new VehicleId(1), Vector3.Zero, Quaternion.Identity, 0, [])])).All);
        Assert.Equal((false, 0f, 0f, -1L, (SteeredCourse?)null), (bare.EngineOn, bare.EngineAge, bare.Throttle, bare.HornTick, bare.Course));
        Assert.Empty(bare.Angles);
    }

    [Fact]
    public void AnEnginesAgeStopsAtTwoSeconds()
    {
        byte[] At(float age) => Wires.Bytes(Wires.Motions,
            new VehicleMotions([new VehicleMotion(new VehicleId(1), Vector3.Zero, Quaternion.Identity, 0, []) { EngineOn = true, EngineAge = age }]));
        Assert.Equal(At(2), At(5000));
        Assert.NotEqual(At(2), At(1));
    }

    [Fact]
    public void AMotionComesBackWithinItsSteps()
    {
        var sent = new VehicleMotion(new VehicleId(9), new Vector3(12345.67f, -3.25f, 99999.5f),
            Quaternion.CreateFromYawPitchRoll(2.5f, 0.3f, -0.2f), -123.4f,
            [new WheelView(-0.6f, -1.5f, 2.34f) { Grounded = true, Ground = GroundType.Dirt }, new WheelView(0.6f, 6.2f, -1) { Spinning = true, Ground = GroundType.Grass }]);

        var read = Assert.Single(Wires.Across(new VehicleMotions([sent])).All);

        Assert.Equal(sent.Id, read.Id);
        Assert.Equal(sent.Position, read.Position);
        Assert.True(MathF.Abs(Quaternion.Dot(sent.Rotation, read.Rotation)) > 0.99999f);
        Assert.Equal(sent.Speed, read.Speed, 0.051f);
        Assert.Equal(sent.Wheels.Length, read.Wheels.Length);
        for (int w = 0; w < sent.Wheels.Length; w++)
        {
            var (a, b) = (sent.Wheels[w], read.Wheels[w]);
            Assert.Equal(a.Steer, b.Steer, 0.0001f);
            Assert.Equal(0, MathF.IEEERemainder(a.Spin - b.Spin, MathF.Tau), 0.0001f);
            Assert.Equal(a.Drop, b.Drop, 0.0051f);
            Assert.Equal((a.Grounded, a.Spinning, a.Ground), (b.Grounded, b.Spinning, b.Ground));
        }
    }

    [Fact]
    public void NumbersThatAreNotFiniteAreNeverWritten()
    {
        const float nan = float.NaN, endless = float.PositiveInfinity;
        var views = Wires.Across(new VehicleViews([Wires.Cart(1) with
        {
            BlastTick = 1, BlastPoint = new Vector3(nan, endless, 0),
            Stores = [new StoreView("s", false, 1, 1, 0, endless)],
        }]));
        var gauge = Assert.Single(Wires.Across(new VehicleGauges([new VehicleGauge(new VehicleId(1), nan, nan)
        {
            Fuel = endless, Litres = [nan], FuelRate = nan, AmmoFill = endless, ElectricLoad = nan,
        }], false, nan)).All);
        Assert.Equal((0f, 0f, 0f, 0f, 0f), (gauge.Health, gauge.Load, gauge.Fuel, gauge.Litres[0], gauge.ElectricLoad));
        var motion = Assert.Single(Wires.Across(new VehicleMotions([new VehicleMotion(new VehicleId(1), new Vector3(nan, -endless, 1),
            new Quaternion(nan, 0, 0, 1), nan, [new WheelView(nan, endless, nan)])])).All);

        // The readers refuse a number that is not finite, so reading at all shows none was written.
        var v = Assert.Single(views.All);
        Assert.Equal((new Vector3(0, 0, 0), 0f), (v.BlastPoint, v.Stores[0].Weight));
        Assert.Equal((new Vector3(0, 0, 1), Quaternion.Identity, 0f), (motion.Position, motion.Rotation, motion.Speed));
        Assert.Equal((0f, 0f, 0f), (motion.Wheels[0].Steer, motion.Wheels[0].Spin, motion.Wheels[0].Drop));
    }

    /// <summary>
    /// Two vehicles with everything a roster holds, their motions and their gauges.
    /// </summary>
    static (byte[] Roster, byte[] Motions, byte[] Gauges) All()
    {
        var cart = Wires.Cart(1) with
        {
            Riders = [new CharacterId(2, 1), CharacterId.None], Passive = [false, false], BlastTick = 4, BlastPoint = Vector3.One,
            Stores = [new StoreView("vehicle-inventory:1", false, 2, 2, 1, 5)],
            Taps = [new FuelTap(true, false, true)],
            Stations = [new StationView([], false, false, false, false, [-1]) { Weapons = [new WeaponView(true, true, WeaponStatus.Ready, -1, -1)] }],
        };
        VehicleMotion Motion(int id) => new(new VehicleId(id), Vector3.One, Quaternion.Identity, 3, [new WheelView(0, 1, 0), new WheelView(0, 2, 0)])
        {
            EngineOn = true, Throttle = 1, HornTick = 300, Angles = [[1, 2]], Course = new SteeredCourse(Vector2.UnitY, Vector2.UnitY),
        };
        VehicleGauge Gauge(int id) => new(new VehicleId(id), 0.5f, 200)
        {
            Litres = [3], AmmoFill = 1,
            Stations = [new StationGauge(true, false, false, new CharacterId(1, 1), new CharacterId(1, 1), [new WeaponGauge(WeaponStatus.Ready, 1, 2)])],
        };
        return (Wires.Bytes(Wires.Roster, new VehicleViews([cart, Wires.Cart(2)])), Wires.Bytes(Wires.Motions, new VehicleMotions([Motion(1), Motion(2)])),
            Wires.Bytes(Wires.Gauges, new VehicleGauges([Gauge(1), Gauge(2)], true, 1)));
    }

    [Fact]
    public void BytesCutShortThrow()
    {
        var (roster, motions, gauges) = All();
        Wires.Read(Wires.Roster, roster);
        Wires.Read(Wires.Motions, motions);
        Wires.Read(Wires.Gauges, gauges);
        for (int n = 0; n < gauges.Length; n++) Assert.ThrowsAny<Exception>(() => Wires.Read(Wires.Gauges, gauges[..n]));
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Gauges, [.. gauges, 0]));
        for (int n = 0; n < roster.Length; n++) Assert.ThrowsAny<Exception>(() => Wires.Read(Wires.Roster, roster[..n]));
        for (int n = 0; n < motions.Length; n++) Assert.ThrowsAny<Exception>(() => Wires.Read(Wires.Motions, motions[..n]));
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Roster, [.. roster, 0]));
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Motions, [.. motions, 0]));
    }

    [Fact]
    public void RandomBytesThrow()
    {
        var random = new Random(1);
        for (int i = 0; i < 4000; i++)
        {
            var bytes = new byte[random.Next(3, 200)];
            random.NextBytes(bytes);
            // Past the format and the count, so the fields behind them are read too.
            if (i % 2 == 0) (bytes[0], bytes[1]) = (2, 3);
            Assert.ThrowsAny<Exception>(() => Wires.Read(Wires.Roster, bytes));
            if (i % 2 == 0) bytes[0] = 3;
            Assert.ThrowsAny<Exception>(() => Wires.Read(Wires.Motions, bytes));
            if (i % 2 == 0) (bytes[0], bytes[1], bytes[2]) = (1, 16, 3);
            Assert.ThrowsAny<Exception>(() => Wires.Read(Wires.Gauges, bytes));
        }
    }

    /// <summary>
    /// One vehicle of a roster up to its seats, then what the test writes.
    /// </summary>
    static byte[] Vehicle(Action<BinaryWriter> rest)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)2);
        writer.Write7BitEncodedInt(1);
        writer.Write7BitEncodedInt(1);
        writer.Write(TestVehicles.Cart);
        writer.Write7BitEncodedInt(0);
        writer.Write((ushort)0);
        writer.Write7BitEncodedInt(0);
        rest(writer);
        return stream.ToArray();
    }

    static void Empty(BinaryWriter w, int seats = 0, int stores = 0, int extension = 0, int fitted = 0, int taps = 0, int builtIn = 0,
        int stations = 0, int weapons = 0, int key = 1, byte limit = 0, byte stance = 0, byte tap = 0, byte weapon = 0)
    {
        w.Write7BitEncodedInt(seats);
        for (int s = 0; s < seats; s++) w.Write(false);
        w.Write7BitEncodedInt(stores);
        for (int s = 0; s < stores; s++)
        {
            w.Write("k");
            w.Write7BitEncodedInt(1);
            w.Write7BitEncodedInt(1);
            w.Write7BitEncodedInt(0);
            w.Write(0f);
        }

        w.Write(-1L);
        w.Write(-1L);
        w.Write(-1L);
        w.Write7BitEncodedInt(fitted);
        for (int s = 0; s < fitted; s++)
        {
            w.Write(new string('s', key));
            w.Write(new string('c', key));
        }

        w.Write(limit);
        w.Write(stance);
        foreach (int count in new[] { taps, builtIn })
        {
            w.Write7BitEncodedInt(count);
            for (int s = 0; s < count; s++) w.Write(tap);
        }

        w.Write7BitEncodedInt(stations);
        for (int s = 0; s < stations; s++)
        {
            w.Write7BitEncodedInt(weapons);
            for (int k = 0; k < weapons; k++) w.Write(weapon);
        }

        w.Write7BitEncodedInt(extension);
    }

    [Fact]
    public void CountsOverTheirLimitsThrow()
    {
        Wires.Read(Wires.Roster, Vehicle(w => Empty(w, seats: 64, stores: 16)));
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Roster, Vehicle(w => Empty(w, seats: 65))));
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Roster, Vehicle(w => Empty(w, stores: 17))));
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Roster, Vehicle(w => Empty(w, extension: int.MaxValue))));
        Wires.Read(Wires.Roster, Vehicle(w => Empty(w, fitted: 64, taps: 32, builtIn: 32, stations: 32, weapons: 32, key: 128, limit: 2, stance: 1, tap: 7, weapon: 3)));
        foreach (var over in new Action<BinaryWriter>[]
        {
            w => Empty(w, fitted: 65), w => Empty(w, fitted: 1, key: 129), w => Empty(w, fitted: 1, key: 0), w => Empty(w, taps: 33),
            w => Empty(w, builtIn: 33), w => Empty(w, stations: 33), w => Empty(w, stations: 1, weapons: 33), w => Empty(w, limit: 200),
            w => Empty(w, stance: 200), w => Empty(w, taps: 1, tap: 8), w => Empty(w, stations: 1, weapons: 1, weapon: 4),
        })
            Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Roster, Vehicle(over)));

        // The gauges' lists, each with one more than it may have.
        static VehicleGauge One(int litres = 0, int stations = 0, int weapons = 0) => new(new VehicleId(1), 1, 0)
        {
            Litres = new float[litres],
            Stations = [.. Enumerable.Repeat(new StationGauge(false, false, false, CharacterId.None, CharacterId.None, new WeaponGauge[weapons]), stations)],
        };
        var most = Wires.Across(new VehicleGauges([One(33, 33, 33)], false, 1)).All[0];
        Assert.Equal((32, 32, 32), (most.Litres.Length, most.Stations.Length, most.Stations[0].Weapons.Length));
        // Lists that are all there but for their count.
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Roster, [1, 0x81, 0x20]));
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Motions, [0x81, 0x20]));
        var wheels = new VehicleMotion(new VehicleId(1), Vector3.Zero, Quaternion.Identity, 0, new WheelView[64]);
        var bytes = Wires.Bytes(Wires.Motions, new VehicleMotions([wheels]));
        const int WheelCount = 1 + 1 + 12 + 8 + 2;
        Assert.Equal(64, bytes[WheelCount]);
        bytes[WheelCount] = 65;
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Motions, [.. bytes, .. new byte[7]]));
    }

    [Fact]
    public void AnExtensionBlockIsSkipped()
    {
        var bytes = Vehicle(w =>
        {
            Empty(w, extension: 3);
            w.Write(new byte[] { 9, 9, 9 });
        });
        Assert.Single(Wires.Read(Wires.Roster, bytes).All);
    }

    [Fact]
    public void AMotionThatIsNoPoseThrows()
    {
        var bytes = Wires.Bytes(Wires.Motions, new VehicleMotions([new VehicleMotion(new VehicleId(1), Vector3.Zero, Quaternion.Identity, 0, [])]));
        const int Position = 2, Rotation = Position + 12;

        var endless = (byte[])bytes.Clone();
        BitConverter.GetBytes(float.NaN).CopyTo(endless, Position);
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Motions, endless));

        var flat = (byte[])bytes.Clone();
        Array.Clear(flat, Rotation, 8);
        Assert.Throws<InvalidDataException>(() => Wires.Read(Wires.Motions, flat));
    }

    [Fact]
    public void AVehicleOfAnUnknownDefinitionIsLeftOutAndTheRestRead()
    {
        var stranger = Wires.Cart(1) with { Definition = TestVehicles.CartDefinition with { Id = "no-such-pack" } };
        var read = Wires.Across(new VehicleViews([stranger, Wires.Cart(2)]));
        Assert.Equal(new VehicleId(2), Assert.Single(read.All).Id);
    }

    [Fact]
    public void TheClientsDefinitionIsItsOwnStockedOneAndTheSameEachTime()
    {
        var codec = new RosterCodec(TestVehicles.All, TestVehicles.Components);
        var bytes = Wires.Bytes(codec, new VehicleViews([Wires.Cart(1)]));
        var first = Wires.Read(codec, bytes).All[0].Definition;
        Assert.Equal(TestVehicles.Cart, first.Id);
        Assert.Same(first, Wires.Read(codec, bytes).All[0].Definition);
    }
}
