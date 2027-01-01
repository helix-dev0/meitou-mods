using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Meitou.Data.Ui;
using Meitou.Game;
using Meitou.Game.Ui.Hud;
using Meitou.Game.Ui.Kit;
using Meitou.Modding;

namespace Stockroom.Window;

/// <summary>
/// What the canvas for mods leaves out: clicks on anything, the scrollbar, the search box, lines, item icons and the camera. All of it is Meitou's
/// own interface, reached through the publicized references and not promised to mods. Should an update change one, the window goes on without it and
/// says so once in the log.
/// </summary>
static class Kit
{
    enum Part { Canvas, Search, Lines, Icons, Camera }

    static readonly bool[] s_lost = new bool[5];
    static readonly Dictionary<ulong, string> s_names = [];
    static ModContext? s_context;
    static PlayerInterface? s_player;
    static KitCanvas? s_canvas;
    static FieldInfo? s_field;

    public static void Start(ModContext context) => s_context = context;

    static void Lost(Part part, Exception e)
    {
        s_lost[(int)part] = true;
        s_context?.LogError(part switch
        {
            Part.Canvas => "Meitou's widgets are out of reach: plain buttons take the clicks and there is no scrollbar",
            Part.Search => "Meitou's search box is out of reach: the window has none",
            Part.Lines => "Meitou's line drawing is out of reach: the production cards stand without lines",
            Part.Icons => "Meitou's item icons are out of reach: names only",
            _ => "Meitou's camera is out of reach: clicking a place does not move it",
        } + " (" + e.Message + ")");
    }

