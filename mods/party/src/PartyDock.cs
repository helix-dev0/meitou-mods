using System.Numerics;
using System.Reflection;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;

namespace Party;

/// <summary>
/// The party in the Meitou interface: a dock of its HUD, so it takes the player's theme, scale and layout, and Meitou's HUD editor moves, scales and hides
/// it. Its title drags it outside the editor too, and collapses it. Drawn every frame on the interface's thread; sizes are logical, times the scale.
/// </summary>
sealed class PartyDock
{
    const string Dock = "party";
    const float Width = 316, Pad = 9, Title = 34, MostBody = 430;
    const ulong DragId = 0x5061727479UL, BarId = 0x5061727480UL;

    static readonly PropertyInfo Height = typeof(MeitouDockOptions).GetProperty(nameof(MeitouDockOptions.Height))!;

    readonly PartyModel _model;
    readonly MeitouDockOptions _options = new("Party", Width, Title, HudAnchor.TopRight, -16, 64, true);
    readonly string _id;

    bool? _visible;
    Vector2? _dragFrom;
    Vector2 _offsetFrom;
    readonly List<CharacterId> _faces = [];

    readonly Column _rows = new();
    readonly SquadSettings _squads;

    public PartyDock(ModContext context, PartyModel model, SquadSettings squads)
    {
        (_model, _squads, _id) = (model, squads, $"{context.Id}:{Dock}");
        context.MeitouUi.AddHudDock(Dock, _options, Draw);
    }

    /// <summary>Keeps the dock's visibility in Meitou's HUD layout and the mod's own setting the same: the last one the player changed wins.</summary>
    public void Frame(ModFrame frame)
    {
        Host.Capture(frame);
        if (frame.TitleOpen && _squads.Open) _squads.Close();
        if (!Hud.Native || Hud.Layout is not { } layout)
        {
            Hud.Shown.Clear();
            _visible = null;
            return;
        }

        bool known = layout.Docks.ContainsKey(_id);
        var place = layout.GetOrCreate(_id, new HudDockPlacement { Anchor = _options.Anchor, OffsetX = _options.OffsetX, OffsetY = _options.OffsetY });
        if (known && _visible is { } before && place.Visible != before) _model.Keep(nameof(WindowSettings.Open), place.Visible);
        else place.Visible = _model.Settings.Open;
        _visible = place.Visible;
        if (!place.Visible) Hud.Shown.Clear();
    }

    #region Frame and place

    void Draw(MeitouHudContext ctx, IMeitouCanvas ui)
    {
        if (Hud.Layout is not { } layout || !layout.Docks.TryGetValue(_id, out var place)) return;

        float s = ui.Scale;
        var dock = place.ResolveRect(ctx.ViewportWidth, ctx.ViewportHeight, Width, _options.Height, ctx.Scale);
        _model.Read(ctx.Snapshot);
        _faces.Clear();
        bool collapsed = _model.Settings.Collapsed;
        DrawTitle(ctx, ui, dock, collapsed);
        if (!collapsed)
        {
            Hud.TakeCells();
            DrawBody(ctx, ui, place, dock);
        }
        Drag(ctx, ui, place, dock);

        Hud.Shown.Clear();
        Hud.Shown.AddRange(_faces);
        // The options are this mod's own object; the next frame's dock is as tall as this one's rows.
        float body = collapsed ? 0 : MathF.Min(_rows.Height, Room(ctx, place, dock, s)) + Pad;
        Height.SetValue(_options, MathF.Ceiling(Title + body));
    }

    /// <summary>How tall the body may be before it scrolls: to the end of the screen it grows towards.</summary>
    static float Room(MeitouHudContext ctx, HudDockPlacement place, UiRect dock, float s)
    {
        bool down = place.Anchor is HudAnchor.TopLeft or HudAnchor.TopCenter or HudAnchor.TopRight;
        float space = down ? ctx.ViewportHeight - dock.Y : dock.Y + dock.Height;
        return Math.Clamp(space / s - Title - Pad - 8, 90, MostBody);
    }

    void DrawTitle(MeitouHudContext ctx, IMeitouCanvas ui, UiRect dock, bool collapsed)
    {
        float s = ui.Scale, button = 20 * s, y = dock.Y + 7 * s, right = dock.X + dock.Width - Pad * s;
        // Expanded, the rows tell who is in trouble.
        var (summary, bad) = collapsed ? _model.Summary(ctx.Snapshot) : ("", false);
        ui.KeyValue(new UiRect(dock.X + (Pad + 2) * s, y, dock.Width - (Pad * 2 + 78) * s, button), "Party", summary,
            bad ? ui.Tokens.BadBright : ui.Tokens.GreyedBright, 13);
        var cog = new UiRect(right - button * 3 - 8 * s, y, button, button);
        if (ui.Button("cog", cog, "", _squads.Open, tooltip: "Squad settings: who may control yours")) _squads.Toggle();
        Hud.Cog(ui, cog, ui.Tokens.Main);
        var fold = new UiRect(right - button * 2 - 4 * s, y, button, button);
        if (ui.Button("collapse", fold, "", tooltip: collapsed ? "Show the party" : "Collapse")) _model.Collapse();
        Hud.Arrow(ui, fold, collapsed, ui.Tokens.Main);
        if (ui.Button("close", new UiRect(right - button, y, button, button), "x", tooltip: "Close (Ctrl+P opens it again)")) _model.Toggle();
        if (!collapsed) ui.Rule(dock.X + Pad * s, dock.Y + (Title - 3) * s, dock.Width - Pad * 2 * s, true);
    }

