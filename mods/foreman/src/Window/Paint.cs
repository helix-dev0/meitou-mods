using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Localisation;
using Meitou.Modding;

namespace Foreman.Window;

/// <summary>A text cut to a width, kept until the text, the width or the player's font changes.</summary>
struct Fitted
{
    public string? Source, Shown;
    public float Width;
    public int Font;
}

/// <summary>What the views draw with: the canvas of this frame, text at a place, and the scrolling list. Lengths are logical, times the scale.</summary>
sealed class Paint(ModContext context)
{
    public const float Row = 26;

    float _metric;
    int _font;

    public ModContext Context => context;

    readonly Dictionary<string, string> _items = [];

    /// <summary>An item record's name as this player's game shows it.</summary>
    public string ItemName(string record)
    {
        if (_items.TryGetValue(record, out var name)) return name;
        return _items[record] = context.Data.Find(record)?.Name?.Trim() is { Length: > 0 } found ? ShownText.Record(record, found) : record;
    }
    public IMeitouCanvas Ui { get; private set; } = null!;
    public float S { get; private set; }

    public Vector4 Main => Ui.Tokens.Main;
    public Vector4 Bright => Ui.Tokens.PaperLight;
    public Vector4 Dim => Ui.Tokens.GreyedBright;
    public Vector4 Head => Ui.Tokens.BrassLight;
    /// <summary>What holds someone up.</summary>
    public Vector4 Warn => Ui.Tokens.BadBright;
    /// <summary>Behind a squad's header, behind the line under the pointer, and a thin line between columns.</summary>
    public Vector4 Header => Ui.Tokens.SelectedFill with { W = 0.6f };
    public Vector4 Band => Ui.Tokens.BrassLight with { W = 0.08f };
    public Vector4 Edge => Ui.Tokens.PlateRim;

    /// <summary>The pointer in screen pixels, as of this frame (<see cref="ModFrame.Pointer"/>).</summary>
    public Vector2 Pointer;
    /// <summary>Changes when text measures differently: the player's font or scale.</summary>
    public int Font => _font;

    public void Begin(IMeitouCanvas ui)
    {
        (Ui, S) = (ui, ui.Scale);
        float metric = ui.MeasureText("Mg 0123456789", 12);
        if (metric != _metric) (_metric, _font) = (metric, _font + 1);
    }

    /// <summary>A rectangle given in logical units from a corner in pixels.</summary>
    public UiRect At(float x, float y, float dx, float dy, float width, float height) => new(x + dx * S, y + dy * S, width * S, height * S);

    /// <summary>Text from <paramref name="x"/> on, in the middle of the line that starts at <paramref name="y"/>.</summary>
    public void Text(string text, float x, float y, float height, Vector4 colour, float size = 12)
    {
        if (text.Length == 0) return;
        // Meitou centres a line's value by the font's own height, which mods are not told; with no label it is just the text.
        float width = Ui.MeasureText(text, size);
        Ui.KeyValue(new UiRect(x, y, width, height), "", text, colour, size);
    }

    public void Centred(string text, UiRect rect, Vector4 colour, float size = 12) =>
        Text(text, MathF.Round(rect.X + (rect.Width - Ui.MeasureText(text, size)) / 2), rect.Y, rect.Height, colour, size);

    public string Fit(ref Fitted kept, string text, float width, float size = 12)
    {
        if (!string.Equals(kept.Source, text) || kept.Width != width || kept.Font != _font)
            kept = new Fitted { Source = text, Width = width, Font = _font, Shown = Ui.FitText(text, width, size) };
        return kept.Shown!;
    }

    public void Tip(UiRect rect, string text) => Ui.Tooltip(rect, text);

    /// <summary>"&lt; label &gt;": -1 or 1 on an arrow, else 0.</summary>
    public int Stepper(string lessId, string moreId, UiRect rect, string label, string tooltip, bool less = true, bool more = true)
    {
        float arrow = 18 * S;
        int step = 0;
        if (Ui.Button(lessId, rect with { Width = arrow }, "<", disabled: !less)) step = -1;
        if (Ui.Button(moreId, rect with { X = rect.X + rect.Width - arrow, Width = arrow }, ">", disabled: !more)) step = 1;
        var middle = rect with { X = rect.X + arrow + 2 * S, Width = rect.Width - 2 * arrow - 4 * S };
        Ui.Well(middle);
        Centred(label, middle, Bright, 11);
        Tip(middle, tooltip);
        return step;
    }

    /// <summary>
    /// Begins a list that scrolls and answers where its first line goes. Always with <see cref="EndList"/> in a finally: the canvas clips until then.
    /// </summary>
    public float BeginList(string id, UiRect rect, float content) => rect.Y + 4 * S - Ui.BeginScrollWell(id, rect, content);

    public void EndList(string id, UiRect rect, float content)
    {
        Ui.EndScrollWell();
        Kit.Scrollbar(context, Ui, id, rect, content);
    }

    /// <summary>Whether any of a line shows in the list.</summary>
    public static bool Visible(UiRect list, float y, float height) => y + height > list.Y && y < list.Y + list.Height;
}
