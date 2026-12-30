using Meitou.Data.Ui;
using Meitou.Modding;

namespace Party;

/// <summary>Rows drawn below each other on Meitou's canvas, as tall as they need, scrolling past a limit. Heights and indents are logical, times the scale.</summary>
sealed class Column
{
    const float Gap = 4;

    float _y;
    UiRect _list;

    /// <summary>The rows' whole height, as drawn last.</summary>
    public float Height { get; private set; }

    /// <summary>Draws <paramref name="rows"/> from the top of <paramref name="area"/>, at most <paramref name="most"/> tall.</summary>
    public void Draw(IMeitouCanvas ui, UiRect area, float most, Action rows)
    {
        float s = ui.Scale, top = area.Y;
        bool scrolls = Height > most;
        if (scrolls) top -= ui.BeginScrollWell("list", area with { Height = most * s }, Height * s);
        _list = scrolls ? area with { X = area.X + 4 * s, Width = area.Width - 18 * s } : area;
        _y = top;
        rows();
        Height = (_y - top) / s;
        if (!scrolls) return;

        ui.EndScrollWell();
        Hud.ScrollBar(ui, "list", area with { Height = most * s }, Height * s);
    }

    public UiRect Row(IMeitouCanvas ui, float height, float indent = 0)
    {
        float s = ui.Scale;
        var row = new UiRect(_list.X + indent * s, _y, _list.Width - indent * s, height * s);
        Skip(ui, height + Gap);
        return row;
    }

    public void Skip(IMeitouCanvas ui, float height) => _y += height * ui.Scale;

    public void Note(IMeitouCanvas ui, string text) => ui.KeyValue(Row(ui, 18, 2), text, "");

    /// <summary>What is left of a row past its first <paramref name="left"/>.</summary>
    public static UiRect After(IMeitouCanvas ui, UiRect row, float left) => row with { X = row.X + left * ui.Scale, Width = row.Width - left * ui.Scale };
}
