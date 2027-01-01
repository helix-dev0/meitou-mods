using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Meitou.Data.Ui;

namespace Stockroom.Window;

/// <summary>The Production page: the machines joined by lines, or a table of what is made and used a day; the chosen one on the right.</summary>
sealed class ProductionPage(Screen screen)
{
    sealed class Card
    {
        public required Node Node;
        public string Now = "", Most = "", Tip = "";
    }

    sealed class Row
    {
        public required Flow Flow;
        public string Made = "", Used = "", Net = "", Most = "";
    }

    readonly record struct Fact(string Key, string Value, Tint Tint, bool Meter);

    enum Tint { Plain, Good, Bad }

    readonly record struct Link(string Item, string Text, string Figure, string Node);

    const ulong CardId = 0x53746f636b430000UL, RowId = 0x53746f636b410000UL, UserId = 0x53746f636b550000UL;

    readonly Paint _paint = screen.Paint;
    Card[] _cards = [];
    readonly List<Row> _rows = [];
    readonly List<Fact> _facts = [];
    readonly List<Link> _takes = [], _also = [], _users = [];
    readonly Dictionary<int, (string Chain, string Rates)> _ids = [];
    readonly Dictionary<string, string> _sideIds = new(StringComparer.Ordinal);
    int _made = -1, _picked = -1, _firstColumn;
    string _node = "\0";
    float _sideHeight;

    void Make()
    {
        var plant = screen.Plant!;
        if (_made != screen.Version)
        {
            (_made, _node) = (screen.Version, "\0");
            _cards = [.. plant.Nodes.Select(n => new Card
            {
                Node = n,
                Now = n.Item.Length == 0 || n.Measuring ? "-" : Words.Rate(n.Now),
                Most = n.Item.Length == 0 ? "" : n.Most > 0 ? " / " + Words.Rate(n.Most) + " a day" : " a day",
                Tip = n.AwaitsCrop ? $"{n.Title}\n{n.Why}\n{Words.MeasuringCrop}"
                    : n.Measuring ? n.Title + "\n" + n.Why : $"{n.Title}\n{n.Why}\nAverage over {Words.Hours(n.Hours)}",
            })];
            _rows.Clear();
            foreach (var flow in plant.Flows)
                if (screen.Matches(flow.Name))
                    _rows.Add(new Row
                    {
                        Flow = flow,
                        Made = flow.Measuring ? "-" : Words.Rate(flow.Made),
                        Used = flow.Used > 0 ? Words.Rate(flow.Used) : "-",
                        Net = flow.Measuring ? "-" : Words.Net(flow.Net),
                        Most = flow.Most > 0 ? Words.Rate(flow.Most) : "",
                    });
        }
        if (_node == screen.Node) return;

        _node = screen.Node;
        _picked = Array.FindIndex(plant.Nodes, n => n.Key == screen.Node);
        // A bench that moved on to another thing is still the same bench.
        if (_picked < 0 && screen.Node.Length > 0)
        {
            string building = screen.Node[..(screen.Node.IndexOf('|') + 1)];
            _picked = Array.FindIndex(plant.Nodes, n => n.Key.StartsWith(building, StringComparison.Ordinal));
        }
        if (_picked < 0)
            for (int i = 0; i < plant.Nodes.Length; i++)
                if (_picked < 0 || (plant.Nodes[i].Row, plant.Nodes[i].Column).CompareTo((plant.Nodes[_picked].Row, plant.Nodes[_picked].Column)) < 0)
                    _picked = i;
        Describe();
    }

