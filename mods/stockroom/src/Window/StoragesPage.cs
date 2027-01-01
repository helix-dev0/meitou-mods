using System.Numerics;
using Meitou.Data.Ui;

namespace Stockroom.Window;

/// <summary>The Storages page: the storages by name, fullest first, and what the chosen one holds.</summary>
sealed class StoragesPage(Screen screen)
{
    sealed class Row
    {
        public required Shed Shed;
        public bool Sub;
        public bool Group => Shed.Parts.Count > 0;
        public string Count = "", Value = "", Names = "";
    }

    const ulong RowId = 0x53746f636b530000UL, HeldId = 0x53746f636b480000UL;

    readonly Paint _paint = screen.Paint;
    readonly List<Row> _rows = [];
    readonly Dictionary<int, string> _listIds = [];
    readonly Dictionary<string, string> _heldIds = new(StringComparer.Ordinal);
    int _made = -1;
    string _site = "\0";
    Shed? _picked;
    string _value = "";
    readonly List<(Heap Heap, string Count)> _holds = [];

    static string Full(Shed shed) => shed.Own.Length > 0 ? $"{Words.Count(shed.Used)} / {Words.Count(shed.Size)}" : Words.Percent(shed.Fill);

    void Make()
    {
        var pile = screen.Pile!;
        if (_made != screen.Version)
        {
            (_made, _site) = (screen.Version, "\0");
            _rows.Clear();
            foreach (var shed in pile.Sheds)
            {
                if (!screen.Matches(shed.Label) && !shed.Holds.Any(h => screen.Matches(h.Name))) continue;
                var row = new Row
                {
                    Shed = shed,
                    Count = shed.Parts.Count > 0 ? "x" + shed.Parts.Count : "",
                    Value = Full(shed),
                    Names = shed.Own.Length > 0 ? "" : string.Join(", ", shed.Holds.Select(h => h.Name)),
                };
                _rows.Add(row);
                if (row.Group && screen.Unfolded.Contains(Fold(shed)))
                    foreach (var part in shed.Parts) _rows.Add(new Row { Shed = part, Sub = true, Value = Full(part) });
            }
        }
        if (_site == screen.Site) return;

        _site = screen.Site;
        var all = pile.Sheds.SelectMany(s => s.Parts.Count > 0 ? (IEnumerable<Shed>)s.Parts : [s]);
        _picked = all.FirstOrDefault(s => s.Site == screen.Site) ?? all.MaxBy(s => s.Holds.Count);
        _holds.Clear();
        if (_picked is null) return;
        _value = Full(_picked);
        foreach (var heap in _picked.Holds) _holds.Add((heap, Words.Count(heap.Count)));
    }

    readonly Dictionary<(int, string, string), string> _folds = [];

    /// <summary>The name a group is unfolded under: one per outpost, made once.</summary>
    string Fold(Shed group)
    {
        var key = (screen.Town, group.Label, group.Own);
        if (!_folds.TryGetValue(key, out var fold)) _folds[key] = fold = $"{screen.Town}:{group.Label}:{group.Own}";
        return fold;
    }

    public void Draw(UiRect list, UiRect side)
    {
        Make();
        List(list);
        Side(side);
    }

    void List(UiRect list)
    {
        var ui = _paint.Ui;
        float s = _paint.S, row = 30 * s, x = list.X + 10 * s, width = list.Width - 20 * s;
        // The arrow, the icon, the name, the bar, the figure, what it holds.
        float icon = x + 26 * s, name = x + 60 * s, bar = x + 290 * s, value = x + 440 * s, holds = value + 96 * s, end = x + width - 6 * s;

        float y = list.Y + 4 * s;
        _paint.Text("Storage", name, y, row, _paint.Dim, 11.5f);
        _paint.Text("Full", bar + 20 * s, y, row, _paint.Dim, 11.5f);
        _paint.Text("Holds", holds + 22 * s, y, row, _paint.Dim, 11.5f);
        _paint.Divider(x, y + row, width);

        var area = new UiRect(list.X, list.Y + row + 9 * s, list.Width, list.Height - row - 10 * s);
        float content = 8 * s + _rows.Count * row;
        if (!_listIds.TryGetValue(screen.Town, out var id)) _listIds[screen.Town] = id = "sheds:" + screen.Town;

        y = area.Y - Kit.BeginScroll(ui, id, area, content);
        try
        {
            for (int i = 0; i < _rows.Count; i++, y += row)
            {
                if (y + row < area.Y || y > area.Y + area.Height) continue;
                var r = _rows[i];
                var shed = r.Shed;
                bool on = !r.Group && shed == _picked;
                var line = new UiRect(x, y, width, row);
                var (hovered, clicked) = _paint.Click(RowId + (ulong)i, line);
                if (on || hovered) ui.Fill(line, on ? ui.Tokens.SelectedFill with { W = .6f } : _paint.Rim with { W = .07f }, 3);
                _paint.Divider(x, y + row - s, width);
                var ink = on || hovered ? _paint.Bright : _paint.Main;
                if (r.Group) _paint.Chevron(x + 16 * s, y + row / 2, screen.Unfolded.Contains(Fold(shed)), _paint.Dim);
                if (!r.Sub) Kit.Icon(ui, shed.Own.Length > 0 ? shed.Own : shed.Holds.Count > 0 ? shed.Holds[0].Item : "",
                    new UiRect(icon + 3 * s, y + 3 * s, 28 * s, 24 * s));
                float from = r.Sub ? name + 12 * s : name, room = bar - from;
                float count = r.Count.Length > 0 ? _paint.Width(r.Count) + 5 * s : 0;
                float used = _paint.Fitted(shed.Label, from, y, room - count - 4 * s, row, ink);
                if (r.Count.Length > 0) _paint.Text(r.Count, from + used + 5 * s, y, row, _paint.Faint);
                _paint.Meter(bar + 20 * s, y + row / 2 - 2.5f * s, 130 * s, 5, shed.Fill, full: shed.Fill >= Stockpile.Brimming);
                _paint.Right(r.Value, value + 96 * s, y, row, _paint.Bright, 12.5f);
                if (!r.Sub && shed.Own.Length == 0) Strip(r, holds + 22 * s, y, end);
                if (!clicked) continue;
                if (r.Group)
                {
                    if (!screen.Unfolded.Remove(Fold(shed))) screen.Unfolded.Add(Fold(shed));
                    screen.Dirty = true;
                }
                else screen.Site = shed.Site;
            }
            if (_rows.Count == 0)
                _paint.Centred(screen.Search.Length > 0 ? "Nothing here by that name." : "No storages here.", area.X, area.Y + 60 * s, area.Width,
                    18 * s, _paint.Dim, 12.5f);
        }
        finally { Kit.EndScroll(ui, id, area, content); }
    }

