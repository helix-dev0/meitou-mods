using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Items;
using Meitou.Simulation.Network;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// The framework's commands that cross from a joined player's game (<see cref="CommandCodecs"/>, <see cref="VehicleNet.Commands"/>), and that
/// nothing a game can put in them does harm.
/// </summary>
public class CommandTests
{
    static readonly VehicleId Cart = new(7);
    static readonly CharacterId[] Two = [new(3, 1), new(40_000, -5)];

    /// <summary>
    /// The registered types as the engine holds them.
    /// </summary>
    static ModCommands Registered()
    {
        var commands = new ModCommands();
        foreach (var crossing in VehicleNet.Commands) commands.Add(crossing.Entry(VehicleFrameworkMod.Id));
        return commands;
    }

    static T Across<T>(T command, int seat = 2) where T : SimCommand
    {
        var commands = Registered();
        Assert.True(commands.TryDecode(commands.Encode(command), seat, out var read));
        return Assert.IsType<T>(read);
    }

    [Fact]
    public void EachOrderComesBackForItsTickAndItsConnectionsSeat()
    {
        var board = Across(new BoardOrder(Two, Cart) { SeatIndex = 1, Tick = 90, Seat = 5 });
        Assert.Equal((Cart, 1, 90L, 2), (board.Vehicle, board.SeatIndex, board.Tick, board.Seat));
        Assert.Equal(Two, board.Characters);
        Assert.Equal(-1, Across(new BoardOrder(Two, Cart) { Tick = 1 }).SeatIndex);

        var put = Across(new SeatBodyOrder(Two, Cart, 1) { Tick = 91 });
        Assert.Equal((Cart, 1, 91L), (put.Vehicle, put.SeatIndex, put.Tick));
        Assert.Equal(Two, put.Characters);

        var leave = Across(new LeaveVehicleOrder(Two) { Tick = 92 });
        Assert.Equal(Two, leave.Characters);
        Assert.Equal(92, leave.Tick);

        var repair = Across(new RepairVehicleOrder(Two, Cart) { Tick = 93 });
        Assert.Equal((Cart, 93L), (repair.Vehicle, repair.Tick));
        Assert.Equal(Two, repair.Characters);

        var recover = Across(new RecoverVehicle(Cart) { At = new Vector3(5, 6, 7), Tick = 94 });
        Assert.Equal((Cart, 94L), (recover.Vehicle, recover.Tick));
        Assert.Null(recover.At);

        var pick = Across(new PickUpVehicleOrder(Two[1], Cart) { Tick = 95 });
        Assert.Equal((Two[1], Cart, 95L, 2), (pick.Character, pick.Vehicle, pick.Tick, pick.Seat));

        var breakIn = Across(new BreakInOrder(Two, Cart) { Tick = 96, Seat = 5 });
        Assert.Equal((Cart, 96L, 2), (breakIn.Vehicle, breakIn.Tick, breakIn.Seat));
        Assert.Equal(Two, breakIn.Characters);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(1000, 64)]
    public void ABreakInCrossesWithUpTo64AndToNobodyNotAtAll(int sent, int read)
    {
        var commands = Registered();
        var who = Enumerable.Range(0, sent).Select(i => new CharacterId(i, 1)).ToArray();
        bool taken = commands.TryDecode(commands.Encode(new BreakInOrder(who, Cart) { Tick = 1 }), 1, out var command);

        Assert.Equal(read > 0, taken);
        if (taken) Assert.Equal(who[..read], Assert.IsType<BreakInOrder>(command).Characters);
    }

