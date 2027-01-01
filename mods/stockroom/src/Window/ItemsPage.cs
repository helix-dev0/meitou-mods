using System.Numerics;
using Meitou.Data.Ui;

namespace Stockroom.Window;

/// <summary>The Items page: tiles or a list on the left, where the chosen item is on the right.</summary>
sealed class ItemsPage(Screen screen)
{
    sealed class Cell
    {
        public required Good Good;
        public string Total = "", Stored = "", Machines = "", Room = "";
    }

    sealed class Section
    {
        public required string Name;
        public List<Cell> Cells = [];
    }

    /// <summary>A line of the side pane's list: a header, or a place.</summary>
    readonly record struct Line(string Text, string Count, Vector3 Position, bool Header);

    const ulong CellId = 0x53746f636b490000UL, PlaceId = 0x53746f636b500000UL;

    readonly Paint _paint = screen.Paint;
    readonly List<Section> _sections = [];
    readonly Dictionary<(int Town, int Category, Layout Layout), (string List, string Where)> _scrolls = [];
    int _made = -1;
    string _item = "\0";
    Good? _picked;
    readonly List<Line> _places = [];
    string _stored = "", _room = "", _machines = "", _carried = "";

    void Make()
    {
        var pile = screen.Pile!;
        if (_made != screen.Version)
        {
            (_made, _item) = (screen.Version, "\0");
            _sections.Clear();
            for (int kind = 0; kind < Kinds.Names.Length; kind++)
            {
                if (screen.Category >= 0 && screen.Category != kind) continue;
                var section = new Section { Name = Kinds.Names[kind] };
                foreach (var good in pile.Goods)
                    if ((int)good.Kind == kind && screen.Matches(good.Name))
                        section.Cells.Add(new Cell
                        {
                            Good = good,
                            Total = Words.Count(good.Total),
                            Stored = good.Stored > 0 ? Words.Count(good.Stored) : "-",
                            Machines = good.Machines > 0 ? Words.Count(good.Machines) : "-",
                            Room = good.HasOwn ? Words.Count(Math.Max(0, good.Capacity - good.Dedicated)) : "",
                        });
                if (section.Cells.Count > 0) _sections.Add(section);
            }
        }
        if (_item == screen.Item) return;

        _item = screen.Item;
        // The side pane speaks of something in the list: the chosen item when the tab and the search show it, else the first.
        _picked = _sections.SelectMany(section => section.Cells).FirstOrDefault(cell => cell.Good.Item == screen.Item)?.Good
            ?? (_sections.Count > 0 ? _sections[0].Cells[0].Good : null);
        _places.Clear();
        if (_picked is not { } chosen) return;

        _stored = Words.Count(chosen.Stored) + (chosen.HasOwn && chosen.Dedicated == chosen.Stored ? " / " + Words.Count(chosen.Capacity) : "");
        _room = Words.Count(Math.Max(0, chosen.Capacity - chosen.Dedicated));
        _machines = Words.Count(chosen.Machines);
        _carried = Words.Count(chosen.Carried);
        void Add(string header, List<Spot> spots)
        {
            if (spots.Count == 0) return;
            _places.Add(new Line(header, "", default, true));
            foreach (var spot in spots) _places.Add(new Line(spot.Label, Words.Count(spot.Count), spot.Position, false));
        }
        Add("Storages", chosen.InStorage);
        Add("Machines", chosen.InMachines);
        Add("People", chosen.OnPeople);
    }

    (string List, string Where) Scrolls()
    {
        var key = (screen.Town, screen.Category, screen.Choices.Layout);
        if (!_scrolls.TryGetValue(key, out var ids))
            _scrolls[key] = ids = ($"items:{key.Town}:{key.Category}:{key.Layout}", $"where:{key.Town}");
        return ids;
    }

    public void Draw(UiRect list, UiRect side)
    {
        Make();
        var (listId, whereId) = Scrolls();
        if (screen.Choices.Layout == Layout.List) List(list, listId);
        else Tiles(list, listId);
        Side(side, whereId);
    }

    float SectionHead(Section section, float x, float y, float width)
    {
        float s = _paint.S;
        if (screen.Category >= 0) return y + (screen.Choices.Layout == Layout.Tiles ? 7 * s : 0);
        _paint.Fitted(section.Name, x + 2 * s, y + 9 * s, width, 17 * s, _paint.Head, 13);
        _paint.Divider(x, y + 30 * s, width);
        return y + 38 * s;
    }

    void Nothing(UiRect list) =>
        _paint.Centred(screen.Search.Length > 0 ? "Nothing here by that name." : "Nothing stored here.", list.X, list.Y + 60 * _paint.S, list.Width,
            18 * _paint.S, _paint.Dim, 12.5f);

