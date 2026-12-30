using System.Numerics;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;

namespace Party;

/// <summary>
/// The party window of the classic interface; the Meitou one has <see cref="PartyDock"/>. Nothing in it selects a clanmate or orders one: a click shows
/// them in the character panel, a second click right after sends the camera to them, and the button beside them has the player's own selection follow them. Drawn every frame on the interface's thread from the snapshot alone.
/// </summary>
sealed class PartyWindow : IUiExtension
{
    const string Window = "window";
    const string Good = "0.62 0.6 0.55", Bad = "0.85 0.25 0.18";

    readonly ModContext _context;
    readonly string _screen;
    readonly PartyModel _model;

    int _world = -1;
    bool _shown, _unplaced;
    Vector2 _lastOffset;
    long _movedAt;

    public PartyWindow(ModContext context, PartyModel model)
    {
        (_context, _model) = (context, model);
        _screen = $"mod:{context.Id}:{Window}";
        context.AddWindow(Window, WindowLayout.Build(), Bind, Act);
        context.AddUi(this);
    }

    public string Id => _context.Id;

    /// <summary>The portraits: the game's own live ones, in the rows' image boxes.</summary>
    public void Register(UiRegistration registration) =>
        registration.AddScreenOverrides(_screen, "p*-face", c => _faces.TryGetValue(c.AnchorWidget, out var id) ? new UiWidgetOverride { PortraitOf = id } : null);

    #region Opening and place

    public void Frame(ModFrame frame)
    {
        Host.Capture(frame);
        bool inWorld = !frame.TitleOpen, open = _context.Interface.IsWindowOpen(Window);
        if (_shown && !open && inWorld && frame.WorldNumber == _world && _model.Settings.Open)
        {
            // Its own X closed it: nothing else does in a running game.
            _model.Keep(nameof(WindowSettings.Open), false);
        }

        bool wanted = _model.Settings.Open && inWorld && !Hud.Native;
        if (wanted && !open)
        {
            // Registered as a panel of the HUD, so that Escape passes it by.
            Host.RegisterPanel(_screen, WindowLayout.Build);
            open = _context.Interface.OpenWindow(Window);
            _unplaced = open;
        }
        else if (!wanted && open)
        {
            _context.Interface.CloseWindow(Window);
            open = false;
        }
        else if (open && !_unplaced)
        {
            KeepPlace();
        }
        (_shown, _world) = (open, frame.WorldNumber);
    }

    /// <summary>Puts the just opened window where the player left it, on the screen; the first time at the top right.</summary>
    void Place(UiWindowBind w)
    {
        _unplaced = false;
        var reach = Vector2.Max(Vector2.Zero, w.ScreenSize - new Vector2(WindowLayout.Width, 200) * w.UiScale);
        var at = _model.Settings is { X: 0, Y: 0 } ? new Vector2(reach.X - 8 * w.UiScale, 50 * w.UiScale) : new Vector2(_model.Settings.X, _model.Settings.Y);
        _lastOffset = Vector2.Round(Vector2.Clamp(at, Vector2.Zero, reach));
        Host.PlaceWindow(_screen, _lastOffset);
    }

    /// <summary>Remembers where the player dragged the window to, a second after it last moved.</summary>
    void KeepPlace()
    {
        if (Host.WindowOffset(_screen) is not { } offset) return;

        long now = Environment.TickCount64;
        if (offset != _lastOffset) (_lastOffset, _movedAt) = (offset, now);
        else if (_movedAt != 0 && now - _movedAt > 1000)
        {
            _movedAt = 0;
            _model.Keep(nameof(WindowSettings.X), (int)offset.X);
            _model.Keep(nameof(WindowSettings.Y), (int)offset.Y);
        }
    }

    #endregion

    #region Drawing

    readonly Dictionary<string, CharacterId> _faces = [];

    /// <summary>What a click on each widget shown now does.</summary>
    readonly Dictionary<string, Action> _acts = [];

