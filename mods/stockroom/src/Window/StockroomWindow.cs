using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui.Hud;
using Meitou.Modding;
using Stockroom.Core;

namespace Stockroom.Window;

/// <summary>
/// The Stockroom window: a panel of the Meitou interface, opened by a button above the command dock or a key. It only shows what the server counted
/// and reads the player's own game data. The classic interface has no such panels.
/// </summary>
public static class StockroomWindow
{
    public static void Install(ModContext context, Func<StockroomView> view)
    {
        var choices = new Choices();
        var group = context.AddSettings(choices);
        Kit.Start(context);
        var panel = new Panel(context, view, choices, (key, value) => group.Settings.First(s => s.Key == key).Set(value));
        context.MeitouUi.AddPanel(Panel.Id, new MeitouPanelOptions("Stockroom", Panel.Width, Panel.Height), panel.Draw);
        // A HUD dock, so Meitou's HUD Edit Mode moves, scales and hides it. It stands 6 above the Floor and speed buttons, 96 in from the command
        // dock's left edge: the first 92 are Straw Boss's "Base" dock (16 from the right and 248 from the bottom is where the command dock's corner
        // is, and it is 498 wide). One unit more in height, for the button sinking when pressed.
        context.MeitouUi.AddHudDock("stock",
            new MeitouDockOptions("Stockroom", 92, 27, HudAnchor.BottomRight, -(16 + 498 - 92 - 96), -(16 + 248 + 6 - 1)) { Bare = static () => true },
            (_, canvas, rect) =>
            {
                if (canvas.Button("open", rect with { Height = 26 * canvas.Scale }, "Stock", selected: context.Interface.IsWindowOpen(Panel.Id),
                    tooltip: "Stockroom: what each outpost holds and what it makes"))
                    panel.Toggle();
            });
        // "/" is free in the game's and Meitou's maps and in our other mods; it can be rebound on the Controls page.
        context.AddKeyAction("window", "Open or close the window", _ => panel.Toggle(), Binding.Of(Key.Slash));
        context.AddFrame(panel.Frame);
    }
}

sealed class Panel
{
    public const string Id = "window";
    /// <summary>Low enough to stay on a 16:9 screen at interface scale 1.5.</summary>
    public const float Width = 1130, Height = 648;

    readonly Screen _screen;
    readonly Paint _paint;
    readonly Action<string, object> _keep;
    readonly ItemsPage _items;
    readonly StoragesPage _storages;
    readonly ProductionPage _production;
    bool _menu, _broken, _open;
    Vector2 _pointer;

    // The words of the tabs and the footer, made with the lists.
    int _made = -1;
    string[] _outposts = [];
    readonly string[] _categories = new string[Kinds.Names.Length + 1];
    readonly int[] _counts = new int[Kinds.Names.Length + 1];
    string _full = "", _gone = "", _stores = "";

    public Panel(ModContext context, Func<StockroomView> view, Choices choices, Action<string, object> keep)
    {
        _screen = new Screen(context, view, choices);
        _paint = _screen.Paint;
        _keep = keep;
        _items = new ItemsPage(_screen);
        _storages = new StoragesPage(_screen);
        _production = new ProductionPage(_screen);
    }

    public void Toggle()
    {
        var windows = _screen.Context.Interface;
        if (windows.IsWindowOpen(Id)) windows.CloseWindow(Id);
        else windows.OpenWindow(Id);
    }

