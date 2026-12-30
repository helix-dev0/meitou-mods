using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;

namespace Party;

/// <summary>
/// The squad bar has a tab for every squad of the clan with members in it (SquadPanel.SquadTabSquads, which both interfaces, the stepper and the tab
/// alerts ask). This leaves out the squads the player may not control, unless the player wants them; the party window shows those clanmates.
/// </summary>
static class SquadBar
{
    static WindowSettings? s_settings;

    public static void Install(ModContext context, WindowSettings settings)
    {
        s_settings = settings;
        try
        {
            var target = AccessTools.Method(typeof(IMeitouCanvas).Assembly.GetType("Meitou.Game.Ui.SquadPanel"), "SquadTabSquads");
            if (target?.ReturnType != typeof(List<SquadView>)) throw new MissingMethodException("SquadPanel", "SquadTabSquads");

            context.Harmony.Patch(target, postfix: new HarmonyMethod(typeof(SquadBar), nameof(AfterTabs)));
            context.Log("SquadPanel.SquadTabSquads patched");
        }
        catch (Exception e)
        {
            context.LogError($"SquadPanel.SquadTabSquads not patched, the squad bar shows every squad again: {e.Message}");
        }
    }

    /// <summary>The list is made anew at each call. The open squad always keeps its tab, so that the bar never shows a squad under another's name.</summary>
    static void AfterTabs(List<SquadView> __result)
    {
        if (s_settings is not { OthersTabs: false } || Host.Snapshot is not { } snapshot) return;

        __result.RemoveAll(squad => squad.Id != snapshot.ActiveSquad && !PartyModel.Mine(snapshot, squad));
    }
}