    /// <summary>The words of the side pane.</summary>
    void Describe()
    {
        _facts.Clear();
        _takes.Clear();
        _also.Clear();
        _users.Clear();
        if (_picked < 0) return;

        var plant = screen.Plant!;
        var node = plant.Nodes[_picked];
        void Add(string key, string value, Tint tint = Tint.Plain, bool meter = false) => _facts.Add(new Fact(key, value, tint, meter));

        if (node.Item.Length > 0)
        {
            var flow = plant.Flows.First(f => f.Item == node.Item);
            var good = screen.Pile!.Goods.FirstOrDefault(g => g.Item == node.Item);
            int stock = good is null ? 0 : good.Stored + good.Machines;
            bool measuring = flow.Measuring;
            Add("Made a day", (node.Measuring ? "-" : Words.Rate(node.Now)) + (node.Most > 0 ? " / " + Words.Rate(node.Most) : ""), meter: node.Most > 0);
            // Only when the suppliers hold it back: more than its own most would read as a contradiction.
            if (node.Can >= 0 && node.Can < node.Most) Add("Its supplies allow", Words.Rate(node.Can));
            // Other cards make it too, and what is used and the net are of all of them.
            if (!measuring && flow.Made > (node.Measuring ? 0 : node.Now) + .05f) Add("All that make it", Words.Rate(flow.Made));
            Add("Used a day", Words.Rate(flow.Used));
            float net = flow.Net;
            if (!measuring) Add("Net a day", Words.Net(net), net < -.05f ? Tint.Bad : net > .05f ? Tint.Good : Tint.Plain);
            Add("In stock", Words.Count(stock));
            if (!measuring && net < -.05f) Add("Lasts", Words.Days((int)(stock / -net)));
            if (node.Why != Words.Running && node.Why != Words.Idle) Add("Held back by", node.Why);
            int price = screen.Facts.Price(node.Item);
            if (price > 0)
            {
                Add("Price each", Words.Cats(price));
                if (!node.Measuring) Add("Worth a day", Words.Cats((long)MathF.Round(node.Now * price)));
            }
        }
        else Add("Held back by", node.Why);
        if (!node.Measuring) Add("Average over", Words.Hours(node.Hours));

        foreach (var take in node.Takes)
            // Without an amount it is no part of the recipe, only something used in the hours measured.
            if (take.PerUnit > 0) _takes.Add(new Link(take.Item, take.Name, take.PerUnit.ToString("0.##", CultureInfo.InvariantCulture), ""));
        foreach (var output in node.Finished)
            if (output.Item != node.Item) _also.Add(new Link(output.Item, output.Name, Words.Rate(output.PerDay), ""));
        if (node.Item.Length == 0) return;
        foreach (var other in plant.Nodes)
            foreach (var take in other.Takes)
                if (take.Item == node.Item) _users.Add(new Link("", other.Title, Words.Rate(take.Used), other.Key));
    }

    public void Draw(UiRect list, UiRect side)
    {
        Make();
        var plant = screen.Plant!;
        if (plant.Nodes.Length == 0)
        {
            float s = _paint.S;
            _paint.Centred("Nothing is made here yet", list.X, list.Y + 60 * s, list.Width, 20 * s, _paint.Bright, 15);
            _paint.Centred("Machines, farms and rocks at this outpost show up here.", list.X, list.Y + 85 * s, list.Width, 18 * s, _paint.Dim, 12.5f);
            return;
        }
        if (!_ids.TryGetValue(screen.Town, out var ids)) _ids[screen.Town] = ids = ("chain:" + screen.Town, "rates:" + screen.Town);
        if (screen.Rates) Rates(list, ids.Rates);
        else Chain(list, ids.Chain);
        Side(side);
    }

