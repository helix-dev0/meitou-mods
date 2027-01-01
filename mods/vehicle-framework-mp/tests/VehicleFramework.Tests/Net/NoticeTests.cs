using Meitou.Simulation;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// When a player clan is told of its vehicles (<see cref="VehicleNotices"/>): a player that still loads in is sent no message of the server's,
/// so what it should hear waits until its game shows the world.
/// </summary>
public class NoticeTests
{
    const string Taken = "Your Hand cart was taken near the wilds.";

    /// <summary>
    /// Clan A's hand cart with a character of A far off, and clan A's player loading in.
    /// </summary>
    static (Clans, Vehicle) Loading(bool inWorld = true)
    {
        var clans = new Clans();
        var cart = clans.Sim.Get(clans.Sim.Spawn(TestVehicles.Puller));
        cart.Owner = "clan-0";
        if (inWorld) clans.Add(clans.A, 2000, 0);
        clans.Loading(Clans.SeatA);
        clans.Sim.Run(1);
        clans.Heard(clans.A);
        clans.Heard(clans.B);
        return (clans, cart);
    }

    static void Take(Clans clans, Vehicle cart) =>
        clans.Sim.InTick(world => Assert.True(clans.Sim.Vehicles.Take(world, cart.Id, clans.B.Index, CharacterId.None)));

    static IReadOnlyList<string> Hears(Clans clans, float seconds)
    {
        var heard = new List<string>();
        for (float left = seconds; left > 0; left -= 1)
        {
            clans.Sim.RunSeconds(Math.Min(left, 1));
            heard.AddRange(clans.Heard(clans.A));
        }

        return heard;
    }

    [Fact]
    public void AnOwnerStillLoadingInIsToldOnceItsGameShowsTheWorld()
    {
        var (clans, cart) = Loading();
        using var _ = clans;

        Take(clans, cart);

        Assert.Empty(Hears(clans, 20));
        clans.Shows(Clans.SeatA);
        Assert.Equal([Taken], Hears(clans, 2));
        Assert.Empty(Hears(clans, 5));
    }

    [Fact]
    public void TheTitleMessageWaitsForTheOldOwnersGameToo()
    {
        var (clans, cart) = Loading();
        using var _ = clans;
        clans.Sim.Vehicles.TheftSettings = () => new TheftRules(true, 500, 0);
        cart.Holder = "clan-1";

        Assert.Empty(Hears(clans, 5));

        Assert.Equal("clan-1", cart.Owner);
        Assert.Equal(["The Hand cart is yours now."], clans.Heard(clans.B));
        clans.Shows(Clans.SeatA);
        Assert.StartsWith("Your Hand cart is lost to ", Assert.Single(Hears(clans, 2)));
    }

    [Fact]
    public void OneWhoseGameNeverShowsItIsToldAfterAMinuteInTheWorld()
    {
        var (clans, cart) = Loading(inWorld: false);
        using var _ = clans;
        Take(clans, cart);

        // Nothing of it is in the world: the minute has not begun.
        Assert.Empty(Hears(clans, 90));
        clans.Add(clans.A, 2000, 0);

        Assert.Empty(Hears(clans, 55));
        Assert.Equal([Taken], Hears(clans, 10));
        Assert.Empty(Hears(clans, 5));
    }

    [Fact]
    public void AReconnectWaitsForTheGameAgain()
    {
        var (clans, cart) = Loading();
        using var _ = clans;
        Take(clans, cart);
        Assert.Empty(Hears(clans, 50));

        clans.Seat(Clans.SeatA).Away = true;
        Assert.Empty(Hears(clans, 20));
        clans.Loading(Clans.SeatA);

        // The minute began anew with the new game.
        Assert.Empty(Hears(clans, 50));
        clans.Shows(Clans.SeatA);
        Assert.Equal([Taken], Hears(clans, 2));
    }

    [Fact]
    public void AMateWhoseGameShowsTheWorldHearsAtOnce()
    {
        var (clans, cart) = Loading();
        using var _ = clans;
        clans.AddMate();

        Take(clans, cart);

        Assert.Equal([Taken], clans.Heard(clans.A));
    }

    [Fact]
    public void WhatWaitsIsHeardBeforeWhatComesAfterIt()
    {
        var (clans, cart) = Loading();
        using var _ = clans;
        var notices = clans.Sim.Vehicles.Owners.Notices;
        clans.Sim.InTick(world => notices.Post(world, clans.A.Index, "first"));

        clans.Shows(Clans.SeatA);
        clans.Sim.InTick(world => notices.Post(world, clans.A.Index, "second"));

        Assert.Equal(["first", "second"], Hears(clans, 2));
    }

    /// <summary>
    /// The minute decides when the waiting messages leave the world's state, so it is part of the hash.
    /// </summary>
    [Fact]
    public void TheMinuteUnderWayIsInTheHash()
    {
        var (clans, cart) = Loading(inWorld: false);
        using var _ = clans;
        ulong Waiting()
        {
            var hasher = new StateHasher();
            clans.Sim.Vehicles.Owners.Notices.Hash(ref hasher);
            return hasher.Value;
        }

        Take(clans, cart);
        clans.Sim.RunSeconds(2);
        ulong before = Waiting();
        clans.Add(clans.A, 2000, 0);
        clans.Sim.RunSeconds(2);

        Assert.NotEqual(before, Waiting());
    }
}