    /// <summary>The rows used of each pool in this drawing, and where the next row goes.</summary>
    int _people, _squads, _ticks, _mains, _notes;
    float _y;

    void Bind(UiWindowBind w)
    {
        if (Host.Snapshot is not { } snapshot) return;

        if (_unplaced) Place(w);
        _model.Read(snapshot);
        _faces.Clear();
        _acts.Clear();
        (_people, _squads, _ticks, _mains, _notes, _y) = (0, 0, 0, 0, 0, 0);

        var (summary, _) = _model.Summary(snapshot);
        bool collapsed = _model.Settings.Collapsed;
        Button(w, WindowLayout.Mates, $"{(collapsed ? "+" : "-")}  CLANMATES: {summary.ToUpperInvariant()}", 0, 0, WindowLayout.ListWidth, 26, false,
            collapsed ? "Show the party" : "Collapse", _model.Collapse);
        _y = 31;
        if (collapsed) w.Hide(WindowLayout.Mine);
        else DrawAll(w, snapshot);

        HideRest(w, "p", _people, WindowLayout.People);
        HideRest(w, "q", _squads, WindowLayout.Squads);
        HideRest(w, "t", _ticks, WindowLayout.Ticks);
        HideRest(w, "m", _mains, WindowLayout.Mains);
        HideRest(w, "note", _notes, WindowLayout.Notes);
        Fit(w);
    }

    void DrawAll(UiWindowBind w, WorldSnapshot snapshot)
    {
        var mates = PartyModel.Clanmates(snapshot).Where(p => !p.Away).ToList();
        if (mates.Count == 0) Note(w, "Nobody else of the clan is online.");
        foreach (var mate in mates) DrawMate(w, snapshot, mate);
        DrawMine(w, snapshot);
    }

    /// <summary>
    /// Makes the window as tall as its rows, up to a limit past which they scroll. Its top left corner is where it was put or dragged, so it grows
    /// downwards.
    /// </summary>
    void Fit(UiWindowBind w)
    {
        float list = MathF.Min(_y + 1, WindowLayout.MostHeight - WindowLayout.Frame);
        w.Place(WindowLayout.ListName, 5, 5, WindowLayout.Width - 14, list + 1);
        w.Bindings.Canvas[WindowLayout.ListName] = (WindowLayout.ListWidth * w.UiScale, _y * w.UiScale);
        w.Bindings.WindowPosition = Vector2.Zero;
        w.Bindings.Positions[WindowLayout.Root] = new(0, 0, WindowLayout.Width * w.UiScale, (list + WindowLayout.Frame) * w.UiScale);
    }

    static void HideRest(UiWindowBind w, string pool, int used, int all)
    {
        for (int i = used; i < all; i++) w.Hide($"{pool}{i}");
    }

    void Note(UiWindowBind w, string text)
    {
        if (_notes == WindowLayout.Notes) return;

        string name = $"note{_notes++}";
        w.Bindings.Text[name] = text;
        w.Place(name, 6, _y, WindowLayout.ListWidth - 6, 22);
        _y += 24;
    }

    /// <summary>The next row of a pool, placed; null when the pool is used up.</summary>
    string? Row(UiWindowBind w, string pool, ref int used, int all, float height)
    {
        if (used == all) return null;

        string name = $"{pool}{used++}";
        w.Place(name, 0, _y, WindowLayout.ListWidth, height);
        _y += height + 3;
        return name + "-";
    }

    static void Put(UiWindowBind w, string name, string text, float x, float y, float width, float height, string? colour = null)
    {
        w.Bindings.Text[name] = text;
        w.Place(name, x, y, width, height);
        if (colour is not null) w.Bindings.Properties[name] = new Dictionary<string, string> { ["TextColour"] = colour };
    }