    void Tiles(UiRect list, string id)
    {
        float s = _paint.S, gap = 7 * s, tall = 104 * s;
        float width = list.Width - 20 * s, wide = (width - 5 * gap) / 6;
        float content = 14 * s;
        foreach (var section in _sections)
        {
            int rows = (section.Cells.Count + 5) / 6;
            content += (screen.Category >= 0 ? 7 * s : 38 * s) + rows * (tall + gap) - gap;
        }

        float y = list.Y + 4 * s - Kit.BeginScroll(_paint.Ui, id, list, content), x = list.X + 10 * s;
        try
        {
            ulong n = 0;
            foreach (var section in _sections)
            {
                y = SectionHead(section, x, y, width);
                for (int i = 0; i < section.Cells.Count; i++, n++)
                {
                    float top = y + i / 6 * (tall + gap);
                    if (top + tall < list.Y || top > list.Y + list.Height) continue;
                    Tile(section.Cells[i], new UiRect(MathF.Round(x + i % 6 * (wide + gap)), MathF.Round(top), MathF.Round(wide), MathF.Round(tall)), n);
                }
                y += (section.Cells.Count + 5) / 6 * (tall + gap) - gap;
            }
            if (_sections.Count == 0) Nothing(list);
        }
        finally { Kit.EndScroll(_paint.Ui, id, list, content); }
    }

    void Tile(Cell cell, UiRect rect, ulong n)
    {
        var ui = _paint.Ui;
        var good = cell.Good;
        float s = _paint.S;
        bool on = good == _picked, zero = good.Total == 0;
        var (hovered, clicked) = _paint.Click(CellId + n, rect);
        var rim = _paint.Rim;
        ui.Fill(rect, rim with { W = on ? .15f : .06f }, 4, on ? _paint.Head : rim with { W = hovered ? .42f : .13f });
        Kit.Icon(ui, good.Item, new UiRect(rect.X + (rect.Width - 62 * s) / 2, rect.Y + 7 * s, 62 * s, 50 * s), zero ? .32f : 1, zero ? 1 : 0);
        var number = !zero ? _paint.Big : good.Red ? _paint.Bad : _paint.Dim;
        _paint.Centred(cell.Total, rect.X, rect.Y + 58 * s, rect.Width, 20 * s, number, 16);
        _paint.Centred(good.Name, rect.X + 5 * s, rect.Y + 78 * s, rect.Width - 10 * s, 15 * s, _paint.Main, 11);
        if (good.HasOwn)
            _paint.Meter(rect.X + 8 * s, rect.Y + rect.Height - 9 * s, rect.Width - 16 * s, 4, good.Fill, full: good.Fill >= Stockpile.Brimming);
        _paint.Tip(rect, good.Name);
        if (clicked) screen.Item = good.Item;
    }

    void List(UiRect list, string id)
    {
        var ui = _paint.Ui;
        float s = _paint.S, row = 30 * s, width = list.Width - 20 * s, x = list.X + 10 * s;
        // Icon, name (what is left), Total, Stored, Machines, the bar, Room.
        // Each of the three numbers is where its column ends.
        float room = x + width - 6 * s, bar = room - 70 * s - 150 * s, machines = bar, stored = machines - 76 * s, total = stored - 76 * s;
        float name = x + 42 * s;

        var head = new UiRect(list.X, list.Y, list.Width, row);
        float y = list.Y + 4 * s;
        _paint.Text("Item", name, y, row, _paint.Dim, 11.5f);
        _paint.Right("Total", total, y, row, _paint.Dim, 11.5f);
        _paint.Right("Stored", stored, y, row, _paint.Dim, 11.5f);
        _paint.Right("Machines", machines, y, row, _paint.Dim, 11.5f);
        _paint.Text("Storage", bar + 20 * s, y, row, _paint.Dim, 11.5f);
        _paint.Right("Room", room, y, row, _paint.Dim, 11.5f);
        _paint.Divider(x, y + row, width);

        var area = new UiRect(list.X, head.Y + row + 5 * s, list.Width, list.Height - row - 6 * s);
        float content = 12 * s;
        foreach (var section in _sections) content += (screen.Category >= 0 ? 0 : 38 * s) + section.Cells.Count * row;

        y = area.Y - Kit.BeginScroll(ui, id, area, content);
        try
        {
            ulong n = 0;
            foreach (var section in _sections)
            {
                y = SectionHead(section, x, y, width);
                foreach (var cell in section.Cells)
                {
                    n++;
                    if (y + row < area.Y || y > area.Y + area.Height)
                    {
                        y += row;
                        continue;
                    }
                    var good = cell.Good;
                    bool on = good == _picked, zero = good.Total == 0;
                    var line = new UiRect(x, y, width, row);
                    var (hovered, clicked) = _paint.Click(CellId + n, line);
                    if (on || hovered) ui.Fill(line, on ? ui.Tokens.SelectedFill with { W = .6f } : _paint.Rim with { W = .07f }, 3);
                    _paint.Divider(x, y + row - s, width);
                    Kit.Icon(ui, good.Item, new UiRect(x + 10 * s, y + 3 * s, 28 * s, 24 * s), zero ? .35f : 1);
                    _paint.Fitted(good.Name, name, y, total - 60 * s - name, row, on || hovered ? _paint.Bright : _paint.Main);
                    _paint.Right(cell.Total, total, y, row, !zero ? _paint.Bright : good.Red ? _paint.Bad : _paint.Dim, 12.5f);
                    _paint.Right(cell.Stored, stored, y, row, _paint.Dim);
                    _paint.Right(cell.Machines, machines, y, row, _paint.Dim);
                    if (good.HasOwn)
                        _paint.Meter(bar + 20 * s, y + row / 2 - 2.5f * s, 130 * s, 5, good.Fill, full: good.Fill >= Stockpile.Brimming);
                    _paint.Right(cell.Room, room, y, row, _paint.Dim);
                    if (clicked) screen.Item = good.Item;
                    y += row;
                }
            }
            if (_sections.Count == 0) Nothing(area);
        }
        finally { Kit.EndScroll(ui, id, area, content); }
    }

