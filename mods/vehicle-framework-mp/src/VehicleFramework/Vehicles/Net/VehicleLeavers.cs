using System.Reflection;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Player;

namespace VehicleFramework.Vehicles;

/// <summary>
/// A player who leaves a server while a clanmate stays. Clan squads are open, so the engine keeps its characters in the world (it takes out
/// only those nobody connected may command) and one of them may pull on. The cart stops and the bar is freed, unless a clanmate drives it.
/// An animal in the shafts (<see cref="VehicleDefinition.DraughtSeat"/>) stays harnessed: it pulls only for who drives.
/// </summary>
sealed class VehicleLeavers(VehicleSystem vehicles)
{
    /// <summary>
    /// The seats connected at the last step: the network's state, not the world's, so neither hashed nor saved.
    /// </summary>
    readonly HashSet<int> _present = [];

    /// <summary>
    /// The member who brought a character into its clan; the engine has no public way to ask (PATCHES.md "Whose character it is"). Null when
    /// the engine no longer has it: whoever ordered the vehicle last answers then.
    /// </summary>
    internal static readonly Func<CharacterCold, string?>? JoinedWith = Find();

    static Func<CharacterCold, string?>? Find()
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        return typeof(CharacterCold).GetProperty("JoinedWith", Any) is { GetMethod: { } get } p && p.PropertyType == typeof(string)
            ? get.CreateDelegate<Func<CharacterCold, string?>>()
            : null;
    }

    /// <summary>
    /// Says in the log when the engine's mark is gone (from the framework's <see cref="IMod.Initialize"/>).
    /// </summary>
    internal static void Check(ModContext mod)
    {
        if (JoinedWith is null) mod.LogError("a cart goes by its last order, not by whose its puller is, when a player leaves: CharacterCold.JoinedWith is gone");
    }

    public void Step(World world)
    {
        if (world.Settings.Server is null) return;

        foreach (var seat in world.Players.Seats)
        {
            if (seat.Id == 0) continue;
            if (!seat.Away) _present.Add(seat.Id);
            else if (_present.Remove(seat.Id)) LetGo(world, seat.Id);
        }
    }

    /// <summary>
    /// Every walker at a bar that <paramref name="left"/> answers for lets go.
    /// </summary>
    void LetGo(World world, int left)
    {
        var table = world.Characters;
        foreach (var v in vehicles.All)
            for (int s = 0; s < v.Riders.Length; s++)
                if (v.Definition.Seats[s].Walks && !v.Definition.DraughtSeat(s) && table.TryResolveNext(v.Riders[s], out int slot) && table.Cold(slot) is { } cold
                    && Answers(world, v, cold) == left)
                    VehicleRiders.Leave(world, v, s, slot, LeaveReason.Other);
    }

    /// <summary>
    /// The seat of the player who answers for a walker at a bar: who gave the pull order that is being carried out, else whose character it is,
    /// else who ordered the vehicle last (0: nobody).
    /// </summary>
    static int Answers(World world, Vehicle v, CharacterCold cold)
    {
        if (v.Orderer != 0 && (v.PlayerMove is not null || VehicleConvoys.UnderWay(v))) return v.Orderer;

        return SeatOf(world, cold) ?? v.Orderer;
    }

    /// <summary>
    /// The seat of the player whose character <paramref name="cold"/> is (null: nobody's).
    /// </summary>
    static int? SeatOf(World world, CharacterCold cold)
    {
        if (JoinedWith?.Invoke(cold) is not { } member || world.Players.Of(cold.Faction) is not { } clan) return null;
        // As the engine reads the mark: the owner's characters in a squad only one other member controls are not the owner's.
        if (member == clan.Roles.Owner && clan.Roles.ControllersOf(cold.SquadId) is { Count: 1 } only && only[0] != member) return null;

        return world.Players.Seats.FirstOrDefault(s => s.Id > 0 && s.MemberKey == member)?.Id;
    }
}
