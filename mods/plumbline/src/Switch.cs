using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.Ui;
using Meitou.Game;
using Meitou.Game.Building;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui.Kit;

namespace Plumbline;

/// <summary>
/// The level or flush switch: a button beside the actions plate and a key. It holds for one kind of piece, until another kind is taken.
/// </summary>
static class Switch
{
    static readonly ulong Id = KitMotion.Id(0x706cu);

    static (string Record, bool Level)? s_chosen;
    static BuildMode? s_build;
    /// <summary>Set by a switch, so a drag in progress stands the piece again without waiting for the cursor to move.</summary>
    public static bool Changed;

    public static void Reset()
    {
        s_chosen = null;
        Changed = false;
    }

    /// <summary>The kind of piece in hand: another one forgets the choice.</summary>
    public static void Holding(string record)
    {
        if (s_chosen is { } chosen && chosen.Record != record) s_chosen = null;
    }

    public static bool Level(BuildingBuildData b) => s_chosen is { } chosen && chosen.Record == b.Id ? chosen.Level : Pieces.StanceOf(b) == Stance.Level;

    enum Hand { New, Dragged, Selected }

    static (BuildingBuildData Data, Hand Hand, string? Parent)? InHand(BuildMode build)
    {
        var gizmo = build.Gizmo;
        bool dragging = gizmo.Dragging;
        if (dragging || gizmo.HasSelection && build.CurrentBuilding() is null)
            return gizmo.TargetInfo(build) is { } info ? (info.Data, dragging ? Hand.Dragged : Hand.Selected, info.Parent) : null;

        return build.CurrentBuilding() is { } data ? (data, Hand.New, build.Ghost?.On?.Parent) : null;
    }

    static bool Switchable(BuildingBuildData data) => Pieces.StanceOf(data) is Stance.Level or Stance.Flush;

    /// <summary>A floor decides how a piece on it lies: there is nothing to switch.</summary>
    static string? AlwaysFlush(string? parent) => parent is not null ? "On a floor a piece always lies flush" : null;

    public static void Toggle()
    {
        if (!Mod.On || s_build is not { Active: true } build || Patches.Player(build).LevelEditorPanel.LevelBuild) return;
        if (InHand(build) is not var (data, hand, parent) || !Switchable(data)) return;

        if (AlwaysFlush(parent) is { } why)
        {
            Patches.Player(build).Notice(why);
            return;
        }

        // What a built piece is raised by is measured against how it stands now, before the switch.
        var gizmo = build.Gizmo;
        float raised = 0;
        if (hand == Hand.Selected && build.Services is { } host && gizmo.TargetInfo(build) is { } info && gizmo.SelectedLevelKey is null)
        {
            Turn.Flush(build);
            raised = Drag.Raised(gizmo, build, info.Position);
        }

        var before = s_chosen;
        s_chosen = (data.Id, !Level(data));
        Changed = true;
        if (hand == Hand.New) Ghost.Retilt(build);
        // Refused where it stands: the piece stays as it was, so the switch does too.
        else if (hand == Hand.Selected && !Restand(build, raised)) s_chosen = before;
    }

    /// <summary>A selected piece takes the new tilt at once, as one move. False when it cannot.</summary>
    static bool Restand(BuildMode build, float raised)
    {
        var gizmo = build.Gizmo;
        var player = Patches.Player(build);
        if (build.Services is not { } host || gizmo.TargetInfo(build) is not { } info || gizmo.SelectedLevelKey is not null) return false;

        bool indoors = BuildGizmo.IsFurnitureRecord(info.Data, info.Parent);
        var spot = Pieces.Stand(player, host, info.Data, info.Position, info.Position.Y - raised, 48, indoors, Pieces.YawOf(info.Rotation), raised,
            null, gizmo.SelectedSiteId);
        if (spot.On is not null || spot.Deck) return false;

        gizmo.BeginNudge(build, info.Position, info.Rotation);
        (gizmo.DragPosition, gizmo.DragRotation) = (spot.Position, spot.Rotation);
        gizmo.JudgeDrag(build, info.Data, info.Parent, info.Floor);
        Drag.LeanToFit(gizmo, build, player, host, info.Data, info.Parent, info.Floor, spot, info.Position, info.Position.Y - raised, indoors,
            Pieces.YawOf(info.Rotation), raised);
        var stood = gizmo.DragPosition;
        bool fits = gizmo.DragFailure == PlacementFailure.None;
        Turn.Commit(gizmo, build);
        if (fits && gizmo.SelectedSiteId is { } site) Memory.Keep(site, stood, raised);
        return fits;
    }