    void Chain(UiRect list, string id)
    {
        var ui = _paint.Ui;
        var plant = screen.Plant!;
        float s = _paint.S, inner = list.Width - 12 * s;
        // Cards get narrower before arrows are needed to reach the far columns.
        float gap = 28 * s, pitch = 204 * s;
        if (plant.Columns * pitch - gap > inner) pitch = MathF.Max(178 * s, (inner + gap) / plant.Columns);
        int fit = Math.Max(1, (int)((inner + gap + .5f) / pitch));
        bool paged = plant.Columns > fit;
        _firstColumn = paged ? Math.Clamp(_firstColumn, 0, plant.Columns - fit) : 0;
        float wide = pitch - gap, tall = 64 * s;

        var area = paged ? list with { Height = list.Height - 30 * s } : list;
        // Rows move closer before the chain has to scroll.
        float step = plant.Rows > 1 ? Math.Clamp((area.Height - 16 * s - tall) / (plant.Rows - 1), 76 * s, 87 * s) : 87 * s;
        float content = 16 * s + (plant.Rows - 1) * step + tall;
        float top = area.Y + 8 * s - Kit.BeginScroll(ui, id, area, content);
        float left = list.X + 8 * s - _firstColumn * pitch;
        try
        {
            float phase = (float)(Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency % 1.1) / 1.1f * 14 * s;
            var still = new Vector4(.29f, .259f, .231f, 1);
            foreach (var edge in plant.Edges)
            {
                var from = plant.Nodes[edge.From];
                var to = plant.Nodes[edge.To];
                float x0 = left + from.Column * pitch + wide, y0 = top + from.Row * step + 32 * s;
                float x1 = left + to.Column * pitch, y1 = top + to.Row * step + (from.Row == to.Row ? 32 : 50) * s;
                if (MathF.Min(y0, y1) > area.Y + area.Height || MathF.Max(y0, y1) + 30 * s < area.Y) continue;
                if (MathF.Min(x0, x1) - 20 * s > area.X + area.Width || MathF.Max(x0, x1) + 20 * s < area.X) continue;
                float turn = x1 - 14 * s;
                if (to.Column > from.Column)
                {
                    if (from.Row == to.Row) Path(edge.Moving, phase, still, new(x0, y0), new(x1, y1));
                    else Path(edge.Moving, phase, still, new(x0, y0), new(turn, y0), new(turn, y1), new(x1, y1));
                }
                else
                {
                    // Back round a loop: under the supplier's row and in from the left.
                    float under = top + from.Row * step + tall + 11 * s;
                    Path(edge.Moving, phase, still, new(x0, y0), new(x0 + 9 * s, y0), new(x0 + 9 * s, under), new(turn, under), new(turn, y1), new(x1, y1));
                }
            }
            for (int i = 0; i < _cards.Length; i++)
            {
                var node = _cards[i].Node;
                float x = left + node.Column * pitch, y = top + node.Row * step;
                if (y + tall < area.Y || y > area.Y + area.Height || x + wide < area.X || x > area.X + area.Width) continue;
                Draw(_cards[i], new UiRect(MathF.Round(x), MathF.Round(y), MathF.Round(wide), MathF.Round(tall)), i);
            }
        }
        finally { Kit.EndScroll(ui, id, area, content); }

        if (!paged) return;
        float bottom = list.Y + list.Height - 27 * s;
        if (ui.Button("chain-less", new UiRect(list.X + list.Width - 62 * s, bottom, 26 * s, 22 * s), "<", disabled: _firstColumn == 0)) _firstColumn--;
        if (ui.Button("chain-more", new UiRect(list.X + list.Width - 32 * s, bottom, 26 * s, 22 * s), ">", disabled: _firstColumn >= plant.Columns - fit))
            _firstColumn++;
    }

    void Path(bool moving, float phase, Vector4 colour, params ReadOnlySpan<Vector2> points)
    {
        var ui = _paint.Ui;
        float s = _paint.S;
        for (int i = 1; i < points.Length; i++) Kit.Line(ui, points[i - 1], points[i], 3 * s, colour);
        if (!moving) return;

        // Dashes of 5 every 14, running towards the consumer.
        float along = phase - 14 * s, start = 0;
        for (int i = 1; i < points.Length; i++)
        {
            var a = points[i - 1];
            var way = points[i] - a;
            float length = way.Length();
            if (length < .5f) continue;
            way /= length;
            while (along < start + length)
            {
                float from = MathF.Max(0, along - start), to = MathF.Min(length, along + 5 * s - start);
                // The round ends add half the thickness at each side.
                if (to - from > 3 * s) Kit.Line(ui, a + way * (from + 1.5f * s), a + way * (to - 1.5f * s), 3 * s, _paint.Head);
                if (along + 5 * s > start + length) break;
                along += 14 * s;
            }
            start += length;
        }
    }

    void Draw(Card card, UiRect rect, int i)
    {
        var ui = _paint.Ui;
        var node = card.Node;
        float s = _paint.S;
        bool on = i == _picked;
        float a = screen.Matches(node.Name) || screen.Matches(node.Title) ? 1 : .22f;
        var (hovered, clicked) = _paint.Click(CardId + (ulong)i, rect);
        // Opaque, so that lines behind it end at its edge.
        ui.Fill(rect, ui.Tokens.Plate with { W = 1 }, 4);
        ui.Fill(rect, _paint.Rim with { W = (on ? .15f : .06f) * a }, 4, on ? _paint.Head : _paint.Rim with { W = (hovered ? .45f : .16f) * a });
        var stripe = node.Tone switch { Tone.Working => _paint.Good, Tone.Waiting => _paint.Amber, _ => ui.Tokens.Brass };
        ui.Fill(rect with { Width = 3 * s }, stripe with { W = a }, 1);
        Kit.Icon(ui, node.Item, new UiRect(rect.X + 6 * s, rect.Y + 9 * s, 34 * s, 32 * s), a);
        float x = rect.X + 43 * s, width = rect.Width - 48 * s;
        _paint.Fitted(node.Title, x, rect.Y + 5 * s, width, 15 * s, _paint.Bright with { W = a }, 11.5f);
        float now = _paint.Fitted(card.Now, x, rect.Y + 20 * s, width, 17 * s, _paint.Big with { W = a }, 13);
        _paint.Fitted(card.Most, x + now, rect.Y + 21 * s, width - now, 16 * s, _paint.Main with { W = a }, 12);
        _paint.Fitted(node.Why, x, rect.Y + 37 * s, width, 14 * s, (node.Tone == Tone.Waiting ? _paint.Amber : _paint.Dim) with { W = a }, 10.5f);
        if (node.Most > 0)
            _paint.Meter(rect.X + 7 * s, rect.Y + rect.Height - 8 * s, rect.Width - 14 * s, 4, node.Now / node.Most,
                node.Can > 0 ? node.Can / node.Most : -1, alpha: a);
        _paint.Tip(rect, card.Tip);
        if (clicked) screen.Node = node.Key;
    }