    /// <summary>Once a frame: the player's interface for icons and the camera, and what has to happen when the window goes.</summary>
    public void Frame(ModFrame frame)
    {
        Kit.Watch(frame);
        _pointer = frame.Pointer;
        bool open = _screen.Context.Interface.IsWindowOpen(Id);
        if (open == _open) return;

        _open = open;
        if (open) return;

        // Opening it again tries again.
        (_broken, _menu) = (false, false);
        _screen.Search = "";
        _screen.Dirty = true;
        Kit.StopTyping();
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
                _screen.Context.LogError("the window failed: " + e);
            }
        }
        float s = ui.Scale;
        ui.Text("Something went wrong. Close the window and open it again.", body.X + 12 * s, body.Y + 14 * s, 13, ui.Tokens.BadBright);
        ui.Text("If it happens again, Meitou's log.txt says why.", body.X + 12 * s, body.Y + 36 * s, 12, ui.Tokens.GreyedBright);
    }

    void DrawAll(MeitouHudContext hud, IMeitouCanvas ui, UiRect body)
    {
        _paint.Begin(ui);
        _paint.Pointer = Kit.Pointer(ui, _pointer);
        _screen.Refresh(hud.Snapshot.Viewer.Faction);
        if (_made != _screen.Version) Word();

        float s = ui.Scale, x = body.X + 12 * s, y = body.Y + 11 * s, right = body.X + body.Width - 12 * s, width = right - x;
        float bottom = body.Y + body.Height - 8 * s;

        if (_screen.Outpost is not { } outpost)
        {
            Note(body, _screen.Heard ? "No outposts yet" : "Waiting for the server",
                _screen.Heard ? "What your clan stores and makes shows up here." : "If this stays, the server does not run Stockroom.");
            return;
        }

        var cog = new UiRect(right - 27 * s, y, 27 * s, 25 * s);
        var menu = new UiRect(right - 250 * s, y + 29 * s, 250 * s, 104 * s);
        if (_menu && Kit.Pressed(ui) && !menu.Contains(_paint.Pointer.X, _paint.Pointer.Y) && !cog.Contains(_paint.Pointer.X, _paint.Pointer.Y)) _menu = false;

        Header(x, y, cog);
        // From here on the open menu takes the pointer from what it covers.
        _paint.Blocked = _menu ? menu : default;

        var pile = _screen.Pile!;
        bool bare = _screen.Page != Page.Production && pile.Stores == 0 && (pile.Goods.Count == 0 || _screen.Page != Page.Items && pile.Nothing);
        float row = y + 34 * s, main = row + 38 * s, foot = bottom - 14 * s;
        var area = new UiRect(x, main, width, foot - 7 * s - main);
        if (bare)
        {
            var whole = new UiRect(x, row, width, area.Y + area.Height - row);
            ui.Well(whole);
            Note(whole, "No storages here yet", "What you store at this outpost shows up here.");
        }
        else
        {
            Categories(x, row, right);
            var list = area with { Width = area.Width - 286 * s };
            var side = new UiRect(right - 276 * s, area.Y, 276 * s, area.Height);
            ui.Well(list);
            ui.Well(side);
            switch (_screen.Page)
            {
                case Page.Items: _items.Draw(list, side); break;
                case Page.Storages: _storages.Draw(list, side); break;
                default: _production.Draw(list, side); break;
            }
        }
        Footer(x, foot, right, bare);

        _paint.Blocked = default;
        if (_menu) Menu(menu);
    }

    /// <summary>Two lines in the middle of a place with nothing else in it.</summary>
    void Note(UiRect rect, string head, string line)
    {
        float s = _paint.S, y = rect.Y + rect.Height / 2 - 40 * s;
        _paint.Centred(head, rect.X, y, rect.Width, 20 * s, _paint.Bright, 15);
        _paint.Centred(line, rect.X, y + 25 * s, rect.Width, 18 * s, _paint.Dim, 12.5f);
    }

    void Word()
    {
        _made = _screen.Version;
        _outposts = [.. (_screen.Clan?.Outposts ?? []).Select(o => o.Town < 0 ? "Outside outposts" : o.Name.Length > 0 ? o.Name : "Outpost")];
        if (_screen.Pile is not { } pile) return;

        Array.Clear(_counts);
        foreach (var good in pile.Goods)
            if (good.Total > 0)
            {
                _counts[0]++;
                _counts[1 + (int)good.Kind]++;
            }
        for (int i = 0; i < _categories.Length; i++) _categories[i] = Words.Count(_counts[i]);
        _full = Words.Few(pile.Full);
        _gone = Words.Few(pile.Gone);
        _stores = Words.Count(pile.Stores);
    }

    static readonly string[] Pages = ["Items", "Storages", "Production"];
    static readonly string[] PageIds = ["page-items", "page-storages", "page-production"];
    readonly Dictionary<int, string> _townIds = [];
    int _firstOutpost;

    void Header(float x, float y, UiRect cog)
    {
        var ui = _paint.Ui;
        float s = _paint.S, right = cog.X;
        for (int i = Pages.Length - 1; i >= 0; i--)
        {
            float w = _paint.Width(Pages[i], 12, upper: true) + 28 * s;
            right -= w + 6 * s;
            if (ui.Button(PageIds[i], new UiRect(right, y, w, 25 * s), Pages[i], selected: (int)_screen.Page == i))
            {
                _screen.Page = (Page)i;
                _screen.Search = "";
                _screen.Dirty = true;
            }
        }

        if (ui.Button("cog", cog, Kit.HasLines ? "" : "...", selected: _menu, tooltip: "Layout, order, and what counts")) _menu = !_menu;
        Cog(new Vector2(cog.X + cog.Width / 2, cog.Y + 12 * s), _menu ? _paint.Bright : _paint.Dim);

        // The outposts as tabs; more than fit are reached with arrows.
        var clan = _screen.Clan!;
        float room = right - 18 * s - x;
        float All(float most)
        {
            float sum = 0;
            foreach (var name in _outposts) sum += MathF.Min(most, _paint.Width(name, 12, upper: true) + 28 * s) + 6 * s;
            return sum;
        }
        float widest = 240 * s;
        while (All(widest) > room && widest > 100 * s) widest -= 10 * s;
        bool paged = All(widest) > room;
        if (!paged) _firstOutpost = 0;
        _firstOutpost = Math.Clamp(_firstOutpost, 0, Math.Max(0, _outposts.Length - 1));

        float left = x, end = x + room;
        if (paged)
        {
            if (ui.Button("outposts-less", new UiRect(left, y, 22 * s, 25 * s), "<", disabled: _firstOutpost == 0)) _firstOutpost--;
            left += 28 * s;
            end -= 28 * s;
        }
        int shown = _firstOutpost;
        for (; shown < _outposts.Length; shown++)
        {
            float w = MathF.Min(widest, _paint.Width(_outposts[shown], 12, upper: true) + 28 * s);
            if (left + w > end && shown > _firstOutpost) break;
            var outpost = clan.Outposts[shown];
            if (!_townIds.TryGetValue(outpost.Town, out var id)) _townIds[outpost.Town] = id = "town" + outpost.Town;
            var rect = new UiRect(left, y, w, 25 * s);
            if (ui.Button(id, rect, _paint.Cut(_outposts[shown], w - 18 * s, 12, upper: true), selected: outpost.Town == _screen.Town))
            {
                _screen.Town = outpost.Town;
                _screen.Dirty = true;
            }
            left += w + 6 * s;
        }
        if (paged && ui.Button("outposts-more", new UiRect(end + 6 * s, y, 22 * s, 25 * s), ">", disabled: shown >= _outposts.Length)) _firstOutpost++;
    }

    void Cog(Vector2 at, Vector4 colour)
    {
        if (!Kit.HasLines) return;
        float s = _paint.S;
        for (int i = 0; i < 8; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.PI / 4);
            var way = new Vector2(cos, sin);
            Kit.Line(_paint.Ui, at + way * 4.5f * s, at + way * 6.6f * s, 2.2f * s, colour);
        }
        _paint.Ui.Fill(new UiRect(at.X - 4.6f * s, at.Y - 4.6f * s, 9.2f * s, 9.2f * s), default, 4.6f, colour, 2.2f);
    }

    /// <summary>The second row: the page's own tabs, and the search box.</summary>
    void Categories(float x, float y, float right)
    {
        var ui = _paint.Ui;
        float s = _paint.S, left = x;
        _paint.Divider(x, y + 28 * s, right - x);

        bool Tab(ulong id, string name, string count, bool on, bool empty)
        {
            float text = _paint.Width(name, 12.5f), number = count.Length > 0 ? _paint.Width(count, 11) + 5 * s : 0;
            var rect = new UiRect(left, y, text + number + 24 * s, 29 * s);
            var (hovered, clicked) = _paint.Click(id, rect);
            float alpha = empty && !on && !hovered ? .45f : 1;
            var ink = on || hovered ? _paint.Bright : _paint.Dim;
            _paint.Text(name, left + 12 * s, y + 4 * s, 18 * s, ink with { W = alpha }, 12.5f);
            if (count.Length > 0) _paint.Text(count, left + 12 * s + text + 5 * s, y + 5 * s, 17 * s, _paint.Faint with { W = .72f * alpha }, 11);
            if (on) ui.Fill(new UiRect(left, y + 27 * s, rect.Width, 2 * s), _paint.Head);
            left += rect.Width;
            return clicked;
        }

        switch (_screen.Page)
        {
            case Page.Items:
                for (int i = 0; i < _categories.Length; i++)
                    if (Tab(TabId + (ulong)i, i == 0 ? "All" : Kinds.Names[i - 1], _categories[i], _screen.Category == i - 1, _counts[i] == 0))
                    {
                        _screen.Category = i - 1;
                        _screen.Dirty = true;
                    }
                break;
            case Page.Storages:
                Tab(TabId + 20, "All storages", _stores, on: true, empty: false);
                break;
            default:
                if (Tab(TabId + 30, "Chain", "", !_screen.Rates, false)) _screen.Rates = false;
                if (Tab(TabId + 31, "Rates", "", _screen.Rates, false)) _screen.Rates = true;
                break;
        }

        var box = new UiRect(right - 190 * s, y, 190 * s, 24 * s);
        string query = _screen.Search;
        if (_menu)
        {
            // Behind the menu: seen, not used.
            ui.Well(box);
            _paint.Fitted(query.Length > 0 ? query : "Search", box.X + 9 * s, box.Y, box.Width - 18 * s, box.Height, _paint.Faint);
        }
        else if (Kit.Search(ui, box, ref query) && query != _screen.Search)
        {
            _screen.Search = query;
            _screen.Dirty = true;
        }
    }

    const ulong TabId = 0x53746f636b520000UL;

    void Footer(float x, float y, float right, bool bare)
    {
        float s = _paint.S, h = 14 * s;
        var faint = _paint.Faint;
        float left = x;
        void Part(string text, Vector4 colour, float end) => left += _paint.Fitted(text, left, y, end - left, h, colour, 11.5f);

        if (_screen.Page == Page.Production)
        {
            const string rates = "Rates are averages. The white mark is what its supplies allow.";
            float end = right - _paint.Right(rates, right, y, h, faint, 11.5f) - 20 * s;
            if (_screen.Rates) return;
            Part("Green", _paint.Good, end);
            Part(" is working, ", faint, end);
            Part("amber", _paint.Amber, end);
            Part(" is waiting for something, grey is idle.", faint, end);
            return;
        }

        var pile = _screen.Pile!;
        float limit = right;
        if (_screen.Choices.CountCarried) limit -= _paint.Right("Counts what people here carry", right, y, h, faint, 11.5f) + 20 * s;
        if (pile.Full.Count > 0)
        {
            Part("No room left: ", _paint.Amber, limit);
            Part(_full, faint, pile.Gone.Count > 0 && !pile.Nothing ? x + (limit - x) * .55f : limit);
            left += 12 * s;
        }
        if (pile.Nothing)
        {
            if (!bare) Part("Nothing stored here yet. Greyed out: what the storages and machines here are for.", faint, limit);
        }
        else if (pile.Gone.Count > 0)
        {
            Part("None left: ", _paint.Bad, limit);
            Part(_gone, faint, limit);
        }
    }

    void Menu(UiRect rect)
    {
        var ui = _paint.Ui;
        float s = _paint.S;
        ui.Fill(rect, ui.Tokens.Plate with { W = 1 }, 5, _paint.Rim);
        float x = rect.X + 13 * s, right = rect.X + rect.Width - 13 * s, y = rect.Y + 10 * s;
        var choices = _screen.Choices;

        void Keep(string key, object value)
        {
            _keep(key, value);
            _screen.Dirty = true;
        }

        _paint.Text("Layout", x, y, 23 * s, _paint.Main, 12.5f);
        int step = Stepper("layout-less", "layout-more", right, y, choices.Layout == Layout.Tiles ? "Tiles" : "List");
        if (step != 0) Keep(nameof(Choices.Layout), (Layout)(((int)choices.Layout + step + 2) % 2));
        y += 28 * s;

        _paint.Text("Sort by", x, y, 23 * s, _paint.Main, 12.5f);
        step = Stepper("sort-less", "sort-more", right, y, choices.Sort switch { SortBy.Name => "Name", SortBy.Fullest => "Fullest", _ => "Most" });
        if (step != 0) Keep(nameof(Choices.Sort), (SortBy)(((int)choices.Sort + step + 3) % 3));
        y += 28 * s;

        _paint.Fitted("Count what people carry", x, y, right - x - 24 * s, 23 * s, _paint.Main, 12.5f);
        if (ui.Tick("carried", new UiRect(right - 18 * s, y + 2 * s, 18 * s, 18 * s), choices.CountCarried))
            Keep(nameof(Choices.CountCarried), !choices.CountCarried);
    }

    /// <summary>"&lt; label &gt;" ending at <paramref name="right"/>: -1 or 1 on an arrow, else 0.</summary>
    int Stepper(string lessId, string moreId, float right, float y, string label)
    {
        var ui = _paint.Ui;
        float s = _paint.S;
        int step = 0;
        if (ui.Button(lessId, new UiRect(right - 128 * s, y, 18 * s, 21 * s), "<")) step = -1;
        if (ui.Button(moreId, new UiRect(right - 18 * s, y, 18 * s, 21 * s), ">")) step = 1;
        var middle = new UiRect(right - 107 * s, y, 86 * s, 21 * s);
        ui.Well(middle);
        _paint.Centred(label, middle.X, y, middle.Width, middle.Height, _paint.Bright, 11.5f);
        return step;
    }
}