    [Fact]
    public void EachSwitchAndJobComesBackForItsTickAndItsConnectionsSeat()
    {
        var refuel = Across(new RefuelVehicleOrder(Two, Cart) { Tick = 90, Seat = 5 });
        Assert.Equal((Cart, 90L, 2), (refuel.Vehicle, refuel.Tick, refuel.Seat));
        Assert.Equal(Two, refuel.Characters);
        Assert.Equal(Two, Across(new RefuelJobOrder(Two) { Tick = 91 }).Characters);
        Assert.Equal(Two, Across(new EngineerJobOrder(Two) { Tick = 92 }).Characters);

        var job = Across(new SeatJobOrder(Two, Cart, 63) { Tick = 93 });
        Assert.Equal((Cart, 63, 93L), (job.Vehicle, job.SeatIndex, job.Tick));
        Assert.Equal(Two, job.Characters);
        Assert.Equal(SeatJobOrder.Each, Across(new SeatJobOrder(Two, Cart, SeatJobOrder.Each) { Tick = 93 }).SeatIndex);

        var crews = Across(new BoardCrewsOrder([Cart, new VehicleId(9000)]) { Tick = 94 });
        Assert.Equal([Cart, new VehicleId(9000)], crews.Vehicles);
        Assert.Equal((94L, 2), (crews.Tick, crews.Seat));

        Assert.Equal(new StopVehicle(Cart) { Tick = 95, Seat = 2 }, Across(new StopVehicle(Cart) { Tick = 95 }));
        Assert.Equal(new VehicleLightsOrder(Cart, true) { Tick = 96, Seat = 2 }, Across(new VehicleLightsOrder(Cart, true) { Tick = 96 }));
        Assert.Equal(new SetFuelTap(Cart, "rack/tank", FuelSwitch.Takes, true) { Tick = 97, Seat = 2 },
            Across(new SetFuelTap(Cart, "rack/tank", FuelSwitch.Takes, true) { Tick = 97 }));
        Assert.Equal(new SetWeaponSwitch(Cart, "gun-1", 31, WeaponSwitch.AtWill, false) { Tick = 98, Seat = 2 },
            Across(new SetWeaponSwitch(Cart, "gun-1", 31, WeaponSwitch.AtWill, false) { Tick = 98 }));
        Assert.Equal(new SetSpeedLimit(Cart, SpeedLimit.Quarter) { Tick = 99, Seat = 2 }, Across(new SetSpeedLimit(Cart, SpeedLimit.Quarter) { Tick = 99 }));
        Assert.Equal(new SetCombatStance(Cart, CombatStance.Off) { Tick = 100, Seat = 2 }, Across(new SetCombatStance(Cart, CombatStance.Off) { Tick = 100 }));
    }

    /// <summary>
    /// A command's bytes: the vehicle, then what is written.
    /// </summary>
    static Action<BinaryWriter> On(Action<BinaryWriter> rest, int vehicle = 7) => writer =>
    {
        writer.Write7BitEncodedInt(vehicle);
        rest(writer);
    };

    [Fact]
    public void ValuesOutOfBoundsAreNoSwitchOrder()
    {
        var commands = Registered();
        bool Read(string name, Action<BinaryWriter> payload) => commands.TryDecode(Bytes(name, payload), 1, out _);
        static Action<BinaryWriter> Tap(string slot, byte which) => On(w =>
        {
            w.Write(slot);
            w.Write(which);
            w.Write(true);
        });
        static Action<BinaryWriter> Gun(string station, byte index, byte which) => On(w =>
        {
            w.Write(station);
            w.Write(index);
            w.Write(which);
            w.Write(true);
        });
        static Action<BinaryWriter> Of(byte value) => On(w => w.Write(value));

        Assert.True(Read("tap", Tap("s", 2)));
        Assert.True(Read("tap", Tap(new string('s', 128), 0)));
        Assert.False(Read("tap", Tap("s", 3)));
        Assert.False(Read("tap", Tap("", 0)));
        Assert.False(Read("tap", Tap(new string('s', 129), 0)));
        Assert.True(Read("weapon", Gun("g", 31, 1)));
        Assert.False(Read("weapon", Gun("g", 32, 1)));
        Assert.False(Read("weapon", Gun("g", 0, 2)));
        Assert.False(Read("weapon", Gun("", 0, 0)));
        Assert.True(Read("speed", Of(2)));
        Assert.False(Read("speed", Of(3)));
        Assert.True(Read("stance", Of(2)));
        Assert.False(Read("stance", Of(3)));
        Assert.False(Read("stop", On(_ => { }, vehicle: 0)));
        Assert.False(Read("lights", On(w => w.Write(true), vehicle: -1)));

        static Action<BinaryWriter> Crews(int count) => w =>
        {
            w.Write7BitEncodedInt(count);
            for (int i = 0; i < Math.Clamp(count, 0, 70); i++) w.Write7BitEncodedInt(i + 1);
        };
        Assert.True(Read("crews", Crews(64)));
        Assert.False(Read("crews", Crews(65)));
        Assert.False(Read("crews", Crews(0)));
        Assert.False(Read("crews", Crews(-1)));
    }

