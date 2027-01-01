using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Modding;

namespace Stockroom.Window;

/// <summary>
/// What the pages draw with: this frame's canvas, the colours of the player's skin, text placed and cut to fit, and clicks. Lengths are in logical
/// units times <see cref="S"/>.
/// </summary>
sealed class Paint
{
    readonly Dictionary<(string Text, int Width, float Size, bool Upper), string> _cut = [];
    float _metric;

    public IMeitouCanvas Ui { get; private set; } = null!;
    public float S { get; private set; }
    /// <summary>Under the open cog menu nothing takes the pointer.</summary>
    public UiRect Blocked;
    public Vector2 Pointer;

    public Vector4 Main => Ui.Tokens.Main;
    public Vector4 Bright => Ui.Tokens.PaperLight;
    public Vector4 Big => Ui.Tokens.SelectedInk;
    public Vector4 Dim => Ui.Tokens.GreyedBright;
    public Vector4 Faint => Ui.Tokens.GreyedBright with { W = .72f };
    public Vector4 Head => Ui.Tokens.BrassLight;
    public Vector4 Bad => Ui.Tokens.BadBright;
    public Vector4 Good => Ui.Tokens.Good;
    public Vector4 Amber => new(.784f, .565f, .180f, 1);
    public Vector4 Soft => Ui.Tokens.WellBorder;
    public Vector4 Rim => Ui.Tokens.PlateRim;
    public Vector4 Track => new(.169f, .145f, .129f, 1);
    public Vector4 Filled => new(.553f, .518f, .400f, 1);

    public void Begin(IMeitouCanvas ui)
    {
        (Ui, S, Blocked) = (ui, ui.Scale, default);
        // Text measures differently with another scale, font or font size.
        float metric = ui.MeasureText("Mg 0123456789", 12);
        if (metric != _metric || _cut.Count > 4000) _cut.Clear();
        _metric = metric;
    }

    public float Width(string text, float size = 12, bool upper = false) => Ui.MeasureText(text, size, upper);

    public string Cut(string text, float width, float size = 12, bool upper = false)
    {
        var key = (text, (int)width, size, upper);
        if (!_cut.TryGetValue(key, out var cut)) _cut[key] = cut = Ui.FitText(text, width, size, upper);
        return cut;
    }

    /// <summary>Text from <paramref name="x"/> in the middle of the line at <paramref name="y"/> of <paramref name="height"/> pixels.</summary>
    public void Text(string text, float x, float y, float height, Vector4 colour, float size = 12)
    {
        if (text.Length == 0) return;
        // A key-value row without a key centres by the font's own height, which mods are not told.
        Ui.KeyValue(new UiRect(MathF.Round(x), y, Ui.MeasureText(text, size), height), "", text, colour, size);
    }

    /// <summary>Text cut to <paramref name="width"/>; answers the width it took.</summary>
    public float Fitted(string text, float x, float y, float width, float height, Vector4 colour, float size = 12)
    {
        if (width <= 0) return 0;
        string shown = Cut(text, width, size);
        Text(shown, x, y, height, colour, size);
        return Ui.MeasureText(shown, size);
    }

    public void Centred(string text, float x, float y, float width, float height, Vector4 colour, float size = 12)
    {
        string shown = Cut(text, width, size);
        Text(shown, x + (width - Ui.MeasureText(shown, size)) / 2, y, height, colour, size);
    }

    /// <summary>Text that ends at <paramref name="right"/>.</summary>
    public float Right(string text, float right, float y, float height, Vector4 colour, float size = 12)
    {
        float width = Ui.MeasureText(text, size);
        Text(text, right - width, y, height, colour, size);
        return width;
    }

    bool Under =>
        Blocked.Width > 0 && Pointer.X >= Blocked.X && Pointer.X < Blocked.X + Blocked.Width && Pointer.Y >= Blocked.Y
        && Pointer.Y < Blocked.Y + Blocked.Height;

    public (bool Hovered, bool Clicked) Click(ulong id, UiRect rect) => Under ? default : Kit.Click(Ui, id, rect);

    public void Tip(UiRect rect, string text)
    {
        if (!Under) Ui.Tooltip(rect, text);
    }

    /// <summary>A meter, with the white mark at <paramref name="mark"/> when that is above 0 and below 1.</summary>
    public void Meter(float x, float y, float width, float height, float share, float mark = -1, bool full = false, float alpha = 1)
    {
        var track = new UiRect(x, y, width, height * S);
        Ui.Fill(track, Track with { W = alpha }, 2);
        float filled = width * Math.Clamp(share, 0, 1);
        if (filled >= 1) Ui.Fill(track with { Width = filled }, (full ? Amber : Filled) with { W = alpha }, 2);
        if (mark > 0 && mark < 1) Ui.Fill(new UiRect(x + MathF.Round((width - 2 * S) * mark), y, 2 * S, height * S), Bright with { W = alpha });
    }

    public void Divider(float x, float y, float width) => Ui.Fill(new UiRect(x, y, width, MathF.Max(1, S)), Soft);

    /// <summary>A small arrow, drawn: the game's font has no certain glyph for one. Down when <paramref name="open"/>, else right.</summary>
    public void Chevron(float x, float y, bool open, Vector4 colour)
    {
        if (!Kit.HasLines)
        {
            Text(open ? "v" : ">", x - 3 * S, y - 8 * S, 16 * S, colour, 11);
            return;
        }
        float a = 3 * S, b = 4 * S;
        if (open)
        {
            Kit.Line(Ui, new Vector2(x - b, y - a / 2), new Vector2(x, y + a), 1.6f * S, colour);
            Kit.Line(Ui, new Vector2(x, y + a), new Vector2(x + b, y - a / 2), 1.6f * S, colour);
        }
        else
        {
            Kit.Line(Ui, new Vector2(x - a / 2, y - b), new Vector2(x + a, y), 1.6f * S, colour);
            Kit.Line(Ui, new Vector2(x + a, y), new Vector2(x - a / 2, y + b), 1.6f * S, colour);
        }
    }
}
