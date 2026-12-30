using System.Reflection;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Dialogue;
using Meitou.Simulation.Player;

namespace SharedDialogue;

/// <summary>
/// Gives a watcher the talker's conversation where the server asks for the watcher's own (World.MakeSeatViews), so the watcher's game opens its real
/// window. Runs on several threads at once: it only reads.
/// </summary>
static class Projection
{
    static SharedTalks s_talks = null!;
    static Func<DialogueSystem, World, int, ConversationView?> s_viewOf = null!;

    public static void Install(ModContext context, SharedTalks talks)
    {
        s_talks = talks;
        s_viewOf = (typeof(DialogueSystem).GetMethod("ViewOf", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(World), typeof(int)])
            ?? throw new MissingMethodException(nameof(DialogueSystem), "ViewOf")).CreateDelegate<Func<DialogueSystem, World, int, ConversationView?>>();
        var publish = typeof(DialogueSystem).GetMethod(nameof(DialogueSystem.PublishConversation), [typeof(World), typeof(PlayerSeat)])
            ?? throw new MissingMethodException(nameof(DialogueSystem), nameof(DialogueSystem.PublishConversation));
        context.Harmony.Patch(publish, postfix: new HarmonyMethod(typeof(Projection), nameof(Share)));
    }

    static void Share(DialogueSystem __instance, World world, PlayerSeat seat, ref ConversationView? __result)
    {
        if (s_talks.Current is not { } table || table.World != world) return;

        // The clan is asked again here: a seat may have changed clans since the table was made, and nobody else may read the conversation.
        if (__result is null && table.TalkerOf.TryGetValue(seat.Id, out int talker) && world.Players.Seat(talker)?.Faction == seat.Faction
            && s_viewOf(__instance, world, talker) is { } view)
        {
            __result = Quoted(view);
        }
    }

    /// <summary>The view with the talker's last reply above the line that answers it.</summary>
    internal static ConversationView Quoted(ConversationView view)
    {
        string said = view.PlayerName + ": ";
        return view.Log is [.., var reply, var line] && reply.StartsWith(said, StringComparison.Ordinal) && line.EndsWith(view.Text, StringComparison.Ordinal)
            ? view with { Text = $"{said}\"{reply[said.Length..]}\"\n\n{view.Text}" }
            : view;
    }
}