    [Fact]
    public void AServerTakesNoSwitchOfWhatNoVehicleHas()
    {
        using var clans = new Clans();
        var commands = Registered();
        bool Takes(SimCommand command) => commands.Allows(clans.Sim.World, command with { Seat = Clans.SeatA });

        Assert.True(Takes(new SetWeaponSwitch(Cart, "g", 0, WeaponSwitch.Armed, true) { Tick = 1 }));
        Assert.False(Takes(new SetWeaponSwitch(Cart, "g", -1, WeaponSwitch.Armed, true) { Tick = 1 }));
        Assert.False(Takes(new SetWeaponSwitch(Cart, "g", 0, (WeaponSwitch)7, true) { Tick = 1 }));
        Assert.False(Takes(new SetFuelTap(Cart, "", FuelSwitch.Use, true) { Tick = 1 }));
        Assert.False(Takes(new SetFuelTap(Cart, "s", (FuelSwitch)7, true) { Tick = 1 }));
        Assert.False(Takes(new SetSpeedLimit(Cart, (SpeedLimit)9) { Tick = 1 }));
        Assert.False(Takes(new SetCombatStance(Cart, (CombatStance)9) { Tick = 1 }));
        Assert.False(Takes(new StopVehicle(VehicleId.None) { Tick = 1 }));
        Assert.False(Takes(new VehicleLightsOrder(VehicleId.None, true) { Tick = 1 }));
        Assert.False(Takes(new SeatJobOrder(Two, Cart, -2) { Tick = 1 }));
        Assert.False(Takes(new SeatJobOrder(Two, Cart, 64) { Tick = 1 }));
        Assert.False(Takes(new RefuelVehicleOrder([], Cart) { Tick = 1 }));
        Assert.False(Takes(new RefuelJobOrder([]) { Tick = 1 }));
        Assert.False(Takes(new BoardCrewsOrder([]) { Tick = 1 }));
    }

    [Theory]
    [InlineData("stop", false)]
    [InlineData("lights", false)]
    [InlineData("tap", false)]
    [InlineData("weapon", false)]
    [InlineData("speed", false)]
    [InlineData("stance", false)]
    [InlineData("lights", true)]
    [InlineData("tap", true)]
    [InlineData("weapon", true)]
    [InlineData("speed", true)]
    [InlineData("stance", true)]
    public void AnotherClansSwitchesChangeNothing(string name, bool paused)
    {
        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        // Under way, so that a stop would show.
        clans.Give(Clans.SeatA, tick => new MoveOrder([puller], new Vector3(0, SimWorld.Ground, 3000)) { Tick = tick });
        clans.Sim.RunSeconds(1);
        Assert.NotNull(cart.Route.Goal);
        clans.Heard(clans.A);
        SimCommand order = name switch
        {
            "stop" => new StopVehicle(cart.Id) { Tick = 0 },
            "lights" => new VehicleLightsOrder(cart.Id, true) { Tick = 0 },
            "tap" => new SetFuelTap(cart.Id, "tank", FuelSwitch.Use, false) { Tick = 0 },
            "weapon" => new SetWeaponSwitch(cart.Id, "gun", 0, WeaponSwitch.Armed, false) { Tick = 0 },
            "speed" => new SetSpeedLimit(cart.Id, SpeedLimit.Half) { Tick = 0 },
            _ => new SetCombatStance(cart.Id, CombatStance.Off) { Tick = 0 },
        };
        var (hash, save) = (clans.Sim.Hash(), clans.Sim.Save());

        clans.Sim.Send(tick => order with { Tick = tick, Seat = Clans.SeatB });
        if (paused) clans.Sim.World.ApplyPausedInterfaceCommands();
        else clans.Sim.Run(1);

        Assert.Equal(["Hand cart belongs to another clan."], clans.Heard(clans.B));
        Assert.Empty(clans.Heard(clans.A));
        if (paused) Assert.Equal((hash, save.Length), (clans.Sim.Hash(), clans.Sim.Save().Length));
        Assert.Equal((false, SpeedLimit.Max, CombatStance.Auto), (cart.LightsOff, cart.SpeedLimit, cart.CombatStance));
        Assert.NotNull(cart.Route.Goal);
    }

