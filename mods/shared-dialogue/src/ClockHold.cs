using System.Reflection;
using HarmonyLib;
using Meitou.Game.Host.Replica;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Player;
using Meitou.Simulation.Session;

namespace SharedDialogue;

/// <summary>
/// Stops the server's clock while a conversation holds it, around the policy that sets it from the players' votes every frame, paused or not. No vote
/// changes: on release the policy forgets what it applied, as after an empty server's pause, and applies the votes anew, a manual pause included.
/// </summary>
static class ClockHold
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static SharedTalks s_talks = null!;
    static FieldInfo s_applied = null!;
    static MethodInfo s_operatorOf = null!;

    /// <summary>The policy last seen and its operator's clock (RCON <c>speed</c>).</summary>
    static (object Policy, Func<PlayerSeat.ClockRequest?> Operator)? s_policy;

    static bool s_holding;

    /// <summary>The operator held the clock at the last frame.</summary>
    static volatile bool s_operated;

    public static void Install(ModContext context, SharedTalks talks)
    {
        s_talks = talks;
        var policy = typeof(ReplicaSession).Assembly.GetType("Meitou.Game.Host.ServerClockPolicy", throwOnError: true)!;
        s_applied = policy.GetField("_applied", Any) ?? throw new MissingFieldException(policy.Name, "_applied");
        s_operatorOf = policy.GetProperty("Operator", Any)?.GetMethod ?? throw new MissingMemberException(policy.Name, "Operator");
        var apply = policy.GetMethod("Apply", Any, [typeof(World), typeof(SimulationClock), typeof(double), typeof(double)])
            ?? throw new MissingMethodException(policy.Name, "Apply");
        context.Harmony.Patch(apply, new HarmonyMethod(typeof(ClockHold), nameof(Release)), new HarmonyMethod(typeof(ClockHold), nameof(Hold)));
    }

    static void Release(object __instance, World world, SimulationClock clock, double dt, out bool __state)
    {
        s_talks.Wait(dt);
        s_operated = OperatorOf(__instance) is not null;
        __state = s_talks.Holds(world) && !Overridden(world);
        if (!s_holding || __state) return;

        s_holding = false;
        s_applied.SetValue(__instance, null);
        clock.SetSpeed(clock.LastNonZeroSpeed);
    }

    static void Hold(SimulationClock clock, bool __state)
    {
        if (!__state) return;

        s_holding = true;
        if (clock.Speed != 0) clock.SetSpeed(0);
    }

    static PlayerSeat.ClockRequest? OperatorOf(object policy)
    {
        if (s_policy?.Policy != policy) s_policy = (policy, s_operatorOf.CreateDelegate<Func<PlayerSeat.ClockRequest?>>(policy));
        return s_policy!.Value.Operator();
    }

    /// <summary>Whether the operator or an admin's forced speed (Shift+click) beats the conversation.</summary>
    public static bool Overridden(World world) => s_operated || Forced(world);

    static bool Forced(World world)
    {
        foreach (var (_, request) in world.Players.ClockRequests())
        {
            if (request.Forced) return true;
        }
        return false;
    }
}
