using Foreman.Core;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Modding;

namespace Foreman.Window;

/// <summary>
/// The window with the Work and Gear tabs: a panel of the Meitou interface, opened by a button above the command dock, a key the player may set, or
/// `foreman window`. Reads and sends through the model only. The classic interface has no such panels, so there Foreman is the `foreman` console command.
/// </summary>
static class ForemanWindow
{
    public static Panel Install(ModContext context, ClientModel model)
    {
        var panel = new Panel(context, model);
        context.MeitouUi.AddPanel(Panel.Id, new MeitouPanelOptions("Straw Boss", Panel.Width, Panel.Height), panel.Draw);
        // A dock of the HUD, so Meitou's HUD Edit Mode moves, scales and hides it. It starts 6 above the Floor and speed buttons, its left edge on the
        // command dock's: that one stands 16 from the bottom right and is 498 by 248 (HudLayoutConfig.DefaultPlacementFor, CommandDock). The dock is 92 by
        // 26 and one more below, for the button sinking when pressed.
        context.MeitouUi.AddHudDock("base",
            new MeitouDockOptions("Straw Boss", 92, 27, HudAnchor.BottomRight, -(16 + 498 - 92), -(16 + 248 + 6 - 1)) { Bare = static () => true },
            (_, canvas, rect) =>
            {
                if (canvas.Button("open", rect with { Height = 26 * canvas.Scale }, "Base", selected: context.Interface.IsWindowOpen(Panel.Id),
                    tooltip: "Straw Boss: who does which work at your base, and what they wear"))
                    panel.Toggle();
            });
        // No key until the player gives it one on the Controls page.
        context.AddKeyAction("window", "Open or close the window", _ => panel.Toggle());
        context.AddFrame(panel.Frame);
        return panel;
    }
}

sealed class Panel
{
    public const string Id = "window";
    public const float Width = 1040, Height = 640;

    enum Tab { Work, Gear }

    readonly ModContext _context;
    readonly ClientModel _model;
    readonly Board _board;
    readonly Paint _paint;
    readonly WorkView _work;
    readonly StationView _stations;
    readonly GearView _gear;
    readonly SettingsView _settings;

    Tab _tab;
    int _workPage, _gearPage;
    // The line on what holds work up, made again when the server or the number without work says so.
    ClanView? _heldFor;
    int _heldIdle;
    string _held = "", _heldTip = "";
    Fitted _heldFit;
    Asked<bool> _wantedWork, _wantedGear;
    bool _cog, _broken, _open;

    public Panel(ModContext context, ClientModel model)
    {
        (_context, _model) = (context, model);
        _board = new Board(model);
        _paint = new Paint(context);
        _work = new WorkView(model, _board, _paint);
        _stations = new StationView(model, _board, _paint);
        _gear = new GearView(model, _board, _paint);
        _settings = new SettingsView(model, _paint);
    }

    /// <summary>False: there is no window to open, as in the classic interface.</summary>
    public bool Toggle()
    {
        if (!_context.Interface.IsWindowOpen(Id)) return _context.Interface.OpenWindow(Id);
        _context.Interface.CloseWindow(Id);
        return true;
    }

    /// <summary>Once a frame: what has to happen when the window goes, however it was closed.</summary>
    public void Frame(ModFrame frame)
    {
        _paint.Pointer = frame.Pointer;
        bool open = _context.Interface.IsWindowOpen(Id);
        if (open == _open) return;

        _open = open;
        if (open) return;

        // Opening it again tries again, and asks again.
        (_broken, _cog) = (false, false);
        _gear.Close();
        _settings.Close();
        Kit.StopTyping();
    }

    /// <summary>The tab's Optimize switch, ending at <paramref name="right"/>, with Undo before it while there is something to put back.</summary>
    void Optimize(IMeitouCanvas ui, float right, float y)
    {
        float s = ui.Scale;
        bool work = _tab == Tab.Work, lit = work ? _board.AutoWork : _board.AutoGear;
        var press = new UiRect(right - 92 * s, y, 92 * s, 26 * s);
        if (ui.Button(work ? "optimize-work" : "optimize-gear", press, "Optimize", lit, disabled: !_board.AnyTicked, tooltip: work
                ? "Keeps the 1s with those best at your base's work; looks again every game hour.\nCells you emptied, and numbers you set while it is on, stay."
                : "Sends your squads for the best gear in storage, and looks again every game hour.\nPeople with no outfit get one that suits their skills."))
        {
            bool on = !(work ? _wantedWork : _wantedGear).From(lit);
            if (work) _wantedWork.Ask(on);
            else _wantedGear.Ask(on);
            _model.Send(work ? new AutoWork(on) { Tick = _model.Tick } : new AutoGear(on) { Tick = _model.Tick });
        }

        if (!(work ? _board.UndoWork : _board.UndoGear)) return;
        if (ui.Button(work ? "undo-work" : "undo-gear", press with { X = press.X - 66 * s, Width = 62 * s }, "Undo", tooltip: work
                ? "Puts the numbers back and switches Optimize off. Cells you changed since stay."
                : "Puts the outfit choices back and switches Optimize off. Gear already swapped stays swapped."))
        {
            if (work) _wantedWork.Ask(false);
            else _wantedGear.Ask(false);
            _model.Send(work ? new UndoWork { Tick = _model.Tick } : new UndoGear { Tick = _model.Tick });
        }
    }

