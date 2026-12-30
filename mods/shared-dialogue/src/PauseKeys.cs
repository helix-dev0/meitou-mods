using System.Reflection;
using HarmonyLib;
using Meitou.Game.Host.Replica;
using Meitou.Modding;
using Meitou.Simulation.Session;

namespace SharedDialogue;

/// <summary>
/// While a conversation holds the world, the pause key and the speed buttons ask for nothing (an admin's forced speed still does), and the PAUSED banner
/// says who is talking.
/// </summary>
static class PauseKeys
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Install(ModContext context)
    {
        var session = typeof(ReplicaSession);
        var ask = session.GetMethod("Ask", Any, [typeof(bool), typeof(double), typeof(bool)]) ?? throw new MissingMethodException(session.Name, "Ask");
        var withdraw = session.GetMethod("Withdraw", Any, Type.EmptyTypes) ?? throw new MissingMethodException(session.Name, "Withdraw");
        var pausedBy = session.Assembly.GetType("Meitou.Game.Ui.Hud.ClockVotes", throwOnError: true)!.GetMethod("PausedBy", Any, [typeof(ClockView)])
            ?? throw new MissingMethodException("ClockVotes", "PausedBy");
        context.Harmony.Patch(ask, new HarmonyMethod(typeof(PauseKeys), nameof(MayAsk)));
        context.Harmony.Patch(withdraw, new HarmonyMethod(typeof(PauseKeys), nameof(MayWithdraw)));
        context.Harmony.Patch(pausedBy, postfix: new HarmonyMethod(typeof(PauseKeys), nameof(NameTalker)));
    }

    static bool MayAsk(bool forced) => forced || Watcher.HeldBy is null;

    static bool MayWithdraw() => Watcher.HeldBy is null;

    static void NameTalker(ref string? __result)
    {
        if (Watcher.HeldBy is { } talking) __result = __result is null ? talking : $"{__result}. {talking}";
    }
}
