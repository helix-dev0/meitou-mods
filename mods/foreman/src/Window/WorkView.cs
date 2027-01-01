using System.Numerics;
using Foreman.Core;
using Meitou.Data.Ui;
using Meitou.Modding;

namespace Foreman.Window;

/// <summary>
/// The grid: workers down the side, grouped by squad, job types across the top. The columns of the base's work stand together; a gap and a thin line set
/// off the rest: Out, and any column after Clean up.
/// </summary>
sealed class WorkView(ClientModel model, Board board, Paint paint)
{
    const string List = "grid";
    const float Names = 180, Cell = 46, Gap = 12, Walls = 32, DoingLeast = 140, SquadRow = 28, Hint = 28;
    /// <summary>The columns left of the line.</summary>
    const int Work = (int)Category.CleanUp + 1;

    // Where the columns stand, in logical units from the grid's left; made again only when the text or the window's width changes.
    readonly float[] _at = new float[Priority.Columns], _wide = new float[Priority.Columns];
    readonly Fitted[] _heads = new Fitted[Priority.Columns];
    float _walls, _line, _headSize, _laid;
    int _font;
    // Of this frame: the column of the cell under the pointer, Priority.Columns for an Out tick, else -1.
    int _over;

    public void Draw(UiRect area)
    {
        var ui = paint.Ui;
        float s = paint.S;
        Lay(area.Width / s);
        _over = -1;

        var list = new UiRect(area.X, area.Y + 22 * s, area.Width, area.Height - 22 * s);
        var lines = board.Lines;
        float height = 8 + (board.AnyTicked ? 0 : Hint);
        for (int i = 0; i < lines.Count; i++) height += Height(lines[i]);

        float y = paint.BeginList(List, list, height * s);
        try
        {
            float x = list.X + 4 * s, width = list.Width - 18 * s;
            if (!board.AnyTicked)
            {
                paint.Text(model.Squads.Count == 0 ? "You control no squad." : "None of your squads is managed yet. Tick one to let Taskmaster hand out its jobs.",
                    x + 4 * s, y, 24 * s, paint.Bright, 13);
                y += Hint * s;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                float tall = Height(line) * s;
                if (tall > 0 && Paint.Visible(list, y, tall))
                {
                    if (line.Kind == LineKind.Squad) Squad(line.Squad!, x, y, width, list);
                    else
                    {
                        Under(list, x, y, width, tall);
                        if (line.Kind == LineKind.Person) Person(line.Face!, x, y, area, list);
                        else paint.Text(line.Text, x + 46 * s, y, tall, paint.Dim, 11);
                    }
                }
                else if (line.Kind == LineKind.Squad && tall > SquadRow * s) Members(line.Squad!, x, y + SquadRow * s, width, list);
                y += tall;
            }
        }
        finally { paint.EndList(List, list, height * s); }

        // After the list, which finds what the pointer is on.
        Heads(area);
    }

    /// <summary>How tall a line is, logical. A squad without rows of its own carries its members' names with it while open.</summary>
    static float Height(Line line) => line.Kind switch
    {
        LineKind.Squad => SquadRow + (line.Squad!.Open && !line.Squad.Listed ? line.Squad.All.Count * Paint.Row : 0),
        LineKind.Person => line.Squad!.Open ? Paint.Row : 0,
        _ => Paint.Row,
    };

    void Lay(float width)
    {
        if (paint.Font == _font && width == _laid) return;

        (_font, _laid) = (paint.Font, width);
        float room = width - 4 - Names - Gap - Walls - 6 - DoingLeast - 16;
        // Each column as wide as its word needs; a step smaller, and at the last cut short, should the player's font want more than there is.
        float sum = Measure(_headSize = 11);
        if (sum > room) sum = Measure(_headSize = 10);
        float squeeze = MathF.Min(1, room / sum), x = Names;
        for (int c = 0; c < Priority.Columns; c++)
        {
            if (c == Work) x += Gap;
            _at[c] = x;
            x += _wide[c] *= squeeze;
        }
        if (Priority.Columns <= Work) x += Gap;
        _walls = x;
        _line = _at[Work - 1] + _wide[Work - 1] + Gap / 2;
    }

    float Measure(float size)
    {
        float sum = 0;
        for (int c = 0; c < Priority.Columns; c++)
            sum += _wide[c] = MathF.Max(Cell, MathF.Ceiling(paint.Ui.MeasureText(Words.Columns[c], size) / paint.S) + 8);
        return sum;
    }

