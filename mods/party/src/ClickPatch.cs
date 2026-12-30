using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;

namespace Party;

/// <summary>
/// A click on a clanmate's character that the player may not control shows it in the character panel, as a click on another clan's does. Meitou sends
/// a select, which the server refuses, so the panel falls back to the player's own character. Every click, portrait, box and hotkey goes through
/// PlayerInterface.Select. A click on the tab of a squad the player may not control shows its leader: opening the squad is refused too, and must stay
/// so, since recruits join the open squad. Only what this player's own game asks for changes, never what the server allows.
/// </summary>
static class ClickPatch
{
    /// <summary>The frame of the last click turned into a look; the click's own "inspect nobody" follows in the same one.</summary>
    static long s_shownAt = -1;

    public static void Install(ModContext context)
    {
        try
        {
            var player = Host.PlayerType ?? throw new MissingMemberException("PlayerInterface");
            var select = AccessTools.Method(player, "Select", [typeof(IReadOnlyList<CharacterId>), typeof(bool), typeof(bool)])
                ?? throw new MissingMethodException(player.Name, "Select");
            var inspect = AccessTools.Method(player, "Inspect", [typeof(CharacterId)])
                ?? throw new MissingMethodException(player.Name, "Inspect");
            var say = AccessTools.Method(player, "Say") ?? throw new MissingMethodException(player.Name, "Say");
            context.Harmony.Patch(say, prefix: new HarmonyMethod(typeof(ClickPatch), nameof(BeforeSay)));
            context.Harmony.Patch(inspect, prefix: new HarmonyMethod(typeof(ClickPatch), nameof(BeforeInspect)));
            context.Harmony.Patch(select, prefix: new HarmonyMethod(typeof(ClickPatch), nameof(BeforeSelect)));
            context.Log("PlayerInterface.Select patched");
        }
        catch (Exception e)
        {
            context.LogError($"PlayerInterface.Select not patched, a click on a clanmate shows nothing again: {e.Message}");
        }
    }

    static bool BeforeSelect(object __instance, IReadOnlyList<CharacterId> ids)
    {
        if (ids.Count == 0 || Host.Snapshot is not { } snapshot) return true;

        foreach (var id in ids)
            if (!OthersOnly(snapshot, id)) return true;

        Host.Inspect(__instance, ids[0]);
        s_shownAt = Host.Frame;
        return false;
    }

    /// <summary>The tab of a squad the player does not control shows its leader.</summary>
    static bool BeforeSay(object __instance, object __0)
    {
        if (__0 is not ActiveSquadCommand { Squad: >= 0 } tab || Host.Snapshot is not { } snapshot) return true;

        foreach (var squad in snapshot.PlayerSquads)
        {
            if (squad.Id != tab.Squad) continue;
            if (squad.Members.Count == 0 || PartyModel.Mine(snapshot, squad)) return true;

            Host.Inspect(__instance, squad.Members[0]);
            return false;
        }

        return true;
    }

    static bool BeforeInspect(CharacterId target) => !target.IsNone || s_shownAt != Host.Frame;

    /// <summary>Whether the character is in a squad of the player's clan that the player does not control.</summary>
    static bool OthersOnly(WorldSnapshot snapshot, CharacterId id)
    {
        foreach (var squad in snapshot.PlayerSquads)
            if (squad.Members.Contains(id)) return !PartyModel.Mine(snapshot, squad);

        return false;
    }
}