    /// <summary>The pictures of what a mixed storage holds, or their names where there are none.</summary>
    void Strip(Row row, float x, float y, float end)
    {
        var holds = row.Shed.Holds;
        float s = _paint.S, step = 30 * s;
        int fit = Math.Max(0, Math.Min(9, (int)((end - x - 30 * s) / step)));
        int shown = Math.Min(holds.Count, fit), drawn = 0;
        for (int i = 0; i < shown; i++)
            if (Kit.Icon(_paint.Ui, holds[i].Item, new UiRect(x + i * step, y + 4 * s, 24 * s, 22 * s))) drawn++;
        if (drawn == 0)
        {
            _paint.Fitted(row.Names, x, y, end - x, 30 * s, _paint.Faint, 11);
            return;
        }
        if (holds.Count > shown) _paint.Fitted("+" + (holds.Count - shown), x + shown * step, y, end - x - shown * step, 30 * s, _paint.Faint, 11);
    }

    void Side(UiRect side)
    {
        if (_picked is not { } shed) return;

        var ui = _paint.Ui;
        float s = _paint.S, x = side.X + 13 * s, width = side.Width - 26 * s, y = side.Y + 12 * s;
        _paint.Fitted(shed.Label, x, y, width, 20 * s, _paint.Bright, 16);
        y += 27 * s;
        ui.KeyValue(new UiRect(x, y, width, 20 * s), shed.Own.Length > 0 ? "Holds" : "Space used", _value,
            shed.Fill >= Stockpile.Brimming ? _paint.Amber : _paint.Bright, 12);
        y += 22 * s;
        _paint.Meter(x, y, width, 6, shed.Fill, full: shed.Fill >= Stockpile.Brimming);
        y += 15 * s;
        _paint.Text("Holds", x, y, 18 * s, _paint.Head);
        _paint.Divider(x, y + 20 * s, width);
        y += 24 * s;

        var button = new UiRect(x, side.Y + side.Height - 34 * s, width, 25 * s);
        var area = new UiRect(side.X + 8 * s, y, side.Width - 12 * s, button.Y - 8 * s - y);
        float content = Math.Max(1, _holds.Count) * 28 * s;
        if (!_heldIds.TryGetValue(shed.Site, out var id)) _heldIds[shed.Site] = id = "holds:" + shed.Site;

        y = area.Y - Kit.BeginScroll(ui, id, area, content);
        try
        {
            for (int i = 0; i < _holds.Count; i++, y += 28 * s)
            {
                if (y + 28 * s < area.Y || y > area.Y + area.Height) continue;
                var (heap, count) = _holds[i];
                var line = new UiRect(x, y, width, 28 * s);
                var (hovered, clicked) = _paint.Click(HeldId + (ulong)i, line);
                if (hovered) ui.Fill(line, _paint.Rim with { W = .09f }, 3);
                Kit.Icon(ui, heap.Item, new UiRect(x + 5 * s, y + 4 * s, 22 * s, 20 * s));
                float took = _paint.Right(count, x + width - 6 * s, y, 28 * s, _paint.Bright, 12.5f);
                _paint.Fitted(heap.Name, x + 34 * s, y, width - took - 48 * s, 28 * s, _paint.Main, 12.5f);
                if (!clicked) continue;
                (screen.Page, screen.Category, screen.Item, screen.Search, screen.Dirty) = (Page.Items, -1, heap.Item, "", true);
            }
            if (_holds.Count == 0) _paint.Text("Empty", x + 5 * s, y, 28 * s, _paint.Main, 12.5f);
        }
        finally { Kit.EndScroll(ui, id, area, content); }

        if (ui.Button("show", button, "Show on the base") && Kit.Focus(shed.Position)) screen.Context.Interface.CloseWindow(Panel.Id);
    }
}