    void Button(UiWindowBind w, string name, string? text, float x, float y, float width, float height, bool on, string tip, Action act)
    {
        if (text is not null) w.Bindings.Text[name] = text;
        w.Place(name, x, y, width, height);
        var properties = new Dictionary<string, string>();
        if (tip.Length > 0) (properties[UiTooltips.Type], properties[UiTooltips.Text]) = ("0", tip);
        if (on) properties["Checked"] = properties["StateSelected"] = "true";
        w.Bindings.Properties[name] = properties;
        // Meitou binds a mod window's buttons disabled until the mod enables them.
        w.Bindings.Disabled.Remove(name);
        _acts[name] = act;
    }

    void Fold(UiWindowBind w, string name, string key, float height) =>
        Button(w, name, _model.IsOpen(key) ? "-" : "+", 0, 0, 22, height, false, "", () => _model.Turn(key));

    void DrawMate(UiWindowBind w, WorldSnapshot snapshot, SeatListing mate)
    {
        string key = "seat" + mate.Seat;
        if (_model.PartyOf(mate) is not { } party)
        {
            Note(w, $"{PartyModel.Short(mate.Name, 20)}: no private squad, no main set");
            return;
        }

        var others = _model.Others(snapshot, party.Main, party.Squads);
        DrawCharacter(w, party.Main, PartyModel.NameOf(party.Main, mate), true, others.Count == 0 ? null : () => _model.Turn(key));
        if (!_model.IsOpen(key)) return;

        foreach (var member in others) DrawCharacter(w, member, member.Name, false);
    }

    /// <summary>A character's row: a clanmate's main is taller than a squad member's, with a button below it that shows or hides the rest, if any.</summary>
    void DrawCharacter(UiWindowBind w, CharacterSnapshot who, string name, bool main, Action? more = null)
    {
        const float After = 28;
        float height = main ? 52 : 36, x = main ? 0 : 25, width = WindowLayout.ListWidth - x - (main ? After + 2 : 0);
        if (Row(w, "p", ref _people, WindowLayout.People, more is null ? height : height + 20) is not { } row) return;

        if (more is null) w.Hide(row + "fold");
        else Button(w, row + "fold", "...", 0, height + 2, WindowLayout.ListWidth, 18, false, "", more);

        var id = who.Id;
        if (main)
        {
            bool can = _model.CanSendAfter(id);
            Button(w, row + "after", ">>", x + width + 2, 0, After, height, false, PartyModel.AfterTip(who, can), () => _model.SendAfter(id));
            if (!can) w.Bindings.Disabled.Add(row + "after");
        }
        else w.Hide(row + "after");
        Button(w, row + "go", "", x, 0, width, height, Host.Following == id,
            "Click: health and stats\nDouble click: camera follows, again to stop", () => _model.Click(id));
        _faces[row + "face"] = id;
        w.Place(row + "face", x + 4, 4, height - 8, height - 8);

        float left = x + height + 2, room = x + width - 8 - left, line = main ? 24 : 18;
        var (status, bad) = PartyModel.StatusOf(who);
        float said = w.TextSize(status).X + 6;
        Put(w, row + "name", PartyModel.Short(name, main ? 24 : 20), left, 3, room - said, line);
        Put(w, row + "state", status, left + room - said, 3, said, line, bad ? Bad : Good);
        float bar = main ? 13 : 8, health = PartyModel.HealthOf(who);
        w.Place(row + "lost", left, height - bar - 6, room, bar);
        if (health < 0.01f) w.Hide(row + "life");
        else w.Place(row + "life", left, height - bar - 6, room * health, bar);
    }

