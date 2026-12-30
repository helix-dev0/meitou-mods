using System.Reflection;
using System.Runtime.CompilerServices;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Kit;
using Meitou.Modding;

namespace Foreman.Window;

/// <summary>
/// The two widgets of Meitou's kit that its canvas for mods leaves out: the scrollbar of a scroll well and a text field. Both are reached through the
/// publicized references. Should an update change them, the window goes on without: no bar is drawn, and an outfit's name cannot be typed.
/// </summary>
static class Kit
{
    static FieldInfo? s_canvas;
    static bool s_broken;
    static KitCanvas? s_last;

    static void Lost(ModContext context, Exception e)
    {
        s_broken = true;
        context.LogError($"Meitou's scrollbar and text field are out of reach, the window does without: {e.Message}");
    }

    public static void Scrollbar(ModContext context, IMeitouCanvas ui, string well, UiRect rect, float content)
    {
        if (s_broken) return;
        try { Bar(ui, well, rect, content); }
        catch (Exception e) { Lost(context, e); }
    }

    /// <summary>A label that becomes a text field on a click; the new text once it is entered, else null. False: not to be had.</summary>
    public static bool Name(ModContext context, IMeitouCanvas ui, ulong id, UiRect rect, string now, out string? entered)
    {
        entered = null;
        if (s_broken) return false;
        try
        {
            entered = Field(ui, id, rect, now);
            return true;
        }
        catch (Exception e)
        {
            Lost(context, e);
            return false;
        }
    }

    /// <summary>Drops a name being typed, so the keyboard goes back to the game when the window closes on it.</summary>
    public static void StopTyping()
    {
        if (s_broken || s_last is null) return;
        try { Cancel(); }
        catch (Exception) { s_last = null; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static KitCanvas Of(IMeitouCanvas ui)
    {
        s_canvas ??= typeof(ModKitCanvasAdapter).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).First(f => f.FieldType == typeof(KitCanvas));
        return s_last = (KitCanvas)s_canvas.GetValue(ui)!;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Bar(IMeitouCanvas ui, string well, UiRect rect, float content) =>
        Of(ui).Scrollbar(KitMotion.Id(((ModKitCanvasAdapter)ui)._scope, well), rect, content);

    [MethodImpl(MethodImplOptions.NoInlining)]
    static string? Field(IMeitouCanvas ui, ulong id, UiRect rect, string now) => Of(ui).EditableLabel(id, rect, now, canEdit: true, fontSize: 15f);

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Cancel() => s_last!.Input.CancelEdit();
}
