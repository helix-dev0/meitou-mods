using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Game.Host.Replica;
using Meitou.Modding;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using Meitou.Simulation.Dialogue;

namespace SharedDialogue;

/// <summary>The conversation window in both interface styles. A watched one takes no pick: its replies are dimmed and other mods' replies aren't asked for. The
/// talker's says who watches.</summary>
static class ReadOnlyWindow
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const float Dim = 0.55f;

    static PropertyInfo s_renderer = null!;
    static MethodInfo s_push = null!, s_pop = null!;


    public static void Install(ModContext context)
    {
        s_renderer = typeof(ReplicaSession).Assembly.GetType("Meitou.Game.Ui.Kit.KitCanvas", throwOnError: true)!.GetProperty("Renderer", Any)
            ?? throw new MissingMemberException("KitCanvas", "Renderer");
        s_push = s_renderer.PropertyType.GetMethod("PushOpacity", Any, [typeof(float)]) ?? throw new MissingMethodException("MeitouUiRenderer", "PushOpacity");
        s_pop = s_renderer.PropertyType.GetMethod("PopOpacity", Any, Type.EmptyTypes) ?? throw new MissingMethodException("MeitouUiRenderer", "PopOpacity");
        Patch(context, "Meitou.Game.Ui.DialogueWindow", "Choose", nameof(Allowed));
        Patch(context, "Meitou.Game.Ui.DialogueWindow", "ModReplies", nameof(NoReplies));
        Patch(context, "Meitou.Game.Ui.DialogueChoiceLayout", "AddChoices", nameof(Dress));
        Patch(context, "Meitou.Game.Ui.Hud.MeitouDialogueWindow", "DrawChoices", nameof(Fade), nameof(Unfade));
        Patch(context, "Meitou.Game.Ui.Hud.MeitouDialogueWindow", "DrawPlayerMeta", nameof(Name));
    }

    static void Patch(ModContext context, string type, string method, string prefix, string? postfix = null)
    {
        var target = typeof(ReplicaSession).Assembly.GetType(type, throwOnError: true)!.GetMethod(method, Any) ?? throw new MissingMethodException(type, method);
        context.Harmony.Patch(target, new HarmonyMethod(typeof(ReadOnlyWindow), prefix), postfix is null ? null : new HarmonyMethod(typeof(ReadOnlyWindow), postfix));
    }

    static bool Allowed() => Watcher.Talker is null;

    static bool NoReplies(ref IReadOnlyList<UiDialogueReply> __result)
    {
        if (Watcher.Talker is null) return true;

        __result = [];
        return false;
    }

    /// <summary>Faithful style: the replies' colours, and the watchers in the free strip between the player's name and the panel's right side.</summary>
    static void Dress(List<UiControl> controls, UiControl area, ref Vector4 colour, ref Vector4 hover)
    {
        if (Watcher.Talker is not null) hover = colour = colour with { W = Dim };
        if (Watcher.WatchedBy is not { } watched || controls.FirstOrDefault(c => c.Name == "PlayerName") is not { } name) return;

        float x = name.Bounds.X + name.Bounds.Width + 8, right = area.Bounds.X + area.Bounds.Width, top = name.Bounds.Y + name.Bounds.Height * 0.2f;
        controls.Add(new("shared-dialogue-watching", "TextBox", new(x, top, right - x, area.Bounds.Y - top), watched, "", "", true,
            new Dictionary<string, string> { ["FontName"] = "Kenshi_StandardFont_Medium", ["TextAlign"] = "Left Top", ["WordWrap"] = "true" }, Vector4.Zero,
            TextColour: colour, Pickable: false));
    }

    /// <summary>Meitou style: the watchers after the player's name.</summary>
    static void Name(ref ConversationView talk)
    {
        if (Watcher.WatchedBy is { } watched) talk = talk with { PlayerName = $"{talk.PlayerName}   {watched}" };
    }

    static void Fade(object canvas, out bool __state)
    {
        __state = Watcher.Talker is not null;
        if (__state) s_push.Invoke(s_renderer.GetValue(canvas), [Dim]);
    }

    static void Unfade(object canvas, bool __state)
    {
        if (__state) s_pop.Invoke(s_renderer.GetValue(canvas), null);
    }
}
