using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Kit;
using Meitou.Modding;

namespace Wallwright;

/// <summary>
/// Three icon buttons beside build mode's Confirm plate while a wall is held (Meitou interface), and one line over it with what the wall under the
/// cursor costs. Drawn after MeitouBuildWindow.DrawActionsPlate, which is internal; Meitou has no hook for its build window.
/// </summary>
static class Strip
{
    static readonly Assembly Game = typeof(IMeitouCanvas).Assembly;
    static readonly Type Canvas = Game.GetType("Meitou.Game.Ui.Kit.KitCanvas", true)!, Adapter = Game.GetType("Meitou.Modding.ModKitCanvasAdapter", true)!;
    static readonly PropertyInfo Renderer = AccessTools.Property(Canvas, "Renderer") ?? throw new MissingMemberException("KitCanvas", "Renderer");
    static readonly MethodInfo Stroke = AccessTools.Method(Renderer.PropertyType, "Line") ?? throw new MissingMethodException("MeitouUiRenderer", "Line"),
        Enter = AccessTools.Method(Adapter, "Enter") ?? throw new MissingMethodException("ModKitCanvasAdapter", "Enter");
    static readonly PropertyInfo HitAreas = AccessTools.Property(Adapter, "RegistersHitAreas") ?? throw new MissingMemberException("ModKitCanvasAdapter", "RegistersHitAreas");

    static ModContext s_context = null!;
    static object? s_for;
    static IMeitouCanvas s_canvas = null!;
    static Action<Vector2, Vector2, float, Vector4> s_line = null!;
    static Plan? s_costed;
    static string s_cost = "", s_rampCost = "";
    static (BuildingBuildData Ramp, int Flights)? s_rampCosted;

    public static void Install(ModContext context)
    {
        s_context = context;
        var target = AccessTools.Method(Game.GetType("Meitou.Game.Ui.Hud.MeitouBuildWindow", true), "DrawActionsPlate") ?? throw new MissingMethodException("MeitouBuildWindow", "DrawActionsPlate");
        context.Harmony.Patch(target, postfix: new HarmonyMethod(typeof(Strip), nameof(Draw)));
    }

    static void Bind(object canvas)
    {
        if (s_for == canvas) return;
        s_canvas = (IMeitouCanvas)Activator.CreateInstance(Adapter, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [canvas, null], null)!;
        HitAreas.SetValue(s_canvas, true);
        s_line = Stroke.CreateDelegate<Action<Vector2, Vector2, float, Vector4>>(Renderer.GetValue(canvas));
        Enter.Invoke(s_canvas, [s_context.Id, 0x7a11u]);
        s_for = canvas;
    }

    static void Draw(object canvas, object player, UiRect r, float s, bool interactive)
    {
        if (!interactive) return;
        if (Tool.Held(player) is null)
        {
            if (Tool.CurrentRamp is not { Flights: > 1 } ramp) return;
            Bind(canvas);
            if (s_rampCosted != ramp) (s_rampCosted, s_rampCost) = (ramp, $"{Materials(Enumerable.Repeat(ramp.Ramp, ramp.Flights))}  |  {ramp.Flights} flights to the ground");
            Line(s_rampCost, warning: false, r, s);
            return;
        }
        Bind(canvas);

        float side = 34 * s, pad = 7 * s, gap = 6 * s, height = side * 4 + gap * 3 + pad * 2, width = side + pad * 2;
        var plate = new UiRect(r.X - width - 8 * s, r.Y + r.Height - height, width, height);
        s_canvas.Plate(plate);
        var at = new UiRect(plate.X + pad, plate.Y + pad, side, side);
        Toggle(at, nameof(WallSettings.Level), Tool.Settings.Level, "Level walls (Shift+G)", s);
        Toggle(at with { Y = at.Y + side + gap }, nameof(WallSettings.Curve), Tool.Settings.Curve, "Curve: click the start and the end, then bow it out (Shift+U)", s);
        Toggle(at with { Y = at.Y + (side + gap) * 2 }, nameof(WallSettings.Join), Tool.Settings.Join, "Join nearby walls and buildings (Shift+N)", s);
        Toggle(at with { Y = at.Y + (side + gap) * 3 }, Tool.Flip, Tool.Flipped, "Hold the wall by its other end; in a line, face it the other way (Shift+K)", s);

        if (Tool.Current is not { } plan) return;
        if (s_costed != plan) (s_costed, s_cost) = (plan, Cost(plan));
        Line(plan.Warning is { } w ? $"{s_cost}  |  {w}" : s_cost, plan.Warning is not null, r, s);
    }

