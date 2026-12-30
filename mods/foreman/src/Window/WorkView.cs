using System.Numerics;
using Foreman.Core;
using Meitou.Data.Ui;
using Meitou.Modding;

namespace Foreman.Window;

/// <summary>The grid: workers down the side, grouped by squad, job types across the top.</summary>
sealed class WorkView(ClientModel model, Board board, Paint paint)
{
    const string List = "grid";
    const float Names = 180, Cell = 48, Walls = Names + Cell * 12, Doing = Walls + 32 + 6, SquadRow = 28, Hint = 28;

    public void Draw(UiRect area)
    {
        var ui = paint.Ui;
        float s = paint.S;
        for (int c = 0; c < Priority.Columns; c++)
        {
            var head = new UiRect(area.X + (4 + Names + c * Cell) * s, area.Y, (Cell - 4) * s, 20 * s);
            paint.Centred(Words.Columns[c], head, paint.Head, 11);
            paint.Tip(head, Words.ColumnTips[c]);
        }
        var walls = new UiRect(area.X + (4 + Walls) * s, area.Y, 28 * s, 20 * s);
        paint.Centred("Out", walls, paint.Head, 11);
        paint.Tip(walls, "May leave the walls.\nTicked: goes outside for mines, stations, storages, gear and bodies.\nUnticked: stays inside. Your own orders are not touched.");
        paint.Text("Worker", area.X + 50 * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("Doing", area.X + (4 + Doing) * s, area.Y, 20 * s, paint.Head, 11);

        var list = new UiRect(area.X, area.Y + 22 * s, area.Width, area.Height - 22 * s);
        var lines = board.Lines;
        float height = 8 + (board.AnyTicked ? 0 : Hint);
        for (int i = 0; i < lines.Count; i++) height += lines[i].Kind == LineKind.Squad ? SquadRow : Paint.Row;

        float y = paint.BeginList(List, list, height * s);
        try
        {
            float x = list.X + 4 * s;
            if (!board.AnyTicked)
            {
                paint.Text(model.Squads.Count == 0 ? "You control no squad." : "None of your squads is managed yet. Tick one to let Straw Boss hand out its jobs.",
                    x + 4 * s, y, 24 * s, paint.Bright, 13);
                y += Hint * s;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                float tall = (line.Kind == LineKind.Squad ? SquadRow : Paint.Row) * s;
                if (Paint.Visible(list, y, tall))
                {
                    if (line.Kind == LineKind.Squad) Squad(line.Squad!, x, y, list.Width - 18 * s);
                    else if (line.Kind == LineKind.Person) Person(line.Face!, x, y, area);
                    else paint.Text(line.Text, x + 24 * s, y, tall, paint.Dim, 11);
                }
                y += tall;
            }
        }
        finally { paint.EndList(List, list, height * s); }
    }

    void Squad(Block squad, float x, float y, float width)
    {
        var ui = paint.Ui;
        float s = paint.S;
        ui.Rule(x, y + 1 * s, width, true);
        // A squad run by the AI cannot be ticked; one that was ticked before can still be let go.
        if (squad.Managed || !squad.Autonomous)
        {
            if (ui.Tick(squad.TickId, paint.At(x, y, 2, 5, 18, 18), squad.Managed,
                    squad.Managed ? "Untick: everyone in this squad gets their own jobs back" : "Tick: Straw Boss gives this squad its jobs. Their own are kept for later."))
                model.Send(new ManageSquad(squad.Id, !squad.Managed) { Tick = model.Tick });
        }
        paint.Text(paint.Fit(ref squad.FitName, squad.Name, 200 * s, 13), x + 26 * s, y + 2 * s, 26 * s, paint.Bright, 13);
        float after = x + 236 * s;
        if (squad.Autonomous) paint.Text("Run by Squad Autonomy, so Straw Boss leaves it alone", after, y + 2 * s, 26 * s, paint.Dim, 11);
        else
        {
            paint.Text(squad.Count, after, y + 2 * s, 26 * s, paint.Dim, 11);
            if (!squad.Managed) paint.Text("Not managed: tick to start", after + 80 * s, y + 2 * s, 26 * s, paint.Dim, 11);
        }
    }

    void Person(Face who, float x, float y, UiRect area)
    {
        var ui = paint.Ui;
        float s = paint.S;
        if (ui.Tick(who.TickId, paint.At(x, y, 22, 5, 16, 16), !who.Excluded,
                who.Excluded ? "Tick: Straw Boss gives them jobs again" : "Untick: leave this one out. They get their own jobs back."))
            model.Send(new ExcludePeople(who.Just, !who.Excluded) { Tick = model.Tick });
        bool dim = who.Excluded || who.Away;
        paint.Text(paint.Fit(ref who.FitName, who.Name, (Names - 48) * s), x + 46 * s, y, 26 * s, dim ? paint.Dim : paint.Main);

        bool filled = who.Priorities.Length == Priority.Columns;
        for (int c = 0; c < Priority.Columns; c++)
        {
            var cell = paint.At(area.X + (4 + Names + c * Cell) * s, y, 0, 2, Cell - 4, 22);
            byte value = filled ? who.Priorities[c] : (byte)0;
            // Empty is still a box to click.
            if (value == 0 && !who.Excluded) ui.Well(cell, 3 * s);
            var click = ui.ImageButton(who.Cells[c], cell, "cell.png", tint: Fill(value, who.Excluded), tooltip: who.Tips[c]);
            paint.Centred(Words.Numbers[Math.Min(value, Priority.Last)], cell, Ink(value, who.Excluded), 13);
            // A dot in the corner: set by hand, so Optimize leaves it.
            if ((who.Kept & 1 << c) != 0 && !who.Excluded) ui.Fill(paint.At(cell.X, cell.Y, Cell - 11, 3, 4, 4), Ink(value, false), 2 * s);
            if (click == MeitouClick.None || who.Excluded || !filled) continue;

            byte next = Priority.Step(who.Wanted[c].From(value), click == MeitouClick.Right);
            who.Wanted[c].Ask(next);
            model.Send(new SetPriority(who.Just, (Category)c, next) { Tick = model.Tick });
        }

        if (!who.Excluded && ui.Tick(who.WallsId, paint.At(area.X + (4 + Walls) * s, y, 6, 5, 16, 16), who.Leaves,
                who.Leaves ? "May leave the walls. Untick to keep them inside." : "Stays inside the walls. Tick to let them work outside."))
        {
            bool leave = !who.WantedLeaves.From(who.Leaves);
            who.WantedLeaves.Ask(leave);
            model.Send(new SetWalls(who.Just, leave) { Tick = model.Tick });
        }

        var doing = new UiRect(area.X + (4 + Doing) * s, y, area.Width - (Doing + 4 + 16) * s, 26 * s);
        paint.Text(paint.Fit(ref who.FitDoing, who.Doing, doing.Width, 11), doing.X, y, doing.Height, who.Note.Length > 0 && !who.Excluded ? paint.Bright : paint.Dim, 11);
        paint.Tip(doing, who.DoingTip);
    }

    /// <summary>The more important, the lighter the cell.</summary>
    Vector4 Fill(byte value, bool off)
    {
        var colour = value == 0 ? paint.Ui.Tokens.WellFill : paint.Head;
        // Left out: hardly a cell at all.
        colour.W = off ? 0.03f : value switch { 0 => 0f, 1 => 0.9f, 2 => 0.45f, 3 => 0.24f, _ => 0.12f };
        return colour;
    }

    Vector4 Ink(byte value, bool off) => off ? paint.Ui.Tokens.Greyed : value == 1 ? paint.Ui.Tokens.Secondary : value == 4 ? paint.Main : paint.Bright;
}