    /// <summary>Keeps the build mode the key works on.</summary>
    public static void Watch(BuildMode build) => s_build = Pieces.Build = build;

    public static void Draw(KitCanvas canvas, PlayerInterface player, UiRect r, float s)
    {
        var build = player.Build;
        if (!Mod.On || player.LevelEditorPanel.LevelBuild || InHand(build) is not var (data, hand, parent) || !Switchable(data)) return;

        float side = 34 * s, pad = 7 * s, size = side + pad * 2;
        var plate = new UiRect(r.X - size - 8 * s, r.Y + r.Height - size, size, size);
        canvas.Input.RegisterHitArea(plate);
        canvas.Plate(plate);

        bool fixedFlush = AlwaysFlush(parent) is not null;
        bool level = !fixedFlush && Level(data);
        var button = new UiRect(plate.X + pad, plate.Y + pad, side, side);
        var frame = canvas.ForgedButtonFrame(Id, button, tooltip: Tooltip(parent, level));
        if (frame.Clicked) Toggle();

        var colour = fixedFlush ? canvas.Tokens.Main with { W = 0.45f } : frame.TextColour;
        Symbol(canvas, frame.DrawRect, level, colour, s);
    }

    static readonly string[] s_tooltips = new string[2];
    static Binding? s_tooltipKey;

    static string Tooltip(string? parent, bool level)
    {
        if (AlwaysFlush(parent) is { } why) return why;

        // Made again only when the key is changed under Settings: this runs every frame.
        Binding? key = Mod.Key is { Keys.Count: > 0 } action ? action.Keys[0] : null;
        if (s_tooltips[0] is null || key != s_tooltipKey)
        {
            s_tooltipKey = key;
            string press = key is { } bound ? $" ({bound})" : "";
            s_tooltips[0] = $"Lies flush with the ground. Click to stand it level{press}";
            s_tooltips[1] = $"Stands level. Click to lay it flush with the ground{press}";
        }
        return s_tooltips[level ? 1 : 0];
    }

    /// <summary>A slope with a box on it: standing upright for level, leaning with the slope for flush.</summary>
    static void Symbol(KitCanvas canvas, UiRect r, bool level, Vector4 colour, float s)
    {
        Vector2 P(float x, float y) => new(r.X + r.Width * x, r.Y + r.Height * y);
        void Line(Vector2 a, Vector2 b, float thick) => canvas.Renderer.Line(a, b, thick * s, colour);

        Vector2 low = P(.14f, .84f), high = P(.86f, .54f);
        Line(low, high, 1.8f);
        var along = Vector2.Normalize(high - low);
        var up = level ? -Vector2.UnitY : new Vector2(along.Y, -along.X);
        var across = level ? Vector2.UnitX : along;
        float width = r.Width * .38f, height = r.Height * .36f;
        // A level box stands on the slope's higher corner; a flush one lies along it.
        var left = Vector2.Lerp(low, high, .22f);
        if (level) left.Y = Vector2.Lerp(low, high, .22f + width / (high.X - low.X)).Y - 1.5f * s;
        else left += up * (1.5f * s);
        var right = left + across * width;
        Line(left, left + up * height, 2.2f);
        Line(left + up * height, right + up * height, 2.2f);
        Line(right + up * height, right, 2.2f);
        Line(right, left, 2.2f);
    }
}
