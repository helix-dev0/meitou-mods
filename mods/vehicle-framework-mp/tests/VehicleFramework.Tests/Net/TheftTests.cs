using System.Reflection;
using System.Numerics;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Player;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// A stolen or abandoned vehicle on a server (<see cref="VehicleOwners"/>, <see cref="VehicleGuard"/>): who controls it, who guards it,
/// what keeps it safe, what the sweep makes of it, and what the save and the roster carry of that.
/// </summary>
public class TheftTests
{
    /// <summary>
    /// A faction that is no player's clan.
    /// </summary>
    const int Npc = 9;

    static readonly Vector3 Far = new(0, SimWorld.Ground, 3000);

    static PlayerFaction ThirdClan(Clans clans) => (PlayerFaction)typeof(PlayerRoster)
        .GetMethod("AddFaction", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(int)])!.Invoke(clans.Sim.World.Players, [2])!;

    static void Dissolve(PlayerFaction clan) => typeof(PlayerFaction).GetProperty("Dissolved")!.SetValue(clan, true);

    static Vehicle Cart(Clans clans, float x = 0, float z = 0)
    {
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller, x, z));
        cart.Owner = "clan-0";
        return cart;
    }

    static VehicleOwners Owners(Clans clans) => clans.Sim.Vehicles.Owners;

    static Standing For(Clans clans, Vehicle v, int faction)
    {
        clans.Sim.Run(1);   // the grid holds whoever was put down just now
        return Owners(clans).StandingOf(clans.Sim.World, v, faction);
    }

    static void Rules(Clans clans, bool stealing = true, float radius = 500, float titleHours = 240) =>
        clans.Sim.Vehicles.TheftSettings = () => new TheftRules(stealing, radius, titleHours);

    [Theory]
    [InlineData(null, null, -1)]
    [InlineData(null, 0, 0)]
    [InlineData(1, 0, 1)]
    [InlineData(Npc, 0, Npc)]
    [InlineData(1, null, 1)]
    [InlineData(Npc, null, -1)]
    [InlineData(null, 2, -1)]
    [InlineData(2, 0, 0)]
    [InlineData(1, 2, 1)]
    [InlineData(Npc, 2, -1)]
    [InlineData(2, 2, -1)]
    public void TheThiefControlsItElseTheOwnerElseNobody(int? holder, int? owner, int controller)
    {
        using var clans = new Clans();
        Dissolve(ThirdClan(clans));
        var cart = Cart(clans);
        cart.Owner = owner is { } o ? $"clan-{o}" : null;
        cart.Holder = holder is { } h ? $"clan-{h}" : null;

        Assert.Equal(controller, Owners(clans).Controller(clans.Sim.World, cart));
    }

    [Theory]
    [InlineData(499, true)]
    [InlineData(501, false)]
    public void OneOfItsClanGuardsItWithinTheRadius(float distance, bool guarded)
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        clans.Add(clans.A, cart.Position.X + distance, cart.Position.Z);

        Assert.Equal(guarded ? Standing.Guarded : Standing.Unguarded, For(clans, cart, clans.B.Index));
    }

    [Theory]
    [InlineData("standing", true)]
    [InlineData("in bed", true)]
    [InlineData("out cold", false)]
    [InlineData("playing dead", false)]
    [InlineData("carried", false)]
    [InlineData("caged", false)]
    [InlineData("animal", false)]
    [InlineData("another clan's", false)]
    public void OnlyAPersonOnItsFeetOrInBedGuardsFromNear(string state, bool guards)
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        var other = clans.Add(clans.B, 2000, 0);
        var id = clans.Add(clans.A, 100, 0);
        var cold = clans.Cold(id);
        // The grid holds them from the tick on; their state is set after it, as a hand-made one would not outlast a tick.
        clans.Sim.Run(1);
        switch (state)
        {
            case "in bed": cold.InSomething = Meitou.Simulation.Locks.HeldState.Bed; break;
            case "out cold": cold.Medical!.KnockOut(600); break;
            case "playing dead":
                cold.Medical!.KnockOut(600);
                typeof(MedicalState).GetProperty("PlayingDead")!.SetValue(cold.Medical, true);
                break;
            case "carried": cold.CarriedBy = other; break;
            case "caged": cold.InSomething = Meitou.Simulation.Locks.HeldState.Imprisoned; break;
            case "animal": cold.Fighter = new Fighter(null) { IsAnimal = true }; break;
            case "another clan's": cold.Faction = clans.B.Index; cart.Owner = "clan-0"; break;
        }

        Assert.Equal(guards ? Standing.Guarded : Standing.Unguarded,
            Owners(clans).StandingOf(clans.Sim.World, cart, ThirdClan(clans).Index));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARiderGuardsAwakeOrNotAHitchedAnimalToo(bool animal)
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        var rider = clans.Add(clans.A, 20, 0);
        Assert.True(clans.Sim.Seat(cart.Id, rider, animal ? 0 : 1));
        if (animal) clans.Cold(rider).Fighter = new Fighter(null) { IsAnimal = true };
        else clans.Sim.InTick(_ => clans.Cold(rider).Medical!.KnockOut(600));

        Assert.Equal(Standing.Guarded, For(clans, cart, clans.B.Index));
    }

    [Fact]
    public void OneOutOfTheWorldWithItsPlayerGuardsNothing()
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        var guard = clans.Add(clans.A, 100, 0);
        Assert.Equal(Standing.Guarded, For(clans, cart, clans.B.Index));

        clans.LogOff(Clans.SeatA, guard);

        Assert.Equal(Standing.Unguarded, For(clans, cart, clans.B.Index));
    }

    [Fact]
    public void AnOfflineClansIsSafeAndUnharmedOnlyInItsOwnOutpostAndNeverOnceStolen()
    {
        using var clans = new Clans();
        var inside = Cart(clans);
        var outside = Cart(clans, x: 5000);
        var others = Cart(clans, x: -5000);
        clans.Sim.InTick(world =>
        {
            world.Buildings.AddTown(inside.Position, clans.A.Index);
            world.Buildings.AddTown(others.Position, clans.B.Index);
        });
        bool Shielded(Vehicle v) => Owners(clans).Shielded(clans.Sim.World, v);
        Assert.Equal(Standing.Unguarded, For(clans, inside, clans.B.Index));   // online: an outpost alone keeps nothing
        Assert.False(Shielded(inside));

        clans.Seat(Clans.SeatA).Away = true;

        Assert.Equal(Standing.Safe, For(clans, inside, clans.B.Index));
        Assert.Equal(Standing.Unguarded, For(clans, outside, clans.B.Index));
        Assert.Equal(Standing.Unguarded, For(clans, others, ThirdClan(clans).Index));
        Assert.Equal((true, false, false), (Shielded(inside), Shielded(outside), Shielded(others)));
        clans.Sim.InTick(world =>
        {
            clans.Sim.Vehicles.Hurt(world, inside, 10);
            clans.Sim.Vehicles.Hurt(world, outside, 10);
        });
        Assert.Equal((0, 10), (inside.Damage, outside.Damage));

        // An offline thief's: the owner can always fetch it.
        inside.Holder = "clan-1";
        clans.Seat(Clans.SeatB).Away = true;
        clans.Sim.InTick(world => world.Buildings.AddTown(inside.Position, clans.B.Index));
        Assert.Equal(Standing.Unguarded, For(clans, inside, clans.A.Index));
        Assert.False(Shielded(inside));
    }

    [Fact]
    public void WithTheftOffOnlyTheOwnerOfAStolenOneTakesItBack()
    {
        using var clans = new Clans();
        var third = ThirdClan(clans);
        var cart = Cart(clans);
        Rules(clans, stealing: false);
        Assert.Equal(Standing.TheftOff, For(clans, cart, clans.B.Index));

        cart.Holder = "clan-1";

        Assert.Equal(Standing.Unguarded, For(clans, cart, clans.A.Index));
        Assert.Equal(Standing.TheftOff, For(clans, cart, third.Index));
        Assert.Equal(Standing.Own, For(clans, cart, clans.B.Index));
    }

    [Fact]
    public void TheHoldersFactionMayUseItAndTheOwnersMayNot()
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        cart.Holder = "clan-1";
        var world = clans.Sim.World;

        Assert.True(Owners(clans).MayUse(world, cart, clans.B.Index));
        Assert.False(Owners(clans).MayUse(world, cart, clans.A.Index));
        Assert.Equal(clans.B.Index, VehicleInventories.Find(world, VehicleInventories.Key(cart.Id))!.Owner);
        var view = clans.Sim.Vehicles.View(world, cart.Id)!;
        Assert.Equal((clans.B.Index, clans.A.Index), (view.Owner, view.TitleOwner));
        Assert.Equal((clans.A.Index, clans.B.Index), (clans.Sim.Vehicles.OwnerOf(world, cart.Id), clans.Sim.Vehicles.HolderOf(world, cart.Id)));
    }

    [Fact]
    public void NothingIsStolenOrSafeOutsideAServer()
    {
        using var sim = new SimWorld();
        Clans.Ids(sim.Vehicles);
        var cart = sim.Get(sim.Spawn(TestVehicles.Puller));
        (cart.Owner, cart.Holder) = ("clan-0", "clan-1");
        sim.RunSeconds(2);

        Assert.Equal(Standing.Free, sim.Vehicles.Owners.StandingOf(sim.World, cart, 1));
        Assert.Equal(VehicleTheft.None, cart.Theft);
        Assert.Equal(-1, sim.Vehicles.HolderOf(sim.World, cart.Id));
        Assert.Equal(0, cart.HeldHours);
    }

    [Fact]
    public void AStolenOneIsSavedAndHashedAndOneThatIsNotLeavesBothAsTheyWere()
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        var (hash, save) = (clans.Sim.Hash(), clans.Sim.Save());

        (cart.Holder, cart.TakenHours, cart.HeldHours, cart.Stripped) = ("clan-1", 30.5, 2.25, 3);
        Assert.NotEqual(hash, clans.Sim.Hash());
        byte[] stolen = clans.Sim.Save();
        foreach (var change in new Action[] { () => cart.TakenHours++, () => cart.HeldHours++, () => cart.Stripped++ })
        {
            ulong before = clans.Sim.Hash();
            change();
            Assert.NotEqual(before, clans.Sim.Hash());
        }

        using var again = new Clans(stolen);
        var loaded = Assert.Single(again.Sim.Vehicles.All);
        Assert.Equal(("clan-1", 30.5, 2.25, 3), (loaded.Holder, loaded.TakenHours, loaded.HeldHours, loaded.Stripped));
        Assert.Contains("\"Format\":2", System.Text.Encoding.UTF8.GetString(stolen));

        VehicleOwners.ClearTheft(cart);
        Assert.Equal(hash, clans.Sim.Hash());
        Assert.Equal(save, clans.Sim.Save());
    }

    [Fact]
    public void HoursCountOnlyWhileTheOwnersPlayAndAPlayerClansBecomesItsOwn()
    {
        using var clans = new Clans();
        var cart = Cart(clans, x: 5000);
        cart.Holder = "clan-1";
        const float Seconds = 10;
        float title = Seconds / (float)World.SecondsPerGameHour * 2;
        Rules(clans, titleHours: title);

        clans.Seat(Clans.SeatA).Away = true;
        clans.Sim.RunSeconds(Seconds * 3);
        Assert.Equal(0, cart.HeldHours);

        clans.Seat(Clans.SeatA).Away = false;
        clans.Sim.RunSeconds(Seconds);
        Assert.Equal(title / 2, cart.HeldHours, title / 10);
        Assert.Equal("clan-1", cart.Holder);
        Assert.Empty(clans.Heard(clans.B));

        clans.Sim.RunSeconds(Seconds + 2);

        Assert.Equal(("clan-1", null, 0d), (cart.Owner, cart.Holder, cart.HeldHours));
        Assert.Equal(["The Hand cart is yours now."], clans.Heard(clans.B));
        Assert.StartsWith("Your Hand cart is lost to ", Assert.Single(clans.Heard(clans.A)));
    }

    [Fact]
    public void AThiefThatIsNoPlayersClanNeverOwnsWhatItHolds()
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        cart.Holder = $"clan-{Npc}";
        Rules(clans, titleHours: 0);

        clans.Sim.RunSeconds(10);

        Assert.Equal(("clan-0", $"clan-{Npc}"), (cart.Owner, cart.Holder));
        Assert.True(cart.HeldHours > 0);
    }

    [Theory]
    [InlineData("clan-0", "clan-2", "clan-0", null)]
    [InlineData("clan-2", "clan-1", "clan-1", null)]
    [InlineData("clan-2", "clan-9", null, null)]
    [InlineData("clan-2", "clan-2", null, null)]
    public void WhatADissolvedClanHadIsSettledByTheSweep(string owner, string holder, string? ownerAfter, string? holderAfter)
    {
        using var clans = new Clans();
        Dissolve(ThirdClan(clans));
        var cart = Cart(clans);
        (cart.Owner, cart.Holder) = (owner, holder);

        clans.Sim.RunSeconds(1.1f);

        Assert.Equal(ownerAfter, clans.Sim.Vehicles.Owners.Valid(clans.Sim.World, cart.Owner) < 0 ? null : cart.Owner);
        Assert.Equal(holderAfter, cart.Holder);
    }

    [Fact]
    public void TheSweepSaysWhatAPlayersMenuNeeds()
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        VehicleTheft Swept()
        {
            clans.Sim.RunSeconds(1.1f);
            return cart.Theft;
        }

        Assert.Equal(VehicleTheft.Unguarded, Swept());
        var guard = clans.Add(clans.A, 100, 0);
        Assert.Equal(VehicleTheft.Guarded, Swept());
        cart.Holder = "clan-1";
        Assert.Equal(VehicleTheft.Stolen | VehicleTheft.Unguarded, Swept());
        cart.Owner = cart.Holder = null;
        Assert.Equal(VehicleTheft.None, Swept());
    }

    [Fact]
    public void TheRosterCarriesTheOwnerAndWhatCanBeDone()
    {
        var sent = Wires.Cart(5) with { Owner = 1, TitleOwner = 300, Theft = VehicleTheft.Stolen | VehicleTheft.Unguarded };

        var read = Assert.Single(Wires.Across(new VehicleViews([sent])).All);

        Assert.Equal((1, 300, VehicleTheft.Stolen | VehicleTheft.Unguarded), (read.Owner, read.TitleOwner, read.Theft));
        var nobodys = Assert.Single(Wires.Across(new VehicleViews([Wires.Cart(5)])).All);
        Assert.Equal((-1, -1, VehicleTheft.None), (nobodys.Owner, nobodys.TitleOwner, nobodys.Theft));
    }

    [Theory]
    [InlineData(new byte[0], VehicleTheft.None, -1)]
    [InlineData(new byte[] { 4 }, VehicleTheft.Stolen, -1)]
    [InlineData(new byte[] { 4, 3, 77, 77, 77 }, VehicleTheft.Stolen, 2)]
    public void AShorterAndALongerExtensionBlockStillRead(byte[] block, VehicleTheft theft, int owner)
    {
        var bytes = Wires.Bytes(Wires.Roster, new VehicleViews([Wires.Cart(1), Wires.Cart(2)]));
        var flagged = Wires.Bytes(Wires.Roster, new VehicleViews([Wires.Cart(1) with { Theft = VehicleTheft.Guarded }, Wires.Cart(2)]));
        // The first vehicle's block: its length (2) before the flags, the one byte that differs, and nobody after them.
        int at = bytes.AsSpan().CommonPrefixLength(flagged) - 1;
        Assert.Equal([2, 0, 0], bytes[at..(at + 3)]);

        var read = Wires.Read(Wires.Roster, [.. bytes[..at], (byte)block.Length, .. block, .. bytes[(at + 3)..]]);

        Assert.Equal((theft, owner), (read.All[0].Theft, read.All[0].TitleOwner));
        Assert.Equal(2, read.All[1].Id.Value);
    }

    const string Guarding = "Somebody is guarding it.";

    /// <summary>
    /// Clan A's hand cart and a character of clan B 40 units from it, with nobody of A's about.
    /// </summary>
    static (Vehicle Cart, CharacterId Thief) Left(Clans clans)
    {
        var cart = Cart(clans);
        var thief = clans.Add(clans.B, 40, 0);
        clans.Sim.Run(1);
        return (cart, thief);
    }

    static void Board(Clans clans, int seat, CharacterId who, Vehicle cart, int place = -1) =>
        clans.Give(seat, tick => new BoardOrder([who], cart.Id) { SeatIndex = place, Tick = tick });

    static void Leave(Clans clans, int seat, CharacterId who) => clans.Give(seat, tick => new LeaveVehicleOrder([who]) { Tick = tick });

    sealed class Takings : IVehicleListener
    {
        public readonly List<(int From, int To, CharacterId By)> Seen = [];

        public void Taken(World world, VehicleSystem vehicles, VehicleId vehicle, int from, int to, CharacterId by) => Seen.Add((from, to, by));
    }

    [Fact]
    public void WalkingToTheBarOfACartNobodyLooksAfterTakesItAndBothAreTold()
    {
        var takings = new Takings();
        using var clans = new Clans(listener: takings);
        var (cart, thief) = Left(clans);

        Board(clans, Clans.SeatB, thief, cart);
        clans.Sim.RunSeconds(15);

        Assert.Equal(thief, cart.Riders[0]);
        Assert.Equal(("clan-0", "clan-1"), (cart.Owner, cart.Holder));
        Assert.Equal([(clans.A.Index, clans.B.Index, thief)], takings.Seen);
        Assert.StartsWith("You took the Hand cart of ", Assert.Single(clans.Heard(clans.B)));
        // It never names the thief: A is told where its cart was, not who has it.
        Assert.Equal(["Your Hand cart was taken near the wilds."], clans.Heard(clans.A));
        var world = clans.Sim.World;
        Assert.True(Owners(clans).MayUse(world, cart, clans.B.Index));
        var old = clans.Add(clans.A, 60, 0);
        clans.Sim.Run(1);
        Assert.NotNull(Owners(clans).Refusal(world, VehicleInventories.Key(cart.Id), old));
        Assert.Null(Owners(clans).Refusal(world, VehicleInventories.Key(cart.Id), thief));
    }

    [Fact]
    public void TheOwnerTakesItBackAndAThirdClanTakesItFromTheThiefLeavingTheOwner()
    {
        using var clans = new Clans();
        var third = ThirdClan(clans);
        var cart = Cart(clans);
        (cart.Holder, cart.TakenHours, cart.HeldHours, cart.Stripped) = ("clan-1", 1, 2, 3);

        clans.Sim.InTick(world => Assert.True(clans.Sim.Vehicles.Take(world, cart.Id, third.Index, CharacterId.None)));

        Assert.Equal(("clan-0", "clan-2", 0d, 0), (cart.Owner, cart.Holder, cart.HeldHours, cart.Stripped));
        Assert.NotEqual(1, cart.TakenHours);
        Assert.Empty(clans.Heard(clans.A));
        Assert.Equal(["Your Hand cart was taken near the wilds."], clans.Heard(clans.B));

        var owner = clans.Add(clans.A, 40, 0);
        clans.Sim.Run(1);
        Board(clans, Clans.SeatA, owner, cart);
        clans.Sim.RunSeconds(15);

        Assert.Equal(owner, cart.Riders[0]);
        Assert.Equal(("clan-0", null, 0d, 0), (cart.Owner, cart.Holder, cart.TakenHours, cart.Stripped));
        Assert.Equal(["You have your Hand cart back."], clans.Heard(clans.A));
    }

    [Theory]
    [InlineData("guarded", Guarding)]
    [InlineData("theft off", "Hand cart belongs to another clan.")]
    [InlineData("offline in its outpost", "Its owners are away and it stands in their outpost.")]
    [InlineData("broken", "It is locked. Break in first.")]
    [InlineData("the bed", "Hand cart belongs to another clan.")]
    public void WhatCantBeTakenIsRefusedWithWhy(string state, string why)
    {
        using var clans = new Clans();
        var (cart, thief) = Left(clans);
        switch (state)
        {
            case "guarded": clans.Add(clans.A, 100, 0); break;
            case "theft off": Rules(clans, stealing: false); break;
            case "offline in its outpost":
                clans.Outpost(clans.A, cart.Position);
                clans.Seat(Clans.SeatA).Away = true;
                break;
            case "broken": clans.Sim.InTick(world => clans.Sim.Vehicles.Hurt(world, cart, cart.Definition.Health)); break;
        }

        clans.Sim.Run(1);
        var at = clans.At(thief);
        clans.Heard(clans.B);

        Board(clans, Clans.SeatB, thief, cart, state == "the bed" ? 1 : -1);
        clans.Sim.RunSeconds(8);

        Assert.Equal([why], clans.Heard(clans.B));
        Assert.Equal(at, clans.At(thief));
        Assert.Null(cart.Holder);
        Assert.All(cart.Riders, rider => Assert.True(rider.IsNone));
    }

    [Fact]
    public void AWalkEndsWhenSomebodyComesToGuardIt()
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        var thief = clans.Add(clans.B, 300, 0);
        clans.Sim.Run(1);
        Board(clans, Clans.SeatB, thief, cart);
        Assert.True(clans.Sim.Vehicles.Orders.Boards(cart.Id));
        clans.Heard(clans.B);

        clans.Add(clans.A, 60, 0);
        clans.Sim.RunSeconds(20);

        Assert.Equal([Guarding], clans.Heard(clans.B));
        Assert.True(cart.Riders[0].IsNone);
        Assert.Null(cart.Holder);
    }

    [Fact]
    public void AModSeatsAStrangerAtTheBarOnlyWhenItCanBeTaken()
    {
        using var clans = new Clans();
        var (cart, thief) = Left(clans);
        var guard = clans.Add(clans.A, 100, 0);
        clans.Sim.Run(1);
        Assert.False(clans.Sim.Seat(cart.Id, thief, 0));
        Assert.Null(cart.Holder);

        clans.LogOff(Clans.SeatA, guard);
        clans.Sim.Run(1);

        Assert.True(clans.Sim.Seat(cart.Id, thief, 0));
        Assert.Equal("clan-1", cart.Holder);
    }

    [Fact]
    public void TakeIsRefusedWhereNothingWouldChange()
    {
        using var clans = new Clans();
        var cart = Cart(clans);
        var nobodys = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller, 500));
        Dissolve(ThirdClan(clans));
        clans.Sim.InTick(world =>
        {
            var vehicles = clans.Sim.Vehicles;
            Assert.False(vehicles.Take(world, nobodys.Id, clans.B.Index, CharacterId.None));
            Assert.False(vehicles.Take(world, cart.Id, clans.A.Index, CharacterId.None));
            Assert.False(vehicles.Take(world, cart.Id, 2, CharacterId.None));
            Assert.False(vehicles.Take(world, cart.Id, -1, CharacterId.None));
            Assert.False(vehicles.Take(world, new VehicleId(999), clans.B.Index, CharacterId.None));
        });
        Assert.Null(cart.Holder);

        // A faction that is no player's takes one too, guarded or not.
        clans.Add(clans.A, 60, 0);
        clans.Sim.InTick(world => Assert.True(clans.Sim.Vehicles.Take(world, cart.Id, Npc, CharacterId.None)));
        Assert.Equal($"clan-{Npc}", cart.Holder);
    }

    [Fact]
    public void AStolenOneIsNotPackedUpByItsThief()
    {
        using var clans = new Clans(definitions: new Dictionary<string, VehicleDefinition>(TestVehicles.All)
        {
            [TestVehicles.Puller] = TestVehicles.PullerDefinition with { PackedItem = "packed-cart" },
        });
        var cart = Cart(clans);
        cart.Holder = "clan-1";

        Assert.Equal("It is stolen. You can't pack it up yet.", VehiclePacking.Refusal(clans.Sim.World, clans.Sim.Vehicles, cart));
    }

    [Fact]
    public void AClaimGoesByTheClanThatUsesItAndEndsAsItChangesHands()
    {
        using var clans = new Clans();
        var (cart, _) = clans.Pulled();
        clans.Sim.InTick(world =>
        {
            var claim = clans.Sim.Vehicles.Claim(world, cart.Id);
            Assert.NotNull(claim);
            Assert.True(clans.Sim.Vehicles.Take(world, cart.Id, clans.B.Index, CharacterId.None));
            Assert.Equal(ClaimEnd.Unable, claim.Ended);
        });

        // The owners are away, the holder plays: the holder's clan is the one that counts, and the other way round.
        var driver = clans.Add(clans.B, 0, 30);
        clans.Sim.Run(1);   // the old puller gets down
        Assert.True(clans.Sim.Seat(cart.Id, driver, 0));
        clans.Sim.RunSeconds(1);
        clans.Seat(Clans.SeatA).Away = true;
        clans.Sim.InTick(world => Assert.NotNull(clans.Sim.Vehicles.Claim(world, cart.Id)));
        (clans.Seat(Clans.SeatA).Away, clans.Seat(Clans.SeatB).Away) = (false, true);
        clans.Sim.InTick(world => Assert.Null(clans.Sim.Vehicles.Claim(world, cart.Id)));
    }

    [Fact]
    public void AClanThatIsAwayIsToldOnceItIsBackInTheWorldAfterARestartToo()
    {
        using var before = new Clans();
        var cart = Cart(before);
        before.Seat(Clans.SeatA).Away = true;
        before.Sim.InTick(world => Assert.True(before.Sim.Vehicles.Take(world, cart.Id, before.B.Index, CharacterId.None)));
        before.Sim.RunSeconds(3);
        Assert.Empty(before.Heard(before.A));
        byte[] save = before.Sim.Save();

        using var clans = new Clans(save);
        clans.Seat(Clans.SeatA).Away = true;
        clans.Sim.RunSeconds(2);
        clans.Seat(Clans.SeatA).Away = false;
        clans.Sim.RunSeconds(2);
        Assert.Empty(clans.Heard(clans.A));   // connected, but nothing of theirs is in the world yet
        ulong waiting = clans.Sim.Hash();

        clans.Add(clans.A, 2000, 0);
        clans.Sim.RunSeconds(2);

        Assert.Equal(["Your Hand cart was taken near the wilds."], clans.Heard(clans.A));
        Assert.NotEqual(waiting, clans.Sim.Hash());
        clans.Sim.RunSeconds(3);
        Assert.Empty(clans.Heard(clans.A));
        Assert.DoesNotContain("Messages", System.Text.Encoding.UTF8.GetString(clans.Sim.Save()));
    }

    [Fact]
    public void OnlyTheLastTwentyMessagesWait()
    {
        using var clans = new Clans();
        clans.Add(clans.A, 2000, 0);
        clans.Seat(Clans.SeatA).Away = true;
        var notices = Owners(clans).Notices;
        clans.Sim.InTick(world =>
        {
            for (int n = 0; n < 25; n++) notices.Post(world, clans.A.Index, $"message {n}");
        });

        clans.Seat(Clans.SeatA).Away = false;
        clans.Sim.RunSeconds(2);

        Assert.Equal(Enumerable.Range(5, 20).Select(n => $"message {n}"), clans.Heard(clans.A));
    }

    /// <summary>
    /// A hand cart a stranger has to break into: 6 s at skill 50, 9 s unskilled.
    /// </summary>
    static readonly Dictionary<string, VehicleDefinition> Locks = new(TestVehicles.All)
    {
        [TestVehicles.Puller] = TestVehicles.PullerDefinition with { BreakInSeconds = 6 },
    };

    static void BreakIn(Clans clans, CharacterId who, Vehicle cart) => clans.Give(Clans.SeatB, tick => new BreakInOrder([who], cart.Id) { Tick = tick });

    static string? Bar(Clans clans, CharacterId who) => clans.Cold(who).ModTaskBar?.Text;

    [Theory]
    [InlineData(0, 45)]
    [InlineData(50, 30)]
    [InlineData(100, 15)]
    [InlineData(140, 15)]
    public void BreakingInTakesLessTheBetterTheSkill(float skill, float seconds) => Assert.Equal(seconds, VehicleBreakIns.Seconds(30, skill));

    [Fact]
    public void AnEngineLocksAVehicleByDefaultAndAHandCartNot()
    {
        Assert.Equal(30, TestVehicles.CarDefinition.BreakSeconds);
        Assert.Equal(0, TestVehicles.PullerDefinition.BreakSeconds);
        Assert.Equal(12, (TestVehicles.PullerDefinition with { BreakInSeconds = 12 }).BreakSeconds);
    }

    [Fact]
    public void ALockedOneIsTakenByBreakingInWithABarThatFillsAndSomethingLearnt()
    {
        using var clans = new Clans(definitions: Locks);
        var (cart, thief) = Left(clans);
        clans.Cold(thief).Stats = new CharacterStats { [StatsEnumerated.Engineering] = 50 };
        Board(clans, Clans.SeatB, thief, cart);
        clans.Sim.RunSeconds(3);
        Assert.Equal(["It is locked. Break in first."], clans.Heard(clans.B));

        BreakIn(clans, thief, cart);
        clans.Sim.RunSeconds(4);

        Assert.Equal("Breaking in", Bar(clans, thief));
        Assert.InRange(clans.Cold(thief).ModTaskBar!.Value.Progress, 0.05f, 0.9f);
        Assert.Null(cart.Holder);

        clans.Sim.RunSeconds(10);

        Assert.Equal("clan-1", cart.Holder);
        Assert.Null(Bar(clans, thief));
        Assert.Equal(0, clans.Sim.Vehicles.BreakIns.Count);
        Assert.True(clans.Cold(thief).Stats![StatsEnumerated.Engineering] > 50);
        Assert.StartsWith("You took the Hand cart of ", Assert.Single(clans.Heard(clans.B)));
        // Theirs now: boarding needs no more of it.
        Board(clans, Clans.SeatB, thief, cart);
        clans.Sim.RunSeconds(15);
        Assert.Equal(thief, cart.Riders[0]);
    }

    [Theory]
    [InlineData("walks off")]
    [InlineData("stops")]
    [InlineData("knocked out")]
    [InlineData("disconnects")]
    [InlineData("guarded")]
    [InlineData("rolls away")]
    [InlineData("removed")]
    public void ABreakInEndsWithItsProgressAndNothingTaken(string how)
    {
        using var clans = new Clans(definitions: Locks);
        var (cart, thief) = Left(clans);
        BreakIn(clans, thief, cart);
        clans.Sim.RunSeconds(4);
        Assert.Equal("Breaking in", Bar(clans, thief));
        var cold = clans.Cold(thief);
        clans.Heard(clans.B);

        switch (how)
        {
            case "walks off": clans.Give(Clans.SeatB, tick => new MoveOrder([thief], Far) { Tick = tick }); break;
            case "stops": clans.Give(Clans.SeatB, tick => new StopCommand([thief]) { Tick = tick }); break;
            case "knocked out": clans.Sim.InTick(_ => cold.Medical!.KnockOut(600)); break;
            case "disconnects": clans.LogOff(Clans.SeatB, thief); break;
            case "guarded": clans.Add(clans.A, 60, 0); break;
            case "rolls away": clans.Sim.Send(tick => new PlaceVehicle(cart.Id, cart.Position, cart.Rotation) { Velocity = new Vector3(0, 0, 100), Tick = tick }); break;
            case "removed": clans.Sim.InTick(world => clans.Sim.Vehicles.Remove(world, cart.Id)); break;
        }

        clans.Sim.Run(3);

        Assert.Equal(0, clans.Sim.Vehicles.BreakIns.Count);
        Assert.Null(cold.ModTaskBar);
        clans.Sim.RunSeconds(15);
        Assert.Null(cart.Holder);
        Assert.Equal(how == "guarded" ? ["Somebody is guarding it."] : [], clans.Heard(clans.B));
    }

    [Fact]
    public void OnlyOneBreaksIntoAVehicleAtATimeAndAGuardedOrOwnOneNotAtAll()
    {
        using var clans = new Clans(definitions: Locks);
        var (cart, thief) = Left(clans);
        var second = clans.Add(clans.B, -40, 0);
        clans.Sim.Run(1);
        BreakIn(clans, thief, cart);
        clans.Heard(clans.B);

        BreakIn(clans, second, cart);
        Assert.Equal(["Somebody is already at it."], clans.Heard(clans.B));
        BreakIn(clans, thief, cart);
        Assert.Empty(clans.Heard(clans.B));
        Assert.Equal(1, clans.Sim.Vehicles.BreakIns.Count);

        clans.Give(Clans.SeatB, tick => new StopCommand([thief]) { Tick = tick });
        var guard = clans.Add(clans.A, 60, 0);
        clans.Sim.Run(1);
        BreakIn(clans, second, cart);
        Assert.Equal(["Somebody is guarding it."], clans.Heard(clans.B));
        clans.Give(Clans.SeatA, tick => new BreakInOrder([guard], cart.Id) { Tick = tick });
        Assert.Equal(0, clans.Sim.Vehicles.BreakIns.Count);
        Assert.Empty(clans.Heard(clans.A));
    }

    [Fact]
    public void ABreakInUnderWayIsSavedAndHashedAndNoneIsNot()
    {
        using var clans = new Clans(definitions: Locks);
        var (cart, thief) = Left(clans);
        Assert.DoesNotContain("BreakIns", System.Text.Encoding.UTF8.GetString(clans.Sim.Save()));
        BreakIn(clans, thief, cart);
        clans.Sim.RunSeconds(4);
        ulong hash = clans.Sim.Hash();
        byte[] save = clans.Sim.Save();
        Assert.Contains("BreakIns", System.Text.Encoding.UTF8.GetString(save));

        using var again = new Clans(save, definitions: Locks);
        Assert.Equal(1, again.Sim.Vehicles.BreakIns.Count);
        // The character is not in the loaded world: it ends, no harm done.
        again.Sim.Run(1);
        Assert.Equal(0, again.Sim.Vehicles.BreakIns.Count);

        clans.Give(Clans.SeatB, tick => new StopCommand([thief]) { Tick = tick });
        Assert.NotEqual(hash, clans.Sim.Hash());
    }

    [Fact]
    public void AWreckOfAHandCartIsTakenAsSoonAsItIsReached()
    {
        using var clans = new Clans();
        var (cart, thief) = Left(clans);
        clans.Sim.InTick(world => clans.Sim.Vehicles.Hurt(world, cart, cart.Definition.Health * 10));

        BreakIn(clans, thief, cart);
        clans.Sim.RunSeconds(5);

        Assert.Equal("clan-1", cart.Holder);
        Assert.Null(Bar(clans, thief));
    }
}