    /// <summary>Drags the dock by its title. Let go, it hangs from the nearest corner, so it keeps its place at another screen size.</summary>
    void Drag(MeitouHudContext ctx, IMeitouCanvas ui, HudDockPlacement place, UiRect dock)
    {
        float s = ui.Scale;
        bool held = Hud.Held(ui, DragId, new UiRect(dock.X, dock.Y, dock.Width - (Pad + 70) * s, Title * s));
        var pointer = Hud.Pointer(ui);
        if (_dragFrom is not { } from)
        {
            if (held) (_dragFrom, _offsetFrom) = (pointer, new Vector2(dock.X, dock.Y));
            return;
        }

        var at = _offsetFrom + pointer - from;
        at = Vector2.Clamp(at, Vector2.Zero, Vector2.Max(Vector2.Zero, new Vector2(ctx.ViewportWidth - dock.Width, ctx.ViewportHeight - dock.Height)));
        bool moved = pointer != from, down = Hud.LeftDown(ui);
        if (moved) PutAt(ctx, place, dock, at, !down);
        if (down) return;

        _dragFrom = null;
        if (moved) Hud.SaveLayout();
    }

    static void PutAt(MeitouHudContext ctx, HudDockPlacement place, UiRect dock, Vector2 at, bool settle)
    {
        bool right = settle && at.X + dock.Width / 2 > ctx.ViewportWidth / 2f, bottom = settle && at.Y + dock.Height / 2 > ctx.ViewportHeight / 2f;
        place.Anchor = (right, bottom) switch
        {
            (false, false) => HudAnchor.TopLeft,
            (true, false) => HudAnchor.TopRight,
            (false, true) => HudAnchor.BottomLeft,
            _ => HudAnchor.BottomRight,
        };
        place.OffsetX = (right ? at.X + dock.Width - ctx.ViewportWidth : at.X) / ctx.Scale;
        place.OffsetY = (bottom ? at.Y + dock.Height - ctx.ViewportHeight : at.Y) / ctx.Scale;
    }

    #endregion

    #region Rows

    void DrawBody(MeitouHudContext ctx, IMeitouCanvas ui, HudDockPlacement place, UiRect dock)
    {
        float s = ui.Scale;
        var area = new UiRect(dock.X + Pad * s, dock.Y + (Title + 2) * s, dock.Width - Pad * 2 * s, 0);
        _rows.Draw(ui, area, Room(ctx, place, dock, s), () =>
        {
            var mates = PartyModel.Clanmates(ctx.Snapshot).Where(p => !p.Away).ToList();
            if (mates.Count == 0) _rows.Note(ui, "Nobody else of the clan is online.");
            foreach (var mate in mates) DrawMate(ctx.Snapshot, ui, mate);
        });
    }

    /// <summary>The strip below a clanmate's main that unfolds the rest of the squad: an arrow, no words.</summary>
    void More(IMeitouCanvas ui, string key)
    {
        var row = _rows.Row(ui, 15);
        if (ui.Button("more-" + key, row, "")) _model.Turn(key);
        Hud.Arrow(ui, row, !_model.IsOpen(key), ui.Tokens.Main);
    }

    void DrawMate(WorldSnapshot snapshot, IMeitouCanvas ui, SeatListing mate)
    {
        string key = "seat" + mate.Seat;
        if (_model.PartyOf(mate) is not { } party)
        {
            _rows.Note(ui, $"{PartyModel.Short(mate.Name, 20)}: no private squad, no main set");
            return;
        }

        DrawCharacter(ui, party.Main, PartyModel.NameOf(party.Main, mate), _rows.Row(ui, 48), 13, true);
        var others = _model.Others(snapshot, party.Main, party.Squads);
        if (others.Count == 0) return;

        if (_model.IsOpen(key))
            foreach (var member in others) DrawCharacter(ui, member, member.Name, _rows.Row(ui, 34, 24), 12);
        More(ui, key);
    }

    void DrawCharacter(IMeitouCanvas ui, CharacterSnapshot who, string name, UiRect row, float font, bool main = false)
    {
        float s = ui.Scale, inset = 4 * s, face = row.Height - inset * 2;
        if (main)
        {
            // Beside the row, not on it: a click here must not look at the clanmate too.
            float wide = 26 * s;
            var after = new UiRect(row.X + row.Width - wide, row.Y, wide, row.Height);
            row = row with { Width = row.Width - wide - 3 * s };
            bool can = _model.CanSendAfter(who.Id);
            if (ui.Button("after-" + who.Id, after, ">>", disabled: !can, tooltip: PartyModel.AfterTip(who, can))) _model.SendAfter(who.Id);
        }
        if (ui.Button("who-" + who.Id, row, "", Host.Following == who.Id, tooltip: "Click: health and stats\nDouble click: camera follows, again to stop")) _model.Click(who.Id);

        _faces.Add(who.Id);
        Hud.Portrait(ui, who.Id, new UiRect(row.X + inset, row.Y + inset, face, face), who.Body is { Dead: true } or { Unconscious: true });
        var (status, bad) = PartyModel.StatusOf(who);
        float bar = MathF.Round(row.Height * 0.2f), left = row.X + face + inset * 2, width = row.X + row.Width - 8 * s - left;
        ui.KeyValue(new UiRect(left, row.Y + 2 * s, width, row.Height - bar - 9 * s), name, status, bad ? ui.Tokens.BadBright : ui.Tokens.GreyedBright, font);
        Hud.Bar(ui, BarId + (ulong)(uint)who.Id.GetHashCode(), new UiRect(left, row.Y + row.Height - bar - 6 * s, width, bar), PartyModel.HealthOf(who),
            who.Body is { Dead: true });
    }

    #endregion
}