    /// <summary>Once a frame, from the frame hook: the player's interface of this world, for icons and the camera.</summary>
    public static void Watch(ModFrame frame)
    {
        if (s_lost[(int)Part.Icons] && s_lost[(int)Part.Camera]) return;
        try { s_player = Player(frame); }
        catch (Exception e)
        {
            Lost(Part.Icons, e);
            Lost(Part.Camera, e);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static PlayerInterface Player(ModFrame frame) => frame.Ui;

    /// <summary>Whether the pointer is on <paramref name="rect"/> and whether it was clicked, with no look of its own.</summary>
    public static (bool Hovered, bool Clicked) Click(IMeitouCanvas ui, ulong id, UiRect rect)
    {
        if (!s_lost[(int)Part.Canvas])
        {
            try { return Interact(ui, id, rect); }
            catch (Exception e) { Lost(Part.Canvas, e); }
        }
        if (!s_names.TryGetValue(id, out var name)) s_names[id] = name = "row" + id;
        return (false, ui.Button(name, rect, ""));
    }

    /// <summary>The pointer in the canvas's pixels; <paramref name="otherwise"/> when the kit is out of reach.</summary>
    public static Vector2 Pointer(IMeitouCanvas ui, Vector2 otherwise)
    {
        if (s_lost[(int)Part.Canvas]) return otherwise;
        try { return At(ui); }
        catch (Exception e)
        {
            Lost(Part.Canvas, e);
            return otherwise;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static Vector2 At(IMeitouCanvas ui) => Of(ui).Input.Pointer;

    /// <summary>Whether the left button went down this frame.</summary>
    public static bool Pressed(IMeitouCanvas ui)
    {
        if (s_lost[(int)Part.Canvas]) return false;
        try { return JustPressed(ui); }
        catch (Exception e)
        {
            Lost(Part.Canvas, e);
            return false;
        }
    }

    /// <summary>Clips to a scrolling area with no frame of its own and answers how far it is scrolled. End it with the canvas's EndScrollWell.</summary>
    public static float BeginScroll(IMeitouCanvas ui, string id, UiRect rect, float content)
    {
        if (!s_lost[(int)Part.Canvas])
        {
            try { return Scroll(ui, id, rect, content); }
            catch (Exception e) { Lost(Part.Canvas, e); }
        }
        return ui.BeginScrollWell(id, rect, content);
    }

    public static void EndScroll(IMeitouCanvas ui, string id, UiRect rect, float content)
    {
        ui.EndScrollWell();
        if (s_lost[(int)Part.Canvas]) return;
        try { Bar(ui, id, rect, content); }
        catch (Exception e) { Lost(Part.Canvas, e); }
    }

    /// <summary>Meitou's search box; the text typed. False: there is none to be had.</summary>
    public static bool Search(IMeitouCanvas ui, UiRect rect, ref string query)
    {
        if (s_lost[(int)Part.Search] || s_lost[(int)Part.Canvas]) return false;
        try
        {
            query = Box(ui, rect, query);
            return true;
        }
        catch (Exception e)
        {
            Lost(Part.Search, e);
            return false;
        }
    }

    /// <summary>Drops what is being typed, so the keyboard goes back to the game when the window closes on it.</summary>
    public static void StopTyping()
    {
        if (s_lost[(int)Part.Search] || s_canvas is null) return;
        try { Cancel(); }
        catch (Exception) { s_canvas = null; }
    }

    public static void Line(IMeitouCanvas ui, Vector2 a, Vector2 b, float thickness, Vector4 colour)
    {
        if (s_lost[(int)Part.Lines] || s_lost[(int)Part.Canvas]) return;
        try { Stroke(ui, a, b, thickness, colour); }
        catch (Exception e) { Lost(Part.Lines, e); }
    }

    public static bool HasLines => !s_lost[(int)Part.Lines] && !s_lost[(int)Part.Canvas];

    /// <summary>The item's inventory picture, fitted in <paramref name="box"/>. False while it is not loaded, or when there are no icons.</summary>
    public static bool Icon(IMeitouCanvas ui, string item, UiRect box, float alpha = 1, float grey = 0)
    {
        if (s_lost[(int)Part.Icons] || s_lost[(int)Part.Canvas] || s_player is null || item.Length == 0) return false;
        try { return Picture(ui, s_player, item, box, alpha, grey); }
        catch (Exception e)
        {
            Lost(Part.Icons, e);
            return false;
        }
    }

    /// <summary>Moves the camera to a place. False when it cannot go there.</summary>
    public static bool Focus(Vector3 position)
    {
        if (s_lost[(int)Part.Camera] || s_player is null) return false;
        try { return Fly(s_player, position); }
        catch (Exception e)
        {
            Lost(Part.Camera, e);
            return false;
        }
    }

    // Each reach into the game's internals stands in its own method, so that a missing member throws here, inside a catch.

    [MethodImpl(MethodImplOptions.NoInlining)]
    static KitCanvas Of(IMeitouCanvas ui)
    {
        // The adapter keeps the kit's canvas in a constructor parameter, which has no name to compile against.
        s_field ??= typeof(ModKitCanvasAdapter).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .First(f => f.FieldType == typeof(KitCanvas));
        return s_canvas = (KitCanvas)s_field.GetValue(ui)!;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static (bool, bool) Interact(IMeitouCanvas ui, ulong id, UiRect rect)
    {
        var (hovered, _, clicked, _, _) = Of(ui).Input.Interact(id, rect);
        return (hovered, clicked);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool JustPressed(IMeitouCanvas ui) => Of(ui).Input.LeftJustPressed;

    [MethodImpl(MethodImplOptions.NoInlining)]
    static float Scroll(IMeitouCanvas ui, string id, UiRect rect, float content)
    {
        var canvas = Of(ui);
        float offset = canvas.Input.Scroll(KitMotion.Id(((ModKitCanvasAdapter)ui)._scope, id), rect, content);
        canvas.Renderer.PushClip(rect);
        return offset;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Bar(IMeitouCanvas ui, string id, UiRect rect, float content) =>
        Of(ui).Scrollbar(KitMotion.Id(((ModKitCanvasAdapter)ui)._scope, id), rect, content);

    const ulong SearchId = 0x53746f636b510001UL, ClearId = 0x53746f636b510002UL;

    [MethodImpl(MethodImplOptions.NoInlining)]
    static string Box(IMeitouCanvas ui, UiRect rect, string query) =>
        MeitouPanelHelpers.DrawSearchBox(Of(ui), SearchId, ClearId, rect, query, "Search", ui.Scale, showSearchIcon: false);

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Cancel() => s_canvas!.Input.CancelEdit();

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Stroke(IMeitouCanvas ui, Vector2 a, Vector2 b, float thickness, Vector4 colour) => Of(ui).Renderer.Line(a, b, thickness, colour);

    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool Picture(IMeitouCanvas ui, PlayerInterface player, string item, UiRect box, float alpha, float grey)
    {
        if (MeitouPanelHelpers.ItemIconTexture(player, item, "", "") is not { } texture) return false;
        var fit = MeitouPanelHelpers.FitAspect(box, texture.Width, texture.Height);
        Of(ui).Renderer.Texture(texture.Sampled, fit, new Vector4(0, 0, 1, 1), new Vector4(1, 1, 1, alpha), flipV: texture.FlipV, grayscale: grey);
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool Fly(PlayerInterface player, Vector3 position)
    {
        if (!player.Session.Camera.InRange(position)) return false;
        player.FocusPosition(position);
        return true;
    }
}