    /// <summary>The player's own squads, folded away behind a bar that sums them up.</summary>
    void DrawMine(UiWindowBind w, WorldSnapshot snapshot)
    {
        var squads = snapshot.PlayerSquads.Where(q => PartyModel.Mine(snapshot, q)).ToList();
        int shared = squads.Count(q => q.Controllers is null);
        bool open = _model.IsOpen("mine");
        _y += 3;
        Button(w, WindowLayout.Mine, $"{(open ? "-" : "+")}  MY SQUADS: {squads.Count - shared} PRIVATE, {shared} SHARED", 0, _y, WindowLayout.ListWidth, 26, false,
            "Who may control your squads, and\nwhich character your clanmates see", () => _model.Turn("mine"));
        _y += 31;
        if (!open) return;

        if (squads.Count == 0) Note(w, "You control no squad.");
        foreach (var squad in squads) DrawSquad(w, snapshot, squad);
    }

    void DrawSquad(UiWindowBind w, WorldSnapshot snapshot, SquadView squad)
    {
        if (Row(w, "q", ref _squads, WindowLayout.Squads, 42) is not { } row) return;

        bool shared = squad.Controllers is null, mine = !shared && PartyModel.OnlyMine(snapshot, squad);
        string key = "squad" + squad.Id;
        Fold(w, row + "fold", key, 24);
        Put(w, row + "name", PartyModel.Short(squad.Name, 19), 28, 0, 134, 24);
        Put(w, row + "rule", $"{squad.Members.Count} in it, {PartyModel.RuleOf(snapshot, squad)}", 28, 23, 276, 18, Good);
        Button(w, row + "private", null, 164, 0, 70, 24, mine,
            "Only you control it.\nIt leaves the world with you.", () => _model.Send(squad, Access.Private));
        string share = "share" + squad.Id;
        Button(w, row + "shared", _model.Asking(share) ? "Sure?" : "Shared", 236, 0, 68, 24, shared,
            shared ? "The whole clan controls it" : "The whole clan controls it, and it\nstays in the world when you log off.\nClick twice to share.",
            () =>
            {
                if (!shared) _model.Confirm(share, () => _model.Send(squad, Access.Shared));
            });
        if (!_model.IsOpen(key)) return;

        foreach (var mate in PartyModel.Clanmates(snapshot))
        {
            if (Row(w, "t", ref _ticks, WindowLayout.Ticks, 22) is not { } tick) break;

            bool may = shared || squad.Controllers!.Contains(mate.Seat);
            int seat = mate.Seat;
            string allow = $"allow{squad.Id}-{seat}", name = PartyModel.Short(mate.Name, 20);
            Button(w, tick + "box", null, 30, 1, 21, 20, may, may ? $"Take control away from {name}" : $"Let {name} control it. Click twice.", () =>
            {
                if (may) _model.Send(squad, Access.Deny, seat);
                else _model.Confirm(allow, () => _model.Send(squad, Access.Allow, seat));
            });
            Put(w, tick + "name", _model.Asking(allow) ? $"Let {name} control it? Click again" : $"{name} may control it{(mate.Away ? " (offline)" : "")}", 57, 0, 246, 22);
        }
        if (squad.OfflineControllers > 0) Note(w, $"        and {squad.OfflineControllers} more, offline");
        DrawMains(w, snapshot, squad);
    }

    /// <summary>The squad's characters, to choose the one the clanmates see for this player.</summary>
    void DrawMains(UiWindowBind w, WorldSnapshot snapshot, SquadView squad)
    {
        var main = _model.MyMain(snapshot);
        foreach (var id in squad.Members)
        {
            if (_model.Character(id) is not { } member) continue;
            if (Row(w, "m", ref _mains, WindowLayout.Mains, 24) is not { } row) break;

            Put(w, row + "name", PartyModel.Short(member.Name, 20), 30, 0, 160, 24);
            Button(w, row + "set", id == main ? "Your main" : "Set as main", 196, 0, 108, 24, id == main,
                "The character your clanmates see for you", () => _model.SetMain(id));
        }
    }

    #endregion

    #region Actions

    void Act(MyGuiEvent e)
    {
        if (_acts.TryGetValue(e.Widget, out var act)) act();
    }

    #endregion
}