    /// <summary>
    /// What holds work up, ending at <paramref name="right"/>: only while Optimize is on for one of the viewer's squads and someone there stands
    /// without work.
    /// </summary>
    void Holdup(float left, float right, float y)
    {
        var clan = _model.Clan;
        if (_board.Idle == 0 || clan.Holdups.Count == 0) return;

        if (!ReferenceEquals(_heldFor, clan) || _heldIdle != _board.Idle)
        {
            (_heldFor, _heldIdle) = (clan, _board.Idle);
            string Name(Holdup h) => h.Item.Length > 0 ? _paint.ItemName(h.Item) : "";
            var top = clan.Holdups[0];
            _held = Words.Holdup(top, Name(top), _board.Idle);
            _heldTip = Words.HoldupTip(top, Name(top))
                + string.Concat(clan.Holdups.Skip(1).Select(h => "\nAlso: " + Words.Holdup(h, Name(h), _board.Idle)));
        }
        float s = _paint.S;
        string shown = _paint.Fit(ref _heldFit, _held, right - left, 11);
        float width = _paint.Ui.MeasureText(shown, 11);
        var line = new UiRect(MathF.Round(right - width), y, width, 26 * s);
        _paint.Text(shown, line.X, y, line.Height, _paint.Dim, 11);
        _paint.Tip(line, _heldTip);
    }

    /// <summary>A fault stays in here: the game turns a panel that throws off for good.</summary>
    public void Draw(MeitouHudContext hud, IMeitouCanvas ui, UiRect body)
    {
        if (!_broken)
        {
            try
            {
                DrawAll(hud, ui, body);
                return;
            }
            catch (Exception e)
            {
                _broken = true;
                _context.LogError("the window failed: " + e);
            }
        }
        float s = ui.Scale;
        ui.Text("Something went wrong. Close the window and open it again.", body.X + 12 * s, body.Y + 14 * s, 13, ui.Tokens.BadBright);
        ui.Text("If it happens again, Meitou's log.txt says why.", body.X + 12 * s, body.Y + 36 * s, 12, ui.Tokens.GreyedBright);
    }

    void DrawAll(MeitouHudContext hud, IMeitouCanvas ui, UiRect body)
    {
        _paint.Begin(ui);
        _board.Read(hud.Snapshot);
        float s = ui.Scale, x = body.X + 10 * s, y = body.Y + 8 * s, right = body.X + body.Width - 10 * s;

        if (ui.Button("tab-work", _paint.At(x, y, 0, 0, 84, 26), "Work", _tab == Tab.Work && !_cog)) (_tab, _cog) = (Tab.Work, false);
        if (ui.Button("tab-gear", _paint.At(x, y, 88, 0, 84, 26), "Gear", _tab == Tab.Gear && !_cog)) (_tab, _cog) = (Tab.Gear, false);
        var cog = new UiRect(right - 26 * s, y, 26 * s, 26 * s);
        if (ui.Button("cog", cog, "", _cog, tooltip: "Settings for your whole clan's base")) _cog = !_cog;
        ui.Image("cog.png", new UiRect(cog.X + 5 * s, cog.Y + 5 * s, 16 * s, 16 * s), _paint.Head);

        var content = new UiRect(x, y + 36 * s, body.Width - 20 * s, body.Y + body.Height - y - 36 * s - 26 * s);
        float foot = content.Y + content.Height + 4 * s;
        if (!_model.Connected)
        {
            _paint.Text("Waiting for the server. If this stays, the server does not run Straw Boss.", content.X, content.Y, 24 * s, _paint.Bright, 13);
            return;
        }
        if (_cog)
        {
            _settings.Draw(content);
            return;
        }

        Optimize(ui, cog.X - 8 * s, y);
        float page = x + 196 * s;
        if (_tab == Tab.Work)
        {
            // Between the page buttons and Undo's place, kept clear of it whether it shows or not.
            Holdup(page + 186 * s, cog.X - 8 * s - (92 + 66 + 10) * s, y);
            if (ui.Button("page-people", _paint.At(page, y, 0, 2, 80, 22), "People", _workPage == 0)) _workPage = 0;
            if (ui.Button("page-stations", _paint.At(page, y, 84, 2, 90, 22), "Stations", _workPage == 1)) _workPage = 1;
            if (_workPage == 0)
            {
                _work.Draw(content);
                _paint.Text("1 is done first, 4 last, empty never. Left click steps forward, right click back.", content.X, foot, 18 * s, _paint.Dim, 11);
            }
            else
            {
                _stations.Draw(content);
                _paint.Text("Stations are for your whole clan. The grid says who works; this says who of them goes where.", content.X, foot, 18 * s, _paint.Dim, 11);
            }
        }
        else
        {
            if (ui.Button("page-wear", _paint.At(page, y, 0, 2, 120, 22), "Who wears it", _gearPage == 0)) _gearPage = 0;
            if (ui.Button("page-outfits", _paint.At(page, y, 124, 2, 80, 22), "Outfits", _gearPage == 1)) _gearPage = 1;
            if (ui.Button("page-stores", _paint.At(page, y, 208, 2, 90, 22), "Storages", _gearPage == 2)) _gearPage = 2;
            if (_gearPage == 0)
            {
                if (_gear.Wearers(content)) _gearPage = 1;
                _paint.Text("Workers fetch their outfit from your storages. Equip now sends them at once.", content.X, foot, 18 * s, _paint.Dim, 11);
            }
            else if (_gearPage == 1)
            {
                _gear.Outfits(content);
                _paint.Text("Each slot: leave it alone, wear the best there is, or one item. Backpacks and locked items are never touched.", content.X, foot, 18 * s, _paint.Dim, 11);
            }
            else
            {
                _gear.Stores(content);
                _paint.Text("Untick a storage to keep a private stash. This counts for your whole clan.", content.X, foot, 18 * s, _paint.Dim, 11);
            }
        }
    }
}
