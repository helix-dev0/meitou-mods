using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;

namespace Party;

/// <summary>
/// Meitou lets a clan's owner control every squad (FactionRoles.MayControl, SquadView.ControlledBy). Here the owner obeys a squad's list like everyone
/// else, unless the list names no current member: an owner-only squad (an empty list) stays the owner's, and no squad is ever left to nobody.
/// Meitou's own ticks (FactionRoles.SetControl) write the lists without the owner, so a tick for someone else is made to leave the owner's part as it was.
/// Two later Meitou rules would get round a private squad: a leader's ticks (0.61.0) and the owner's own characters staying in the world (0.58.0).
/// </summary>
static class OwnerPatch
{
    /// <summary>The member keys of each clan, by its roles; replaced whole on the tick's thread, read by any.</summary>
    static readonly ConditionalWeakTable<FactionRoles, string[]> Members = [];

    public static void Install(ModContext context)
    {
        const string Lost = "the clan owner controls every squad again";
        Patch(context, typeof(FactionRoles), nameof(FactionRoles.MayControl), nameof(AfterMayControl), Lost);
        Patch(context, typeof(SquadView), nameof(SquadView.ControlledBy), nameof(AfterControlledBy), Lost);
        Patch(context, typeof(FactionRoles), "SetControl", nameof(AfterSetControl), "the owner's ticks in Meitou's Squads tab can cost the owner the squad", nameof(BeforeSetControl));
        Patch(context, Factions("Leadership"), "ApplySquadControl", null, "a leader can tick themselves onto a clanmate's private squad in Meitou's Squads tab",
            nameof(BeforeApplySquadControl), since: new(0, 61, 0));
        Patch(context, Factions("ClanMembership"), "IsOwnersOwn", nameof(AfterIsOwnersOwn),
            "a private squad with one of the owner's own characters stays in the world when its player logs off", since: new(0, 58, 0));
    }

    static Type? Factions(string name) => typeof(World).Assembly.GetType("Meitou.Simulation.Factions." + name);

    /// <summary>A method missing from a Meitou older than <paramref name="since"/>, which brought it, is as it should be; else it is an error.</summary>
    static void Patch(ModContext context, Type? type, string method, string? postfix, string otherwise, string? prefix = null, Version? since = null)
    {
        try
        {
            var target = type is null ? null : AccessTools.Method(type, method);
            if (target is null && since is not null && typeof(World).Assembly.GetName().Version < since)
            {
                context.Log($"{method} is not in this Meitou version: nothing to patch");
                return;
            }

            if (target is null) throw new MissingMethodException(type?.Name, method);
            context.Harmony.Patch(target, prefix is null ? null : new HarmonyMethod(typeof(OwnerPatch), prefix),
                postfix is null ? null : new HarmonyMethod(typeof(OwnerPatch), postfix));
            context.Log($"{type!.Name}.{method} patched");
        }
        catch (Exception e)
        {
            context.LogError($"{type?.Name}.{method} not patched, {otherwise}: {e.Message}");
        }
    }

    /// <summary>Tells the patch who belongs to the clan now.</summary>
    public static void SetMembers(FactionRoles roles, string[] keys)
    {
        if (!Members.TryGetValue(roles, out var known) || !known.AsSpan().SequenceEqual(keys)) Members.AddOrUpdate(roles, keys);
    }

    static void AfterMayControl(FactionRoles __instance, int squad, string key, ref bool __result)
    {
        if (!__result || key != __instance.Owner) return;
        if (__instance.ControllersOf(squad) is not { Count: > 0 } list || list.Contains(key)) return;

        __result = Members.TryGetValue(__instance, out var members) && !list.Any(members.Contains);
    }

    /// <summary>Whether the squad's list lets the owner control it, whatever the owner's own "steps back" mark says.</summary>
    static void BeforeSetControl(FactionRoles __instance, int squad, IReadOnlyList<string> members, out bool __state) =>
        __state = __instance.ControllersOf(squad) is not { } list || list.Contains(__instance.Owner!) || !list.Any(members.Contains);

    static void AfterSetControl(FactionRoles __instance, int squad, string key, IReadOnlyList<string> members, bool __state, bool __result)
    {
        if (!__result || __instance.Owner is not { } owner || key == owner) return;

        var list = __instance.ControllersOf(squad);
        // An open squad or one with the owner on its list has got a list without the owner.
        if (__state && list is not null && !list.Contains(owner)) ControlLists.Write(__instance, squad, [.. list, owner]);
        // Everybody but the owner is on the list, which Meitou takes for an open squad.
        else if (!__state && list is null) ControlLists.Write(__instance, squad, [.. members.Where(m => m != owner)]);
    }

    /// <summary>A leader who is not the owner changes who controls a squad only while they control it, as with Party's own buttons.</summary>
    static bool BeforeApplySquadControl(World world, PlayerSeat seat, SquadControlCommand command)
    {
        var roles = seat.Faction.Roles;
        if (seat.Id == 0 || roles.RoleOf(seat.MemberKey) != FactionRole.Leader || roles.MayControl(command.Squad, seat.MemberKey)) return true;

        world.Post(command, "You do not control that squad.");
        return false;
    }

    /// <summary>
    /// A squad the owner may not control is not the owner's own, so it leaves with its players. Until the clan's members are told (SetMembers), Meitou's
    /// answer stands: MayControl would refuse the owner even a list that names only former members.
    /// </summary>
    static void AfterIsOwnersOwn(PlayerFaction faction, int squad, ref bool __result)
    {
        if (__result && Members.TryGetValue(faction.Roles, out _)) __result = faction.Roles.MayControl(squad, faction.Roles.Owner!);
    }

    /// <summary>The same rule for what a player's own game shows. Seat 0 is a host's own game, which is never asked for its list.</summary>
    static void AfterControlledBy(SquadView __instance, int seat, bool owner, ref bool __result)
    {
        if (!__result || !owner || seat == 0 || __instance.Controllers is not { } list || list.Contains(seat)) return;

        __result = list.Count == 0 && __instance.OfflineControllers == 0;
    }
}