    [Fact]
    public void AnotherClanFlipsNoTapAndNoWeaponSwitchOfACar()
    {
        using var clans = new Clans(definitions: new Dictionary<string, VehicleDefinition>(TestVehicles.All) { [FuelTests.FuelCar] = FuelTests.FuelCarDefinition },
            components: [FuelTests.Thirsty, FuelTests.Tank]);
        var fuelled = clans.Sim.Get(clans.Sim.Spawn(FuelTests.FuelCar));
        var armed = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Car, x: 200));
        clans.Sim.Fit(armed.Id, TestVehicles.RackSlot, TestVehicles.GunRack);
        clans.Sim.Fit(armed.Id, TestVehicles.GunSlot1, TestVehicles.Crossbow);
        foreach (var v in new[] { fuelled, armed }) clans.Sim.Vehicles.SetOwner(clans.Sim.World, v.Id, clans.A.Index);
        clans.Sim.Run(1);
        string station = armed.Stations[0].Id;
        SimCommand Tap() => new SetFuelTap(fuelled.Id, TestVehicles.RackSlot, FuelSwitch.Use, false) { Tick = 0 };
        SimCommand Gun() => new SetWeaponSwitch(armed.Id, station, 0, WeaponSwitch.Armed, false) { Tick = 0 };

        clans.Give(Clans.SeatB, tick => Tap() with { Tick = tick });
        clans.Give(Clans.SeatB, tick => Gun() with { Tick = tick });
        Assert.True(fuelled.Taps[0].Use);
        Assert.True(armed.Stations[0].Weapons[0].Armed);

        clans.Give(Clans.SeatA, tick => Tap() with { Tick = tick });
        clans.Give(Clans.SeatA, tick => Gun() with { Tick = tick });
        Assert.False(fuelled.Taps[0].Use);
        Assert.False(armed.Stations[0].Weapons[0].Armed);
    }

    [Fact]
    public void ItsOwnClansSwitchesDo()
    {
        using var clans = new Clans();
        var (cart, _) = clans.Pulled();
        clans.Give(Clans.SeatA, tick => new VehicleLightsOrder(cart.Id, true) { Tick = tick });
        clans.Give(Clans.SeatA, tick => new SetSpeedLimit(cart.Id, SpeedLimit.Half) { Tick = tick });
        clans.Give(Clans.SeatA, tick => new SetCombatStance(cart.Id, CombatStance.Off) { Tick = tick });
        Assert.Equal((true, SpeedLimit.Half, CombatStance.Off), (cart.LightsOff, cart.SpeedLimit, cart.CombatStance));
        Assert.Empty(clans.Heard(clans.A));
    }

    [Fact]
    public void InstallComponentNeverCrosses()
    {
        Type[] never =
        [
            typeof(InstallComponent), typeof(RemoveComponent), typeof(RefitVehicle), typeof(SpawnVehicle), typeof(SetVehicleFuel), typeof(DamageVehicle),
            typeof(SetVehicleCheat), typeof(SetSpeedControl), typeof(SetClockSpeed),
        ];
        Assert.All(never, type => Assert.False(VehicleNet.Crosses(type), type.Name));
    }

    [Fact]
    public void OnlyTheseOrdersCross()
    {
        Type[] crosses =
        [
            typeof(BoardOrder), typeof(SeatBodyOrder), typeof(LeaveVehicleOrder), typeof(RepairVehicleOrder), typeof(RecoverVehicle), typeof(PickUpVehicleOrder),
            typeof(BreakInOrder),
            typeof(RefuelVehicleOrder), typeof(RefuelJobOrder), typeof(EngineerJobOrder), typeof(SeatJobOrder), typeof(BoardCrewsOrder), typeof(StopVehicle),
            typeof(VehicleLightsOrder), typeof(SetFuelTap), typeof(SetWeaponSwitch), typeof(SetSpeedLimit), typeof(SetCombatStance),
        ];
        var commands = typeof(VehicleSystem).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(SimCommand)) && !t.IsAbstract).ToList();

        Assert.True(commands.Count > 25);
        Assert.Equal(crosses.Select(t => t.Name).Order(), commands.Where(VehicleNet.Crosses).Select(t => t.Name).Order());
        Assert.Equal(crosses, VehicleNet.Commands.Select(c => c.Type));
        Assert.Equal(["board", "put", "leave", "repair", "recover", "pickup", "breakin", "refuel", "refueljob", "engineerjob", "seatjob", "crews", "stop",
            "lights", "tap", "weapon", "speed", "stance"], VehicleNet.Commands.Select(c => c.Entry("mod").Name));
    }

    static byte[] Bytes(string name, Action<BinaryWriter> payload)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(VehicleFrameworkMod.Id + ":" + name);
            writer.Write(1L);
            payload(writer);
        }

        return stream.ToArray();
    }

    static Action<BinaryWriter> Board(int count, int vehicle, int seat, int more = 0) => writer =>
    {
        writer.Write7BitEncodedInt(count);
        for (int i = 0; i < Math.Min(count, 100); i++)
        {
            writer.Write(i);
            writer.Write(1);
        }

        writer.Write7BitEncodedInt(vehicle);
        writer.Write(seat);
        writer.Write(new byte[more]);
    };

    [Theory]
    [InlineData(1, 7, -1, 0, true)]
    [InlineData(64, 7, 63, 0, true)]
    [InlineData(0, 7, 0, 0, false)]
    [InlineData(65, 7, 0, 0, false)]
    [InlineData(int.MaxValue, 7, 0, 0, false)]
    [InlineData(-1, 7, 0, 0, false)]
    [InlineData(1, 0, 0, 0, false)]
    [InlineData(1, -1, 0, 0, false)]
    [InlineData(1, 7, -2, 0, false)]
    [InlineData(1, 7, 64, 0, false)]
    [InlineData(1, 7, 0, 1, false)]
    public void OutOfBoundsBytesAreNoCommand(int count, int vehicle, int seat, int more, bool taken) =>
        Assert.Equal(taken, Registered().TryDecode(Bytes("board", Board(count, vehicle, seat, more)), 1, out _));

    [Fact]
    public void AListTooLongIsSentAsItsFirst64()
    {
        var many = Enumerable.Range(0, 100).Select(i => new CharacterId(i, 1)).ToArray();
        Assert.Equal(many[..64], Across(new LeaveVehicleOrder(many) { Tick = 1 }).Characters);
    }

    [Fact]
    public void AServerTakesNoOrderToNobodyNorForNoVehicle()
    {
        using var clans = new Clans();
        var commands = Registered();
        bool Takes(SimCommand command) => commands.Allows(clans.Sim.World, command with { Seat = Clans.SeatA });

        Assert.True(Takes(new BoardOrder(Two, Cart) { Tick = 1 }));
        Assert.False(Takes(new BoardOrder([], Cart) { Tick = 1 }));
        Assert.False(Takes(new BoardOrder(Two, VehicleId.None) { Tick = 1 }));
        Assert.False(Takes(new SeatBodyOrder(Two, new VehicleId(-4), 0) { Tick = 1 }));
        Assert.False(Takes(new LeaveVehicleOrder([]) { Tick = 1 }));
        Assert.False(Takes(new RepairVehicleOrder(Two, VehicleId.None) { Tick = 1 }));
        Assert.False(Takes(new RecoverVehicle(VehicleId.None) { Tick = 1 }));
        Assert.False(Takes(new PickUpVehicleOrder(Two[0], VehicleId.None) { Tick = 1 }));
    }

    #region Fuzz

    /// <summary>
    /// Random and extreme field values over what exists, and what does not.
    /// </summary>
    sealed class Forger(Random random, IReadOnlyList<CharacterId> named, VehicleId cart, VehicleId car)
    {
        static readonly int[] s_extremes = [int.MinValue, -1_000_000, -2, -1, 0, 1, 2, 63, 64, 1000, int.MaxValue];
        static readonly float[] s_floats = [float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.MaxValue, -float.MaxValue, 1e30f, -1e6f, 0, 1e6f];

        T Of<T>(IReadOnlyList<T> from) => from[random.Next(from.Count)];

        int Number() => random.Next(3) == 0 ? random.Next(-5, 100) : Of(s_extremes);

        CharacterId Id() => random.Next(3) == 0 ? new CharacterId(Number(), Number()) : Of(named);

        CharacterId[] Ids() => [.. Enumerable.Range(0, random.Next(8) == 0 ? 80 : random.Next(4)).Select(_ => Id())];

        VehicleId Vehicle() => random.Next(3) switch { 0 => cart, 1 => car, _ => new VehicleId(Number()) };

        Vector3 Anything() => new(Of(s_floats), Of(s_floats), Of(s_floats));

        /// <summary>
        /// A target the engine's guard lets through: finite, within a million.
        /// </summary>
        Vector3 Ground() => new(Of([-1e6f, -3000, 0, 3000, 1e6f]), SimWorld.Ground, Of([-1e6f, -3000, 0, 3000, 1e6f]));

        string Name() => Of(["", "engine", "rack", "rack/gun-1", "gun-1", "gun", "tank", new string('x', 200)]);

        bool Either() => random.Next(2) == 0;

        public SimCommand Registered() => random.Next(17) switch
        {
            5 => new RefuelVehicleOrder(Ids(), Vehicle()) { Tick = 0 },
            6 => new RefuelJobOrder(Ids()) { Tick = 0 },
            7 => new EngineerJobOrder(Ids()) { Tick = 0 },
            8 => new SeatJobOrder(Ids(), Vehicle(), Number()) { Tick = 0 },
            9 => new BoardCrewsOrder([.. Enumerable.Range(0, random.Next(8) == 0 ? 80 : random.Next(4)).Select(_ => Vehicle())]) { Tick = 0 },
            10 => new StopVehicle(Vehicle()) { Tick = 0 },
            11 => new VehicleLightsOrder(Vehicle(), Either()) { Tick = 0 },
            12 => new SetFuelTap(Vehicle(), Name(), (FuelSwitch)Number(), Either()) { Tick = 0 },
            13 => new SetWeaponSwitch(Vehicle(), Name(), Number(), (WeaponSwitch)Number(), Either()) { Tick = 0 },
            14 => new SetSpeedLimit(Vehicle(), (SpeedLimit)Number()) { Tick = 0 },
            15 => new SetCombatStance(Vehicle(), (CombatStance)Number()) { Tick = 0 },
            0 => new BoardOrder(Ids(), Vehicle()) { SeatIndex = Number(), Tick = 0 },
            1 => new SeatBodyOrder(Ids(), Vehicle(), Number()) { Tick = 0 },
            2 => new LeaveVehicleOrder(Ids()) { Tick = 0 },
            3 => new RepairVehicleOrder(Ids(), Vehicle()) { Tick = 0 },
            4 => new PickUpVehicleOrder(Id(), Vehicle()) { Tick = 0 },
            _ => new RecoverVehicle(Vehicle()) { At = random.Next(2) == 0 ? null : Anything(), Tick = 0 },
        };

        /// <summary>
        /// The engine's own orders that reach the framework's order taker.
        /// </summary>
        public SimCommand Engine() => random.Next(6) switch
        {
            0 => new MoveOrder(Ids(), Ground()) { Tick = 0 },
            1 => new StopCommand(Ids()) { Tick = 0 },
            2 => new AttackOrder(Ids(), Id()) { Tick = 0 },
            3 => new ShootAtOrder(Ids(), Id()) { Tick = 0 },
            4 => new FollowOrder(Ids(), Id()) { Tick = 0 },
            _ => new OpenContainerOrder(Ids(), Of(
            [
                VehicleInventories.Key(Vehicle()), VehicleComponents.Key(Vehicle()), VehicleAmmo.Key(Vehicle()), "vehicle-inventory:", "vehicle-components:x",
                "vehicle-inventory:99999999999999999999:-1", "", null!,
            ])) { Tick = 0 },
        };
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void NothingAJoinedPlayerCanSendThrowsOrTouchesAnothersCart(int seed)
    {
        using var clans = new Clans();
        var (cart, puller) = clans.Pulled();
        // Clan A's car too, with an engine, a tank's rack with mounts and a gun in one.
        var car = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Car, x: -200));
        clans.Sim.Fit(car.Id, TestVehicles.RackSlot, TestVehicles.GunRack);
        clans.Sim.Fit(car.Id, TestVehicles.GunSlot1, TestVehicles.Crossbow);
        clans.Sim.Vehicles.SetOwner(clans.Sim.World, car.Id, clans.A.Index);
        clans.Sim.Run(1);
        var installed = car.Definition.Installed.Select(p => (p.Key, p.Value.Id)).Order().ToArray();
        (bool, SpeedLimit, CombatStance, bool, bool) Switches() => (car.LightsOff, car.SpeedLimit, car.CombatStance,
            car.Stations[0].Weapons[0].Armed, car.Stations[0].Weapons[0].AtWill);
        var switched = Switches();
        var walker = clans.Add(clans.B, 60, 0);
        var carried = clans.Add(clans.B, 70, 0);
        var random = new Random(seed);
        var commands = Registered();
        var forger = new Forger(random, [puller, walker, carried, CharacterId.None], cart.Id, car.Id);
        var world = clans.Sim.World;
        float damage = cart.Damage;

        // Through the wire as the server reads it, and past it: the field values the codecs would refuse, given to the taker as they are.
        void Forge(int[] seats, int times)
        {
            for (int i = 0; i < times; i++)
            {
                var forged = (random.Next(2) == 0 ? forger.Registered() : forger.Engine()) with
                {
                    Tick = world.Tick, Seat = seats[random.Next(seats.Length)],
                };
                if (commands.Of(forged.GetType()) is not null && random.Next(2) == 0)
                {
                    var bytes = commands.Encode(forged);
                    if (commands.TryDecode(bytes, forged.Seat, out var read) && commands.Allows(world, read!)) world.Commands.Enqueue(read!);
                }
                // Past the codec everything but the point a recovery goes to, which it never reads: that one is the server's own to give.
                else world.Commands.Enqueue(forged is RecoverVehicle recover ? recover with { At = null } : forged);

                if (i % 7 == 0) clans.Sim.Run(1);
            }

            clans.Sim.RunSeconds(5);
        }

        Forge([Clans.SeatB, Clans.SeatB, -1, 99, int.MaxValue], 1500);
        Assert.Equal(puller, cart.Riders[0]);
        Assert.Null(cart.Route.Goal);
        Assert.Equal("clan-0", cart.Owner);
        Assert.Equal(damage, cart.Damage);
        Assert.Null(clans.Seat(Clans.SeatB).OpenContainer);
        Assert.Equal(switched, Switches());
        Assert.All(car.Riders, r => Assert.True(r.IsNone));
        Assert.Null(car.Route.Goal);
        Assert.Equal(installed, car.Definition.Installed.Select(p => (p.Key, p.Value.Id)).Order());

        // With its own clan's seat among them nothing is held but that the server stands and the vehicle is as it was made.
        Forge([Clans.SeatA, Clans.SeatB, -1], 1500);
        Assert.Equal(2, clans.Sim.Vehicles.Count);
        Assert.Equal("clan-0", car.Owner);
        Assert.Equal(installed, car.Definition.Installed.Select(p => (p.Key, p.Value.Id)).Order());
        Assert.Equal("clan-0", cart.Owner);
        Assert.Equal(damage, cart.Damage);
        clans.Sim.Hash();
        clans.Sim.Save();
    }

    [Fact]
    public void RandomBytesAreReadOrRefused()
    {
        var commands = Registered();
        var random = new Random(5);
        var names = VehicleNet.Commands.Select(c => c.Entry("mod").Name).ToArray();
        int taken = 0;
        var errors = Console.Error;
        Console.SetError(TextWriter.Null);   // the engine logs each command it cannot read
        try
        {
            for (int i = 0; i < 20_000; i++)
            {
                var payload = new byte[random.Next(40)];
                random.NextBytes(payload);
                if (payload.Length > 0 && i % 2 == 0) payload[0] = (byte)random.Next(3);
                if (commands.TryDecode(Bytes(names[random.Next(names.Length)], w => w.Write(payload)), 1, out _)) taken++;
            }
        }
        finally
        {
            Console.SetError(errors);
        }

        Assert.InRange(taken, 1, 19_999);
    }

    #endregion
}