    void Heads(UiRect area)
    {
        float s = paint.S;
        for (int c = 0; c < Priority.Columns; c++)
        {
            var head = new UiRect(area.X + (4 + _at[c]) * s, area.Y, (_wide[c] - 4) * s, 20 * s);
            paint.Centred(paint.Fit(ref _heads[c], Words.Columns[c], head.Width, _headSize), head, _over == c ? paint.Bright : paint.Head, _headSize);
            paint.Tip(head, Words.ColumnTips[c]);
        }
        var walls = new UiRect(area.X + (4 + _walls) * s, area.Y, 28 * s, 20 * s);
        paint.Centred("Out", walls, _over == Priority.Columns ? paint.Bright : paint.Head, 11);
        paint.Tip(walls, "May leave the walls.\nTicked: goes outside for mines, stations, storages, gear and bodies.\nUnticked: stays inside. Your own orders are not touched.");
        paint.Text("Worker", area.X + 50 * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("Doing", area.X + (4 + _walls + Walls + 6) * s, area.Y, 20 * s, paint.Head, 11);
        Split(area.X, area.Y, 22 * s);
    }

    /// <summary>A piece of the thin line between the work columns and the rest.</summary>
    void Split(float left, float y, float height) =>
        paint.Ui.Fill(new UiRect(MathF.Round(left + (4 + _line) * paint.S), y, MathF.Max(1, MathF.Round(paint.S)), height), paint.Edge);

    /// <summary>The faint band behind the line the pointer is on.</summary>
    void Under(UiRect list, float x, float y, float width, float height)
    {
        var at = paint.Pointer;
        if (list.Contains(at.X, at.Y) && at.Y >= y && at.Y < y + height) paint.Ui.Fill(new UiRect(x, y, width, height), paint.Band, 3);
    }

    bool Points(UiRect list, UiRect rect) => list.Contains(paint.Pointer.X, paint.Pointer.Y) && rect.Contains(paint.Pointer.X, paint.Pointer.Y);

    void Squad(Block squad, float x, float y, float width, UiRect list)
    {
        var ui = paint.Ui;
        float s = paint.S;
        ui.Fill(new UiRect(x, y + 1 * s, width, 26 * s), paint.Header, 4);
        var fold = paint.At(x, y, 0, 1, 20, 26);
        if (ui.ImageButton(squad.FoldId, fold, "cell.png", tint: default(Vector4), tooltip: squad.Open ? "Fold away" : "Show who is in it") != MeitouClick.None)
            squad.Opened = !squad.Open;
        paint.Centred(squad.Open ? "v" : ">", fold, paint.Bright, 13);
        // A squad run by the AI cannot be ticked; one that was ticked before can still be let go.
        if (squad.Managed || !squad.Autonomous)
        {
            if (ui.Tick(squad.TickId, paint.At(x, y, 22, 5, 18, 18), squad.Managed,
                    squad.Managed ? "Untick: everyone in this squad gets their own jobs back" : "Tick: Taskmaster gives this squad its jobs. Their own are kept for later."))
                model.Send(new ManageSquad(squad.Id, !squad.Managed) { Tick = model.Tick });
        }
        paint.Text(paint.Fit(ref squad.FitName, squad.Name, 200 * s, 13), x + 46 * s, y + 1 * s, 26 * s, paint.Bright, 13);
        float after = x + 256 * s;
        if (squad.Autonomous) paint.Text("Run by Squad Autonomy, so Taskmaster leaves it alone", after, y + 1 * s, 26 * s, paint.Dim, 11);
        else
        {
            paint.Text(squad.Count, after, y + 1 * s, 26 * s, paint.Dim, 11);
            if (!squad.Managed) paint.Text("Not managed: tick to start", after + 80 * s, y + 1 * s, 26 * s, paint.Dim, 11);
        }
        if (squad.Open && !squad.Listed) Members(squad, x, y + SquadRow * s, width, list);
    }

    /// <summary>Who is in a squad that has no rows of its own: names only.</summary>
    void Members(Block squad, float x, float y, float width, UiRect list)
    {
        float s = paint.S, tall = Paint.Row * s;
        for (int i = 0; i < squad.All.Count; i++, y += tall)
        {
            if (!Paint.Visible(list, y, tall)) continue;

            var who = board.FaceOf(squad.All[i]);
            Under(list, x, y, width, tall);
            paint.Text(paint.Fit(ref who.FitName, model.Character(who.Id)?.Name ?? who.Name, (Names - 48) * s), x + 46 * s, y, 26 * s, paint.Dim);
        }
    }

    void Person(Face who, float x, float y, UiRect area, UiRect list)
    {
        var ui = paint.Ui;
        float s = paint.S;
        Split(area.X, y, Paint.Row * s);
        if (ui.Tick(who.TickId, paint.At(x, y, 22, 5, 16, 16), !who.Excluded,
                who.Excluded ? "Tick: Taskmaster gives them jobs again" : "Untick: leave this one out. They get their own jobs back."))
            model.Send(new ExcludePeople(who.Just, !who.Excluded) { Tick = model.Tick });
        bool dim = who.Excluded || who.Away;
        paint.Text(paint.Fit(ref who.FitName, who.Name, (Names - 48) * s), x + 46 * s, y, 26 * s, dim ? paint.Dim : paint.Main);

        // Someone left out has no numbers and no cells.
        if (!who.Excluded)
        {
            bool filled = who.Priorities.Length == Priority.Columns;
            for (int c = 0; c < Priority.Columns; c++)
            {
                var cell = new UiRect(area.X + (4 + _at[c]) * s, y + 2 * s, (_wide[c] - 4) * s, 22 * s);
                byte value = filled ? who.Priorities[c] : (byte)0;
                var click = ui.ImageButton(who.Cells[c], cell, "cell.png", tint: Fill(value), tooltip: who.Tips[c]);
                if (value == Priority.Off) Dot(cell);
                else paint.Centred(Words.Numbers[Math.Min(value, Priority.Last)], cell, Ink(value, (Category)c), 13);
                // A dot at the number's upper right: set by hand, so Optimize leaves it. Close to the middle, for most cells have no box to be the corner of.
                if ((who.Kept & 1 << c) != 0) ui.Fill(new UiRect(cell.X + cell.Width / 2 + 7 * s, cell.Y + 4 * s, 4 * s, 4 * s), paint.Head, 2);
                if (Points(list, cell))
                {
                    _over = c;
                    ui.Fill(cell, default, 4, paint.Bright, 1);
                }
                if (click == MeitouClick.None || !filled) continue;

                byte next = Priority.Step(who.Wanted[c].From(value), click == MeitouClick.Right);
                who.Wanted[c].Ask(next);
                model.Send(new SetPriority(who.Just, (Category)c, next) { Tick = model.Tick });
            }

            var walls = paint.At(area.X + (4 + _walls) * s, y, 6, 5, 16, 16);
            if (Points(list, walls)) _over = Priority.Columns;
            if (ui.Tick(who.WallsId, walls, who.Leaves,
                    who.Leaves ? "May leave the walls. Untick to keep them inside." : "Stays inside the walls. Tick to let them work outside."))
            {
                bool leave = !who.WantedLeaves.From(who.Leaves);
                who.WantedLeaves.Ask(leave);
                model.Send(new SetWalls(who.Just, leave) { Tick = model.Tick });
            }
        }

        float from = _walls + Walls + 6;
        var doing = new UiRect(area.X + (4 + from) * s, y, area.Width - (from + 4 + 16) * s, 26 * s);
        paint.Text(paint.Fit(ref who.FitDoing, who.Doing, doing.Width, 11), doing.X, y, doing.Height, dim ? paint.Dim : who.Held ? paint.Warn : paint.Main, 11);
        paint.Tip(doing, who.DoingTip);
    }

    /// <summary>An empty cell: no box, a faint dot.</summary>
    void Dot(UiRect cell)
    {
        float size = MathF.Round(4 * paint.S);
        paint.Ui.Fill(new UiRect(MathF.Round(cell.X + (cell.Width - size) / 2), MathF.Round(cell.Y + (cell.Height - size) / 2), size, size),
            paint.Dim with { W = 0.35f }, 2);
    }

    /// <summary>Only 1 and 2 have a box; the more important, the lighter.</summary>
    Vector4 Fill(byte value) => paint.Head with { W = value switch { 1 => 0.9f, 2 => 0.45f, _ => 0f } };

    /// <summary>A 4 is the faintest, but not under Guard, where it is a choice and not what everyone starts with.</summary>
    Vector4 Ink(byte value, Category column) => value switch
    {
        1 => paint.Ui.Tokens.Secondary,
        2 => paint.Bright,
        4 when column != Category.Guard => paint.Dim with { W = 0.55f },
        _ => paint.Dim,
    };
}