    /// <summary>One line over the plate; the game's own red banner has the place right on top of it.</summary>
    static void Line(string text, bool warning, UiRect r, float s)
    {
        float h = 28 * s;
        var line = new UiRect(r.X, r.Y - (h + 8 * s) * 2, r.Width, h);
        s_canvas.Plate(line, 6);
        string shown = s_canvas.FitText(text, r.Width - 16 * s);
        if (shown != text) s_canvas.Tooltip(line, text);
        s_canvas.Text(shown, line.X + (line.Width - s_canvas.MeasureText(shown)) / 2, line.Y + 6 * s, 12, warning ? UiTokens.Hex(0xf5cf7d) : s_canvas.Tokens.Main);
    }

    static string Cost(Plan plan) => Materials(plan.Pieces.Select(p => p.Data)) + (plan.Foundation > 0 ? " (with foundation)" : "");

    static string Materials(IEnumerable<BuildingBuildData> pieces) => string.Join(", ", pieces.SelectMany(p => p.Materials).GroupBy(m => m.Item)
        .OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Sum(m => m.Required):0} {s_context.Data.Find(g.Key)?.Name ?? g.Key}"));

    static void Toggle(UiRect r, string key, bool on, string tooltip, float s)
    {
        if (s_canvas.Button(key, r, "", on, tooltip: tooltip)) Tool.Toggle(key);
        var colour = on ? s_canvas.Tokens.BrassLight : s_canvas.Tokens.GreyedBright;
        Vector2 P(float x, float y) => new(r.X + r.Width * x, r.Y + r.Height * y);
        void Path(float thick, params ReadOnlySpan<Vector2> points)
        {
            for (int i = 1; i < points.Length; i++) s_line(points[i - 1], points[i], thick * s, colour);
        }

        switch (key)
        {
            case nameof(WallSettings.Level):   // a flat wall over uneven ground
                Path(2.4f, P(.2f, .36f), P(.8f, .36f));
                Path(1.3f, P(.2f, .62f), P(.36f, .72f), P(.52f, .58f), P(.66f, .7f), P(.8f, .64f));
                break;
            case nameof(WallSettings.Curve):
                Path(2.4f, P(.2f, .7f), P(.26f, .5f), P(.38f, .36f), P(.5f, .32f), P(.62f, .36f), P(.74f, .5f), P(.8f, .7f));
                break;
            case Tool.Flip:   // a wall with an arrow to each side
                Path(2.4f, P(.16f, .5f), P(.84f, .5f));
                Path(1.8f, P(.32f, .5f), P(.32f, .2f));
                Path(1.8f, P(.23f, .31f), P(.32f, .19f), P(.41f, .31f));
                Path(1.8f, P(.68f, .5f), P(.68f, .8f));
                Path(1.8f, P(.59f, .69f), P(.68f, .81f), P(.77f, .69f));
                break;
            default:   // two arrows meeting
                Path(2f, P(.14f, .5f), P(.42f, .5f));
                Path(2f, P(.3f, .36f), P(.43f, .5f), P(.3f, .64f));
                Path(2f, P(.86f, .5f), P(.58f, .5f));
                Path(2f, P(.7f, .36f), P(.57f, .5f), P(.7f, .64f));
                break;
        }
    }
}
