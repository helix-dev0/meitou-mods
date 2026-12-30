using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Game.Ui.Kit;
using Meitou.Modding;
using Meitou.Simulation;

namespace Party;

/// <summary>
/// What Meitou's native HUD has and its mod API leaves out, by name: the dock's place (HudComposer.Layout), the pointer, the player's bar colours and the
/// live portraits. When a Meitou update renames one, <see cref="Install"/> says so and the classic window shows in both interfaces.
/// </summary>
static class Hud
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly Assembly Game = typeof(IMeitouCanvas).Assembly;
    static readonly Type? Composer = Game.GetType("Meitou.Game.Ui.Hud.HudComposer"), Canvas = Game.GetType("Meitou.Game.Ui.Kit.KitCanvas"),
        Input = Game.GetType("Meitou.Game.Ui.Kit.KitInput"), Renderer = Game.GetType("Meitou.Game.Rendering.Ui.MeitouUiRenderer"),
        Portraits = Game.GetType("Meitou.Game.Ui.PortraitBar"), Player = Game.GetType("Meitou.Game.PlayerInterface");

    static readonly FieldInfo? Inner = Game.GetType("Meitou.Modding.ModKitCanvasAdapter")?.GetFields(Any).FirstOrDefault(f => f.FieldType == Canvas);
    static readonly FieldInfo? Scope = Game.GetType("Meitou.Modding.ModKitCanvasAdapter")?.GetField("_scope", Any);
    static readonly MethodInfo? Interacts = Input?.GetMethod("Interact", Any), Bars = Canvas?.GetMethod("MedicalBar", Any),
        Pictures = Renderer?.GetMethod("Texture", Any), Discs = Renderer?.GetMethod("Rect", Any), Lines = Renderer?.GetMethod("Line", Any),
        ScrollBars = Canvas?.GetMethod("Scrollbar", Any),
        Ids = Game.GetType("Meitou.Game.Ui.Kit.KitMotion")?.GetMethod("Id", Any | BindingFlags.Static, [typeof(uint), typeof(string)]), Cells = Portraits?.GetMethod("MemberCellsById", Any);
    static readonly FieldInfo? Atlas = Composer?.GetField("_portraitAtlas", Any), AtlasWidth = Composer?.GetField("_portraitAtlasW", Any),
        AtlasHeight = Composer?.GetField("_portraitAtlasH", Any);
    static readonly FieldInfo? Known = Portraits?.GetField("_byIdScratch", Any), CellsValid = Portraits?.GetField("_cellsValid", Any);
    static readonly PropertyInfo? NativeHud = Player?.GetProperty("NativeMeitouHud", Any);

    static bool s_installed;
    static Dictionary<CharacterId, int> s_cells = [];

    /// <summary>The characters whose portraits the dock shows, on top of the squad bar's.</summary>
    public static readonly List<CharacterId> Shown = [];

    /// <summary>Whether the player uses the Meitou interface and the dock can be drawn in it.</summary>
    public static bool Native => s_installed && Host.Player is { } p && NativeHud?.GetValue(p) is true;

    static object? Current => Host.Player is { } p ? Host.Get(p, "HudComposer") : null;

    public static bool Install(ModContext context)
    {
        try
        {
            object?[] needed = [Inner, Scope, Interacts, Bars, Pictures, Discs, Lines, ScrollBars, Ids, Cells, Atlas, AtlasWidth, AtlasHeight, Known, CellsValid, NativeHud, Composer?.GetProperty("Layout", Any),
                Composer?.GetProperty("Config", Any), Input?.GetProperty("Pointer", Any), Input?.GetProperty("LeftDown", Any)];
            if (Array.IndexOf(needed, null) is >= 0 and var missing) throw new MissingMemberException($"HUD member {missing} not found");

            var cache = Portraits!.GetMethod("EnsureMemberCache", Any, [typeof(bool)]) ?? throw new MissingMethodException("PortraitBar", "EnsureMemberCache");
            var assign = Game.GetType("Meitou.Game.Ui.PortraitCellTable")?.GetMethod("Assign", Any, [typeof(IReadOnlyList<CharacterId>)])
                ?? throw new MissingMethodException("PortraitCellTable", "Assign");
            context.Harmony.Patch(cache, prefix: new HarmonyMethod(typeof(Hud), nameof(BeforeMemberCache)));
            context.Harmony.Patch(assign, prefix: new HarmonyMethod(typeof(Hud), nameof(BeforeAssign)));
            return s_installed = true;
        }
        catch (Exception e)
        {
            context.LogError($"no dock in the Meitou interface, the classic window shows instead: {e.Message}");
            return false;
        }
    }

    /// <summary>The faces the game's cached portrait cells were last made with, and the characters it may give a cell in the rebuild under way.</summary>
    static readonly List<CharacterId> s_given = [];
    static Dictionary<CharacterId, CharacterSnapshot>? s_known;

    /// <summary>The game keeps its portrait cells until the snapshot or its own windows change: other faces in the dock have them made anew too.</summary>
    static void BeforeMemberCache(object __instance)
    {
        s_known = Known!.GetValue(__instance) as Dictionary<CharacterId, CharacterSnapshot>;
        if (!CollectionsMarshal.AsSpan(s_given).SequenceEqual(CollectionsMarshal.AsSpan(Shown))) CellsValid!.SetValue(__instance, false);
    }

    /// <summary>
    /// The game draws the squad bar's portraits only, and every squad's while the squads screen is open: the dock's are added behind them. Only
    /// characters the rebuild knows, since it looks each one up again.
    /// </summary>
    static void BeforeAssign(IReadOnlyList<CharacterId> wanted)
    {
        s_given.Clear();
        s_given.AddRange(Shown);
        if (wanted is not List<CharacterId> ids || s_known is not { } known) return;

        foreach (var id in Shown)
            if (known.ContainsKey(id) && !ids.Contains(id)) ids.Add(id);
    }

    #region Place

    public static HudLayoutConfig? Layout => Current is { } hud ? Host.Get(hud, "Layout") as HudLayoutConfig : null;

    /// <summary>Saves the HUD layout with the player's settings, as Meitou's own HUD editor does.</summary>
    public static void SaveLayout()
    {
        if (Current is not { } hud || Host.Get(hud, "Config") is not { } config || Layout is not { } layout) return;

        var own = config.GetType().GetProperty("HudLayout", Any);
        if (own?.GetValue(config) is null) own?.SetValue(config, layout.Clone());
        config.GetType().GetMethod("Save", Any, [])?.Invoke(config, null);
    }

    #endregion

    #region Drawing

    /// <summary>Calls a method found by name. Meitou adds optional parameters at the end now and then: those get their defaults.</summary>
    static object? Call(MethodInfo method, object? on, object?[] args)
    {
        var parameters = method.GetParameters();
        int given = args.Length;
        if (given < parameters.Length)
        {
            Array.Resize(ref args, parameters.Length);
            for (int i = given; i < args.Length; i++) args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : Type.Missing;
        }
        return method.Invoke(on, args);
    }

    static object KitOf(IMeitouCanvas ui) => Inner!.GetValue(ui)!;

    static object InputOf(IMeitouCanvas ui) => Host.Get(KitOf(ui), "Input")!;

    public static Vector2 Pointer(IMeitouCanvas ui) => (Vector2)Host.Get(InputOf(ui), "Pointer")!;

    public static bool LeftDown(IMeitouCanvas ui) => (bool)Host.Get(InputOf(ui), "LeftDown")!;

    /// <summary>Whether the left button is held on <paramref name="rect"/> since it was pressed there.</summary>
    public static bool Held(IMeitouCanvas ui, ulong id, UiRect rect) =>
        (((bool Hovered, bool Pressed, bool Clicked, bool Double, bool Right))Call(Interacts!, InputOf(ui), [id, rect, null, false, true])!).Pressed;

    /// <summary>The bar of a scroll well the canvas began: Meitou's canvas for mods scrolls by it, but does not draw it.</summary>
    public static void ScrollBar(IMeitouCanvas ui, string well, UiRect rect, float content) =>
        Call(ScrollBars!, KitOf(ui), [Ids!.Invoke(null, [Scope!.GetValue(ui), well]), rect, content, rect.Height, 3f, 4f]);

    /// <summary>A cog wheel in the middle of <paramref name="rect"/>: Meitou's atlas has none.</summary>
    public static void Cog(IMeitouCanvas ui, UiRect rect, Vector4 colour)
    {
        var renderer = Host.Get(KitOf(ui), "Renderer");
        var centre = new Vector2(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        float reach = rect.Height * 0.31f, wheel = reach * 0.74f, hole = reach * 0.34f;
        for (int i = 0; i < 4; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.PI / 4 + MathF.PI / 8);
            var tooth = new Vector2(cos, sin) * reach * 0.86f;
            Call(Lines!, renderer, [centre - tooth, centre + tooth, reach * 0.36f, colour]);
        }
        Disc(wheel, colour);
        Disc(hole, ui.Tokens.Plate with { W = 1 });

        void Disc(float radius, Vector4 fill) =>
            Call(Discs!, renderer, [new UiRect(centre.X - radius, centre.Y - radius, radius * 2, radius * 2), fill, radius, null, 1f, 0f]);
    }

    /// <summary>An arrow head in the middle of <paramref name="rect"/>, pointing down (there is more to show) or up.</summary>
    public static void Arrow(IMeitouCanvas ui, UiRect rect, bool down, Vector4 colour)
    {
        var renderer = Host.Get(KitOf(ui), "Renderer");
        float half = MathF.Max(rect.Height * 0.2f, 4.5f * ui.Scale), tip = down ? half * 0.55f : -half * 0.55f;
        var centre = new Vector2(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            Call(Lines!, renderer, [centre + new Vector2(side * half, -tip), centre + new Vector2(0, tip), 1.8f * ui.Scale, colour]);
    }

    /// <summary>A life bar in the bar colours the player set for the HUD.</summary>
    public static void Bar(IMeitouCanvas ui, ulong id, UiRect rect, float health, bool dead)
    {
        bool colour = Current is { } hud && Host.Get(hud, "Config") is { } config && Host.Get(config, "HudBarColours") as string is "colour";
        var spec = new MedicalBarSpec("", "", health, 0, 0, 0, 0, 0, false, dead);
        Call(Bars!, KitOf(ui), [id, rect, rect, spec, true, false, colour, false]);
    }

    /// <summary>Takes this frame's portrait cells.</summary>
    public static void TakeCells()
    {
        if (Host.Player is { } p && Host.Get(p, "PortraitBar") is { } bar && Cells!.Invoke(bar, null) is Dictionary<CharacterId, int> cells) s_cells = cells;
    }

    /// <summary>The character's live portrait, as the squad dock draws it; nothing until the game has drawn one.</summary>
    public static void Portrait(IMeitouCanvas ui, CharacterId id, UiRect rect, bool faded)
    {
        if (Current is not { } hud || Atlas!.GetValue(hud) is not { } atlas || !s_cells.TryGetValue(id, out int cell)) return;

        float width = (int)AtlasWidth!.GetValue(hud)!, height = (int)AtlasHeight!.GetValue(hud)!;
        if (width <= 0 || height <= 0 || Host.Get(Host.Get(Host.Player!, "PortraitBar")!, "PortraitSize") is not int size) return;

        const int CellSize = 256;   // CharacterRenderer.PortraitCell
        int columns = Math.Max(1, (int)width / CellSize), x = cell % columns * CellSize, y = cell / columns * CellSize;
        var uv = new Vector4(x / width, y / height, (x + size) / width, (y + size) / height);
        var tint = new Vector4(1, 1, 1, faded ? 0.35f : 1);
        Call(Pictures!, Host.Get(KitOf(ui), "Renderer"), [atlas, rect, uv, tint, 2f * ui.Scale, true, null, 0f, 0.1f, 0.09f, 0.05f]);
    }

    #endregion
}
