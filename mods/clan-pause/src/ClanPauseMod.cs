using System.Reflection;
using HarmonyLib;
using Meitou.Game.Host.Replica;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Player;
using Meitou.Simulation.Replication;

namespace ClanPause;

/// <summary>
/// Lets any player of a Clans server pause it, as in co-op. Meitou stops a non-admin's pause twice: the player's own game does not send it
/// (ReplicaSession.RequestPause, since v0.48.0) and the server's gate takes it out (CommandGate.StripNonAdmin). One patch for each; everything
/// after the gate already treats both modes alike. Server and players load the same mod, and each patch only ever runs on its own side.
/// </summary>
public sealed class ClanPauseMod : IMod
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    static Action<ReplicaSession, bool, double, bool> s_ask = null!;
    static Func<ReplicaSession, double> s_ownSpeed = null!;

    public void Initialize(ModContext context)
    {
        // The public Admit, not the tiny private StripNonAdmin: the JIT may inline that one, and an inlined method can't be patched.
        var admit = typeof(CommandGate).GetMethod(nameof(CommandGate.Admit),
                [typeof(World), typeof(SimCommand), typeof(bool), typeof(SimCommand).MakeByRefType()])
            ?? throw new MissingMethodException(nameof(CommandGate), nameof(CommandGate.Admit));

        var session = typeof(ReplicaSession);
        var request = session.GetMethod(nameof(ReplicaSession.RequestPause), Type.EmptyTypes)
            ?? throw new MissingMethodException(session.Name, nameof(ReplicaSession.RequestPause));
        s_ask = (session.GetMethod("Ask", Private, [typeof(bool), typeof(double), typeof(bool)]) ?? throw new MissingMethodException(session.Name, "Ask"))
            .CreateDelegate<Action<ReplicaSession, bool, double, bool>>();
        s_ownSpeed = (session.GetProperty("OwnSpeed", Private)?.GetMethod ?? throw new MissingMemberException(session.Name, "OwnSpeed"))
            .CreateDelegate<Func<ReplicaSession, double>>();

        context.Harmony.Patch(admit, postfix: new HarmonyMethod(typeof(ClanPauseMod), nameof(KeepPause)));
        context.Harmony.Patch(request, postfix: new HarmonyMethod(typeof(ClanPauseMod), nameof(SendPause)));
        context.Log("ClanPause: non-admin pause allowed in Clans");
    }

    /// <summary>
    /// The server's side. Only the pause comes back: Forced (an admin's Shift+click) stays stripped, and speed and tick stay as the gate left them.
    /// </summary>
    static void KeepPause(SimCommand command, ref SimCommand admitted, CommandVerdict __result)
    {
        if (__result == CommandVerdict.Accepted && command is SetTimeScale { Paused: true } && admitted is SetTimeScale { Paused: false } stripped)
            admitted = stripped with { Paused = true };
    }

    /// <summary>
    /// The player's side: asks for the pause in exactly the case RequestPause leaves out, the way it does for everyone else. Ask also notes whether
    /// the player had a vote before, so that letting go of the pause leaves no speed vote behind (#3476).
    /// </summary>
    static void SendPause(ReplicaSession __instance)
    {
        if (__instance.CurrentSnapshot.Viewer.Mode == PlayerMode.FreeClans && !__instance.MayCheat)
            s_ask(__instance, true, s_ownSpeed(__instance), false);
    }
}