    void Side(UiRect side, string id)
    {
        if (_picked is not { } good) return;

        var ui = _paint.Ui;
        float s = _paint.S, x = side.X + 13 * s, width = side.Width - 26 * s, y = side.Y + 12 * s;
        var big = new UiRect(x, y, width, 92 * s);
        ui.Fill(big, new Vector4(.165f, .141f, .129f, .85f), 4);
        Kit.Icon(ui, good.Item, new UiRect(x + (width - 112 * s) / 2, y + 6 * s, 112 * s, 80 * s));
        y += 102 * s;
        _paint.Fitted(good.Name, x, y, width, 20 * s, _paint.Bright, 16);
        y += 27 * s;

        void Row(string key, string value, Vector4 colour)
        {
            ui.KeyValue(new UiRect(x, y, width, 20 * s), key, value, colour, 12);
            y += 20 * s;
        }

        Row("In storage", _stored, _paint.Bright);
        if (good.HasOwn)
        {
            _paint.Meter(x, y + 2 * s, width, 6, good.Fill, full: good.Fill >= Stockpile.Brimming);
            y += 11 * s;
            Row("Room for more", _room, good.Capacity > good.Dedicated ? _paint.Bright : _paint.Amber);
        }
        Row("In machines", _machines, _paint.Bright);
        Row("Carried by people here", _carried, _paint.Bright);

        var area = new UiRect(side.X + 8 * s, y + 3 * s, side.Width - 12 * s, side.Y + side.Height - y - 9 * s);
        if (area.Height < 20 * s) return;
        float content = 4 * s;
        foreach (var line in _places) content += (line.Header ? 30 : 23) * s;

        y = area.Y - Kit.BeginScroll(ui, id, area, content);
        try
        {
            for (int i = 0; i < _places.Count; i++)
            {
                var line = _places[i];
                float h = (line.Header ? 30 : 23) * s;
                if (y + h >= area.Y && y <= area.Y + area.Height)
                {
                    if (line.Header)
                    {
                        _paint.Text(line.Text, x, y + 9 * s, 17 * s, _paint.Head);
                        _paint.Divider(x, y + 28 * s, width);
                    }
                    else Place(line, PlaceId + (ulong)i, new UiRect(x, y, width, h));
                }
                y += h;
            }
        }
        finally { Kit.EndScroll(ui, id, area, content); }
    }

    void Place(in Line line, ulong id, UiRect rect)
    {
        float s = _paint.S;
        var (hovered, clicked) = _paint.Click(id, rect);
        if (hovered) _paint.Ui.Fill(rect, _paint.Rim with { W = .09f }, 3);
        float arrow = rect.X + rect.Width - 8 * s;
        float count = _paint.Right(line.Count, arrow - 7 * s, rect.Y, rect.Height, _paint.Bright, 12.5f);
        _paint.Fitted(line.Text, rect.X + 5 * s, rect.Y, rect.Width - count - 34 * s, rect.Height, _paint.Main, 12.5f);
        _paint.Chevron(arrow, rect.Y + rect.Height / 2, false, hovered ? _paint.Bright : _paint.Ui.Tokens.Brass);
        _paint.Tip(rect, "Show on the base");
        if (clicked && Kit.Focus(line.Position)) screen.Context.Interface.CloseWindow(Panel.Id);
    }
}