    void Rates(UiRect list, string id)
    {
        var ui = _paint.Ui;
        float s = _paint.S, row = 30 * s, x = list.X + 10 * s, width = list.Width - 20 * s;
        // Icon, name (what is left), Made, Used, Net, the bar, what holds it back.
        float end = x + width - 6 * s, held = end - 170 * s, bar = held - 190 * s, net = bar - 66 * s, used = net - 62 * s, made = used - 62 * s;
        float name = x + 42 * s;

        float y = list.Y + 4 * s;
        _paint.Fitted("Item, a day", name, y, made - name, row, _paint.Dim, 11.5f);
        _paint.Right("Made", made + 62 * s, y, row, _paint.Dim, 11.5f);
        _paint.Right("Used", used + 62 * s, y, row, _paint.Dim, 11.5f);
        _paint.Right("Net", bar, y, row, _paint.Dim, 11.5f);
        _paint.Text("Of the most it can", bar + 18 * s, y, row, _paint.Dim, 11.5f);
        _paint.Text("Held back by", held + 18 * s, y, row, _paint.Dim, 11.5f);
        _paint.Divider(x, y + row, width);

        var area = new UiRect(list.X, list.Y + row + 9 * s, list.Width, list.Height - row - 10 * s);
        float content = 8 * s + _rows.Count * row;
        y = area.Y - Kit.BeginScroll(ui, id, area, content);
        try
        {
            for (int i = 0; i < _rows.Count; i++, y += row)
            {
                if (y + row < area.Y || y > area.Y + area.Height) continue;
                var r = _rows[i];
                var flow = r.Flow;
                bool here = flow.Node >= 0, on = here && flow.Node == _picked && screen.Plant!.Nodes[_picked].Item == flow.Item;
                var line = new UiRect(x, y, width, row);
                var (hovered, clicked) = _paint.Click(RowId + (ulong)i, line);
                if (on || hovered && here) ui.Fill(line, on ? ui.Tokens.SelectedFill with { W = .6f } : _paint.Rim with { W = .07f }, 3);
                _paint.Divider(x, y + row - s, width);
                Kit.Icon(ui, flow.Item, new UiRect(x + 10 * s, y + 3 * s, 28 * s, 24 * s));
                _paint.Fitted(flow.Name, name, y, made - name, row, on ? _paint.Bright : _paint.Main);
                _paint.Right(r.Made, made + 62 * s, y, row, _paint.Bright, 12.5f);
                _paint.Right(r.Used, used + 62 * s, y, row, _paint.Dim);
                var ink = flow.Measuring || MathF.Abs(flow.Net) < .05f ? _paint.Bright : flow.Net > 0 ? _paint.Good : _paint.Bad;
                _paint.Right(r.Net, bar, y, row, ink, 12.5f);
                if (flow.Most > 0)
                {
                    _paint.Meter(bar + 18 * s, y + row / 2 - 3 * s, 113 * s, 6, flow.Made / flow.Most, flow.Can > 0 ? flow.Can / flow.Most : -1);
                    _paint.Right(r.Most, held, y, row, _paint.Faint, 11);
                }
                _paint.Fitted(flow.Why, held + 18 * s, y, end - held - 18 * s, row, _paint.Dim);
                if (clicked && here) screen.Node = screen.Plant!.Nodes[flow.Node].Key;
            }
            if (_rows.Count == 0)
                _paint.Centred("Nothing here by that name.", area.X, area.Y + 60 * s, area.Width, 18 * s, _paint.Dim, 12.5f);
        }
        finally { Kit.EndScroll(ui, id, area, content); }
    }

