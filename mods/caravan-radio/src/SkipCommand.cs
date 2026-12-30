using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Player;

namespace CaravanRadio;

/// <summary>
/// <c>/skip</c> in the chat. Meitou has no hook for chat commands, so this patches the server's receipt of a chat line (HubChat.Receive), as it does
/// itself for <c>/quickload</c>. Every name here is internal to Meitou: when one is gone the radio plays on without the command.
/// </summary>
static class SkipCommand
{
    static Radio s_radio = null!;
    static ModContext s_context = null!;
    static Action<string> s_log = null!;
    static MethodInfo s_mayRun = null!, s_announce = null!, s_seat = null!;

    public static void Install(ModContext context, Radio radio)
    {
        (s_radio, s_context) = (radio, context);
        s_log = context.Log;
        try
        {
            var chat = typeof(World).Assembly.GetType("Meitou.Simulation.Replication.Hub.HubChat", throwOnError: true)!;
            var receive = Method(chat, "Receive");
            s_mayRun = Method(chat, "QuickCommandChecked");
            s_announce = Method(chat, "AnnounceWorld");
            var client = s_mayRun.GetParameters()[0].ParameterType;
            s_seat = AccessTools.PropertyGetter(client, "Seat") ?? throw new MissingMemberException(client.Name, "Seat");
            context.Harmony.Patch(receive, prefix: new HarmonyMethod(typeof(SkipCommand), nameof(BeforeReceive)));
        }
        catch (Exception e)
        {
            context.LogError($"/skip is not available, this Meitou's chat is different: {e.Message}");
        }
    }

    static MethodInfo Method(Type type, string name) => AccessTools.Method(type, name) ?? throw new MissingMethodException(type.Name, name);

    /// <summary>
    /// The biome whose music the player hears, as their game picks it: by the region they look at. Null when that is not known.
    /// </summary>
    static string? BiomeOf(PlayerSeat seat)
    {
        if (seat.ViewPosition is not { } at || s_context.Population.BiomeGroupAt(new Vector2(at.X, at.Z)) is not { } region) return null;

        int music = s_context.Data.Find(region)?.GetInt("music", -1) ?? -1;
        return music >= 0 && music < Schedule.Biomes.Length ? Schedule.Biomes[music] : null;
    }

    /// <summary>
    /// Takes the line out of the chat when it is the command. The chat's own check refuses a muted player, or one who writes too fast.
    /// </summary>
    static bool BeforeReceive(object __instance, object client, object clients, string text)
    {
        if (!text.Trim().Equals("/skip", StringComparison.OrdinalIgnoreCase)) return true;

        try
        {
            if (s_mayRun.Invoke(__instance, [client]) is not true || s_seat.Invoke(client, null) is not PlayerSeat seat) return false;
            if (s_radio.Skip(BiomeOf(seat)) is not { } title) return false;

            s_log($"{seat.Name} skipped {title}");
            s_announce.Invoke(__instance, [clients, $"{seat.Name} skipped {title}"]);
        }
        catch (Exception e)
        {
            s_log($"/skip failed: {e}");
        }

        return false;
    }
}
