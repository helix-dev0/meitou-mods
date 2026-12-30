using Meitou.Data.Ui;
using Meitou.Modding;

namespace BountyBoard;

/// <summary>
/// The Bounty Board window, a Meitou panel (movable, closed by Esc), in the player's theme and scale. Sizes are logical, times the scale.
/// </summary>
sealed class BountyWindow(ModContext context, Board board)
{
    public const string Id = "board";
    const float Width = 800, Height = 500, Pad = 10, RowHeight = 24, Gap = 3, Line = 15, Font = 12;
    static readonly string[] Heads = ["Target", "Reward", "Paid by", "Where", "Status", "Pin"];
    static readonly float[] Widths = [150, 66, 170, 270, 60, 26];

    string? _open;
    (string Key, string Poster, string? HandIn, int Width, float Scale) _wrappedFor;
    readonly List<string> _wrapped = [], _handIn = [];

    public static MeitouPanelOptions Options => new("Bounty Board", Width, Height);

    public void Toggle()
    {
        if (context.Interface.IsWindowOpen(Id)) context.Interface.CloseWindow(Id);
        else context.Interface.OpenWindow(Id);
    }

    public void Draw(MeitouHudContext ctx, IMeitouCanvas ui, UiRect body)
    {
        float s = ui.Scale, left = body.X + Pad * s, width = body.Width - Pad * 2 * s, y = body.Y + 8 * s;
        var rows = board.Rows(ctx.Snapshot);
        if (rows.Count == 0)
        {
            ui.Text("No bounties yet. Right click a wanted poster, or get close enough to see someone with a price on their head.", left, y, Font);
            return;
        }

        float x = left + 6 * s;
        bool flags = false;
        for (int i = 0; i < rows.Count && !flags; i++) flags = rows[i].At is not null;
        for (int i = 0; i < Heads.Length - (flags ? 0 : 1); i++)   // no "Pin" over an empty column
        {
            ui.Text(Heads[i], x, y, 10, ui.Tokens.GreyedBright, true);
            x += Widths[i] * s;
        }
        y += 18 * s;

        var open = rows.FirstOrDefault(r => r.Line.Key == _open);
        float bottom = body.Y + body.Height - Pad * s, handIn = 0, pane = 0;
        if (open is not null)
        {
            Wrap(ui, open, width - 24 * s);
            handIn = _handIn.Count == 0 ? 0 : (_handIn.Count * Line + 6) * s;
            // As tall as what it holds, leaving the list two rows.
            pane = Math.Min(((_wrapped.Count + 1) * Line + 12) * s, bottom - handIn - y - (6 + 2 * (RowHeight + Gap)) * s);
        }
        float textTop = bottom - handIn - pane;
        var list = new UiRect(left, y, width, (open is null ? bottom - 18 * s : textTop - 6 * s) - y);
        float offset = ui.BeginScrollWell("list", list, rows.Count * (RowHeight + Gap) * s + 4 * s);
        for (int i = 0; i < rows.Count; i++)
            Draw(ctx, ui, rows[i], new UiRect(left + 2 * s, list.Y + 2 * s + i * (RowHeight + Gap) * s - offset, width - 4 * s, RowHeight * s));
        ui.EndScrollWell();

        if (open is null) ui.Text("Click a row for details. Tick Pin for a map flag where your clan last saw them.", left, bottom - 13 * s, 11, ui.Tokens.GreyedBright);
        else
        {
            DrawPane(ui, open, new UiRect(left, textTop, width, pane));
            // Under the pane, apart from the poster's own words: where to take them.
            float at = textTop + pane + 6 * s;
            foreach (string line in _handIn)
            {
                ui.Text(line, left + 10 * s, at, Font);
                at += Line * s;
            }
        }
    }

    void Draw(MeitouHudContext ctx, IMeitouCanvas ui, Row row, UiRect at)
    {
        float s = ui.Scale, x = at.X + 4 * s, y = at.Y + (at.Height - Font * s) / 2 - 1 * s;
        string key = row.Line.Key;
        float text = (Widths[0] + Widths[1] + Widths[2] + Widths[3] + Widths[4]) * s;
        if (ui.Button("row-" + key, at with { Width = text }, "", _open == key)) _open = _open == key ? null : key;

        var cells = new[] { row.Target.Name, row.Reward, row.Payers, row.Where, row.Status };
        for (int i = 0; i < cells.Length; i++)
        {
            float wide = Widths[i] * s - 8 * s;
            string fit = ui.FitText(cells[i], wide, Font);
            var colour = row.Line.Status != BountyStatus.Wanted ? ui.Tokens.GreyedBright : ui.Tokens.Main;
            ui.Text(fit, x, y, Font, colour);
            if (fit != cells[i]) ui.Tooltip(new UiRect(x, at.Y, wide, at.Height), cells[i]);
            x += Widths[i] * s;
        }

        // Nothing to flag until the clan has seen them: no box rather than one that does nothing.
        if (row.At is not null)
        {
            float box = 16 * s;
            var pin = new UiRect(x + 2 * s, at.Y + (at.Height - box) / 2, box, box);
            if (ui.Tick("pin-" + key, pin, row.Line.Pin, "Flag on the map"))
                Send(ctx, key, row.Line.Pin ? BountyChange.PinOff : BountyChange.PinOn);
        }
        float cross = 20 * s;
        if (ui.Button("remove-" + key, new UiRect(at.X + at.Width - cross - 2 * s, at.Y + (at.Height - cross) / 2, cross, cross), "x",
                tooltip: "Remove from the board"))
            Send(ctx, key, BountyChange.Remove);
    }

    void Send(MeitouHudContext ctx, string key, BountyChange change) => ctx.Enqueue(new BountyEditCommand(key, change) { Tick = context.Tick });

    /// <summary>The poster's text, or the name alone for someone no poster was read for.</summary>
    void DrawPane(IMeitouCanvas ui, Row row, UiRect area)
    {
        float s = ui.Scale;
        float offset = ui.BeginScrollWell("poster", area, (_wrapped.Count + 1) * Line * s + 12 * s);
        float y = area.Y + 6 * s - offset;
        string title = row.Line.Poster.Length > 0 ? "WANTED: " + row.Target.Poster : row.Target.Name;
        ui.Text(title, area.X + 10 * s, y, Font, ui.Tokens.GreyedBright, true);
        foreach (string line in _wrapped) ui.Text(line, area.X + 10 * s, y += Line * s, Font);
        ui.EndScrollWell();
    }

    /// <summary>The open row's poster text and hand-in words broken into lines that fit, remade only when they or the size change.</summary>
    void Wrap(IMeitouCanvas ui, Row row, float width)
    {
        var wrapFor = (row.Line.Key, row.Line.Poster, row.HandIn, (int)width, ui.Scale);
        if (wrapFor == _wrappedFor) return;

        _wrappedFor = wrapFor;
        Wrap(ui, row.Target.PosterText, width, _wrapped);
        Wrap(ui, row.HandIn ?? "", width, _handIn);
    }

    /// <summary>Paragraphs broken into lines that fit; runs of blank lines become one.</summary>
    static void Wrap(IMeitouCanvas ui, string text, float width, List<string> into)
    {
        into.Clear();
        foreach (string paragraph in text.Split('\n'))
        {
            string line = "";
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length == 0 || ui.MeasureText(longer, Font) <= width) line = longer;
                else
                {
                    into.Add(line);
                    line = word;
                }
            }
            if (line.Length > 0 || into.Count > 0 && into[^1].Length > 0) into.Add(line);
        }
    }
}