    void Side(UiRect side)
    {
        if (_picked < 0) return;

        var ui = _paint.Ui;
        var node = screen.Plant!.Nodes[_picked];
        float s = _paint.S, x = side.X + 13 * s, width = side.Width - 26 * s;
        var area = new UiRect(side.X + 2 * s, side.Y + 2 * s, side.Width - 4 * s, side.Height - 4 * s);
        if (!_sideIds.TryGetValue(node.Key, out var id)) _sideIds[node.Key] = id = "made:" + screen.Town + ":" + node.Key;
        float start = area.Y - Kit.BeginScroll(ui, id, area, _sideHeight), y = start + 10 * s;
        try
        {
            ui.Fill(new UiRect(x, y, width, 92 * s), new Vector4(.165f, .141f, .129f, .85f), 4);
            Kit.Icon(ui, node.Item, new UiRect(x + (width - 112 * s) / 2, y + 6 * s, 112 * s, 80 * s));
            y += 102 * s;
            _paint.Fitted(node.Item.Length > 0 ? node.Name : node.Title, x, y, width, 20 * s, _paint.Bright, 16);
            y += 27 * s;

            foreach (var fact in _facts)
            {
                var colour = fact.Tint switch { Tint.Good => _paint.Good, Tint.Bad => _paint.Bad, _ => _paint.Bright };
                ui.KeyValue(new UiRect(x, y, width, 20 * s), fact.Key, fact.Value, colour, 12);
                y += 20 * s;
                if (!fact.Meter) continue;
                _paint.Meter(x, y + 2 * s, width, 6, node.Most > 0 ? node.Now / node.Most : 0, node.Can > 0 && node.Most > 0 ? node.Can / node.Most : -1);
                y += 11 * s;
            }
            if (node.AwaitsCrop)
            {
                _paint.Fitted(Words.MeasuringCrop, x, y, width, 20 * s, _paint.Dim, 12);
                y += 20 * s;
            }

            Heading("Each one takes", _takes.Count);
            foreach (var take in _takes)
            {
                Kit.Icon(ui, take.Item, new UiRect(x, y + 1 * s, 28 * s, 26 * s));
                float took = _paint.Fitted(take.Figure, x + 35 * s, y, 50 * s, 29 * s, _paint.Bright, 12.5f);
                _paint.Fitted(take.Text, x + 42 * s + took, y, width - 42 * s - took, 29 * s, _paint.Main, 12.5f);
                y += 29 * s;
            }

            Heading("Also made here, a day", _also.Count);
            foreach (var other in _also)
            {
                Kit.Icon(ui, other.Item, new UiRect(x, y + 1 * s, 28 * s, 24 * s));
                float took = _paint.Right(other.Figure, x + width, y, 27 * s, _paint.Bright, 12.5f);
                _paint.Fitted(other.Text, x + 35 * s, y, width - took - 42 * s, 27 * s, _paint.Main, 12.5f);
                y += 27 * s;
            }

            Heading("Used by", _users.Count);
            for (int i = 0; i < _users.Count; i++)
            {
                var user = _users[i];
                var line = new UiRect(x, y, width, 23 * s);
                var (hovered, clicked) = _paint.Click(UserId + (ulong)i, line);
                if (hovered) ui.Fill(line, _paint.Rim with { W = .09f }, 3);
                float arrow = x + width - 8 * s;
                float took = _paint.Right(user.Figure, arrow - 7 * s, y, line.Height, _paint.Bright, 12.5f);
                _paint.Fitted(user.Text, x + 5 * s, y, width - took - 34 * s, line.Height, _paint.Main, 12.5f);
                _paint.Chevron(arrow, y + line.Height / 2, false, hovered ? _paint.Bright : ui.Tokens.Brass);
                if (clicked) screen.Node = user.Node;
                y += 23 * s;
            }
            _sideHeight = y - start + 8 * s;
        }
        finally { Kit.EndScroll(ui, id, area, _sideHeight); }

        void Heading(string text, int count)
        {
            if (count == 0) return;
            _paint.Text(text, x, y + 9 * s, 17 * s, _paint.Head);
            _paint.Divider(x, y + 29 * s, width);
            y += 33 * s;
        }
    }
}
