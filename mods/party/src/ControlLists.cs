using System.Reflection;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;

namespace Party;

/// <summary>
/// Writes a squad's control list. Meitou's own command is the owner's alone and turns a list with every non-owner on it into an open squad, so the list
/// is put in place as a load does it (FactionRoles.RestoreControl), then followed by what Leadership.Control does after a change.
/// </summary>
static class ControlLists
{
    static readonly MethodInfo? Restore = AccessTools.Method(typeof(FactionRoles), "RestoreControl", [typeof(int), typeof(IEnumerable<string>)]);
    /// <summary>The squads the owner stepped back from in Meitou's own Squads tab, whatever their lists say; missing before Meitou 0.57.0.</summary>
    static readonly FieldInfo? Marks = AccessTools.DeclaredField(typeof(FactionRoles), "_steppedBack");
    static readonly FieldInfo? Lists = AccessTools.Field(typeof(FactionRoles), "_squads");
    static readonly MethodInfo? KeepActive = AccessTools.Method(typeof(World).Assembly.GetType("Meitou.Simulation.Factions.SquadManagement"), "KeepActive", [typeof(World)]);
    static readonly PropertyInfo? Departures = AccessTools.Property(typeof(World), "Departures");
    static readonly MethodInfo? Return = Departures is null ? null : AccessTools.Method(Departures.PropertyType, "Return", [typeof(World)]);

    static bool Ready => Restore is not null && Lists?.FieldType == typeof(Dictionary<int, List<string>>) && KeepActive is not null && Return is not null;

    public static void Check(ModContext context)
    {
        if (!Ready) context.LogError("this Meitou version keeps control lists elsewhere: the Private and Shared buttons do nothing");
        if (Marks?.FieldType != typeof(HashSet<int>) && (Marks is not null || AccessTools.DeclaredMethod(typeof(FactionRoles), "OwnerSteppedBack") is not null))
            context.LogError("this Meitou version keeps the squads an owner stepped back from elsewhere: the clan cannot give the owner such a squad back");
    }

    /// <summary>The member keys of the clan: its seats' and its offline players' (seat 0 plays only where a person hosts).</summary>
    public static string[] MembersOf(World world, PlayerFaction faction)
    {
        bool hostPlays = world.Settings.Server is null;
        return [.. world.Players.Seats.Where(s => s.Faction == faction && (s.Id > 0 || hostPlays)).Select(s => s.MemberKey)
            .Concat(world.Players.Bindings.Where(b => b.Faction == faction).Select(b => b.PlayerId)).Distinct()];
    }

    /// <summary>Puts a list in place as a load does, and nothing else.</summary>
    public static void Write(FactionRoles roles, int squad, IReadOnlyList<string> keys) => Restore?.Invoke(roles, [squad, keys]);

    /// <summary>Whether the clan's owner stepped back from the squad with Meitou's own tick.</summary>
    public static bool OwnerSteppedBack(FactionRoles roles, int squad) => (Marks?.GetValue(roles) as HashSet<int>)?.Contains(squad) == true;

    /// <summary>
    /// Gives <paramref name="squad"/> the list <paramref name="keys"/>, or opens it to the clan (null); <paramref name="listAlone"/>: an owner who had
    /// stepped back obeys that list again. False when it cannot be done.
    /// </summary>
    public static bool Set(World world, PlayerFaction faction, Squad squad, IReadOnlyList<string>? keys, bool listAlone)
    {
        if (!Ready) return false;

        if (listAlone) (Marks?.GetValue(faction.Roles) as HashSet<int>)?.Remove(squad.Id);

        if (keys is null) ((Dictionary<int, List<string>>)Lists!.GetValue(faction.Roles)!).Remove(squad.Id);
        else Restore!.Invoke(faction.Roles, [squad.Id, keys]);

        foreach (var seat in world.Players.Seats)
        {
            if (seat.Id == 0 || seat.Faction != faction || faction.Roles.MayControl(squad.Id, seat.MemberKey)) continue;
            seat.Selection.RemoveAll(squad.Members.Contains);
        }
        KeepActive!.Invoke(null, [world]);
        Return!.Invoke(Departures!.GetValue(world), [world]);
        return true;
    }
}
