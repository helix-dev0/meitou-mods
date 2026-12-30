using System.Numerics;

namespace Atlas;

/// <summary>
/// Draws the structures of one tile of the transparent layer over the map: at level l the whole map is 4096 &lt;&lt; l pixels across, a tile is
/// <see cref="Content"/> of them with a border of <see cref="Gutter"/>, and its texture has a second level of half the size, drawn exactly as level
/// l - 1 would draw the same ground, so that a zoom blends from one to the other. Each kind is filled as one union (pieces of a wall make one band)
/// with a darker rim where the union ends. Straight alpha. No engine types; one thread.
/// </summary>
public sealed class StructureTiles
{
    public const int Content = TileMaker.Content, Gutter = TileMaker.Gutter, Side = TileMaker.Side, HalfSide = TileMaker.HalfSide;
    public const int Narrowest = 4096, Levels = 5;
    const float World = 294912, Half = World / 2;

    /// <summary>A structure fades in as its longer side grows from the first to the second of these many pixels.</summary>
    const float HiddenBelow = 2.5f, FullFrom = 4.5f;

    /// <summary>Extra pixels round the tile, for the rim.</summary>
    const int Margin = 2;

    /// <summary>The spatial index: cells of this many units a side.</summary>
    const float Cell = 2304;
    const int Cells = (int)(World / Cell);

    readonly record struct Ink(Vector3 Fill, float FillAlpha, Vector3 Rim, float RimAlpha);

    static Vector3 Rgb(int r, int g, int b) => new(r, g, b);

    /// <summary>By <see cref="StructureKind"/>: field, ruin, building, wall. Pale blocks with a dark edge, as on a surveyor's sheet.</summary>
    static readonly Ink[] s_inks =
    [
        new(Rgb(184, 178, 120), .28f, Rgb(70, 58, 30), .60f), new(Rgb(178, 160, 130), .45f, Rgb(46, 34, 24), .80f),
        new(Rgb(214, 196, 154), .80f, Rgb(36, 25, 15), .94f), new(Rgb(78, 60, 43), .92f, Rgb(30, 20, 12), .96f),
    ];

    readonly List<Structure>?[] _cells = new List<Structure>?[Cells * Cells];
    readonly HashSet<Structure> _near = [];
    readonly List<(Structure S, float Alpha)>[] _byKind = [[], [], [], []];
    float[] _acc = [], _cover = [], _pixels = [];

    /// <summary>Replaces what is drawn.</summary>
    public void SetStructures(List<Structure> structures)
    {
        Array.Clear(_cells);
        foreach (var s in structures)
        {
            var (x0, y0, x1, y1) = CellsOf(s.Min, s.Max);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    (_cells[y * Cells + x] ??= []).Add(s);
        }
    }

    static (int, int, int, int) CellsOf(Vector2 min, Vector2 max) =>
        (Math.Clamp((int)((min.X + Half) / Cell), 0, Cells - 1), Math.Clamp((int)((min.Y + Half) / Cell), 0, Cells - 1),
            Math.Clamp((int)((max.X + Half) / Cell), 0, Cells - 1), Math.Clamp((int)((max.Y + Half) / Cell), 0, Cells - 1));

    /// <summary>Draws tile (tx, ty) of a level into the two buffers (RGBA, <see cref="Side"/> and <see cref="HalfSide"/> square); false when
    /// there is nothing on it, and then the buffers are not written.</summary>
    public bool Make(int level, int tx, int ty, byte[] top, byte[] half)
    {
        float pixel = World / (Narrowest << level);
        float x = -Half + tx * Content * pixel, z = -Half + ty * Content * pixel;
        bool own = Draw(x, z, pixel, Content, Gutter, top);
        bool under = Draw(x, z, pixel * 2, Content / 2, Gutter / 2, half);
        if (!own && !under) return false;

        if (!own) Array.Clear(top, 0, Side * Side * 4);
        if (!under) Array.Clear(half, 0, HalfSide * HalfSide * 4);
        return true;
    }

    /// <summary>The ground of <paramref name="content"/> pixels from (x, z), each <paramref name="pixel"/> world units, with
    /// <paramref name="gutter"/> more round it.</summary>
    bool Draw(float x, float z, float pixel, int content, int gutter, byte[] rgba)
    {
        int side = content + 2 * gutter, wide = side + 2 * Margin, edge = gutter + Margin;
        var origin = new Vector2(x - edge * pixel, z - edge * pixel);
        var end = origin + new Vector2(wide * pixel);

        _near.Clear();
        foreach (var list in _byKind) list.Clear();
        var (cx0, cy0, cx1, cy1) = CellsOf(origin, end);
        bool any = false;
        for (int cy = cy0; cy <= cy1; cy++)
        {
            for (int cx = cx0; cx <= cx1; cx++)
            {
                if (_cells[cy * Cells + cx] is not { } list) continue;

                foreach (var s in list)
                {
                    if (s.Max.X < origin.X || s.Min.X > end.X || s.Max.Y < origin.Y || s.Min.Y > end.Y || !_near.Add(s)) continue;

                    float alpha = Smooth((s.Size / pixel - HiddenBelow) / (FullFrom - HiddenBelow));
                    if (alpha <= 0) continue;

                    _byKind[(int)s.Kind].Add((s, alpha));
                    any = true;
                }
            }
        }

        if (!any) return false;

        int area = wide * wide;
        TileMaker.Scratch.Fit(ref _acc, (wide + 2) * wide);
        TileMaker.Scratch.Fit(ref _cover, area);
        TileMaker.Scratch.Fit(ref _pixels, area * 4);
        Array.Clear(_pixels, 0, area * 4);
        float scale = 1 / pixel;
        for (int kind = 0; kind < _byKind.Length; kind++)
        {
            if (_byKind[kind].Count == 0) continue;

            Array.Clear(_acc, 0, (wide + 2) * wide);
            foreach (var (s, alpha) in _byKind[kind])
                foreach (var ring in s.Rings)
                {
                    var from = (ring[^1] - origin) * scale;
                    foreach (var p in ring)
                    {
                        var to = (p - origin) * scale;
                        Edge(_acc, wide, from, to, alpha);
                        from = to;
                    }
                }

            for (int y = 0; y < wide; y++)
            {
                float sum = 0;
                for (int i = 0; i < wide; i++)
                {
                    sum += _acc[y * (wide + 2) + i];
                    _cover[y * wide + i] = MathF.Min(1, MathF.Abs(sum));
                }
            }

            Lay(s_inks[kind], wide);
        }

        var bleed = s_inks[(int)StructureKind.Building].Rim;
        for (int y = 0; y < side; y++)
        {
            for (int i = 0; i < side; i++)
            {
                int from = ((y + Margin) * wide + i + Margin) * 4, to = (y * side + i) * 4;
                float a = _pixels[from + 3];
                // Clear pixels carry the ink's colour, so that filtering towards them does not darken or grey the edge.
                var colour = a > 1e-4f ? new Vector3(_pixels[from], _pixels[from + 1], _pixels[from + 2]) / a : bleed;
                rgba[to] = (byte)Math.Clamp(colour.X + .5f, 0, 255);
                rgba[to + 1] = (byte)Math.Clamp(colour.Y + .5f, 0, 255);
                rgba[to + 2] = (byte)Math.Clamp(colour.Z + .5f, 0, 255);
                rgba[to + 3] = (byte)Math.Clamp(a * 255 + .5f, 0, 255);
            }
        }

        return true;
    }

    /// <summary>Composites one kind's coverage over the premultiplied pixels: the part of a pixel's coverage that its neighbours lack is rim.</summary>
    void Lay(in Ink ink, int wide)
    {
        for (int y = 1; y < wide - 1; y++)
        {
            for (int i = 1; i < wide - 1; i++)
            {
                int at = y * wide + i;
                float c = _cover[at];
                if (c <= .002f) continue;

                float inner = MathF.Min(MathF.Min(_cover[at - 1], _cover[at + 1]), MathF.Min(_cover[at - wide], _cover[at + wide]));
                float rim = MathF.Max(0, c - inner), fill = c - rim;
                float a = fill * ink.FillAlpha + rim * ink.RimAlpha;
                var colour = ink.Fill * (fill * ink.FillAlpha) + ink.Rim * (rim * ink.RimAlpha);
                int p = at * 4;
                float under = 1 - a;
                _pixels[p] = colour.X + _pixels[p] * under;
                _pixels[p + 1] = colour.Y + _pixels[p + 1] * under;
                _pixels[p + 2] = colour.Z + _pixels[p + 2] * under;
                _pixels[p + 3] = a + _pixels[p + 3] * under;
            }
        }
    }

    static float Smooth(float t) => t >= 1 ? 1 : t <= 0 ? 0 : t * t * (3 - 2 * t);

    /// <summary>Adds an edge's signed area to the accumulation buffer (rows of side + 2): a row's running sum is then each pixel's coverage, exactly.
    /// The parts left or right of the buffer are moved to its side, which keeps the winding inside it.</summary>
    static void Edge(float[] acc, int side, Vector2 a, Vector2 b, float weight)
    {
        if ((a.Y <= 0 && b.Y <= 0) || (a.Y >= side && b.Y >= side) || (a.X >= side && b.X >= side) || a.Y == b.Y) return;

        // Split where it crosses the sides.
        Span<float> cuts = [0, 1, 1, 1];
        int n = 1;
        if ((a.X < 0) != (b.X < 0)) cuts[n++] = -a.X / (b.X - a.X);
        if ((a.X > side) != (b.X > side)) cuts[n++] = (side - a.X) / (b.X - a.X);
        if (n == 3 && cuts[1] > cuts[2]) (cuts[1], cuts[2]) = (cuts[2], cuts[1]);
        cuts[n] = 1;
        for (int i = 0; i < n; i++)
        {
            var p = Vector2.Lerp(a, b, cuts[i]);
            var q = Vector2.Lerp(a, b, cuts[i + 1]);
            p.X = Math.Clamp(p.X, 0, side);
            q.X = Math.Clamp(q.X, 0, side);
            Line(acc, side, p, q, weight);
        }
    }

    static void Line(float[] acc, int side, Vector2 p0, Vector2 p1, float weight)
    {
        float direction = weight;
        if (p0.Y > p1.Y) (p0, p1, direction) = (p1, p0, -weight);
        if (p1.Y <= 0 || p0.Y >= side || p1.Y - p0.Y < 1e-6f) return;

        float dxdy = (p1.X - p0.X) / (p1.Y - p0.Y);
        float top = MathF.Max(p0.Y, 0), x = p0.X + (top - p0.Y) * dxdy;
        int last = Math.Min(side, (int)MathF.Ceiling(p1.Y)), stride = side + 2;
        for (int y = (int)top; y < last; y++)
        {
            float dy = MathF.Min(y + 1, p1.Y) - MathF.Max(y, p0.Y);
            float next = x + dxdy * dy, d = dy * direction;
            float x0 = Math.Clamp(MathF.Min(x, next), 0, side), x1 = Math.Clamp(MathF.Max(x, next), 0, side);
            float floor = MathF.Floor(x0);
            int i0 = (int)floor, i1 = (int)MathF.Ceiling(x1), row = y * stride;
            if (i1 <= i0 + 1)
            {
                float middle = .5f * (x0 + x1) - floor;
                acc[row + i0] += d - d * middle;
                acc[row + i0 + 1] += d * middle;
            }
            else
            {
                float s = 1 / (x1 - x0), f0 = x0 - floor, first = .5f * s * (1 - f0) * (1 - f0), f1 = x1 - i1 + 1, end = .5f * s * f1 * f1;
                acc[row + i0] += d * first;
                if (i1 == i0 + 2) acc[row + i0 + 1] += d * (1 - first - end);
                else
                {
                    float second = s * (1.5f - f0);
                    acc[row + i0 + 1] += d * (second - first);
                    for (int xi = i0 + 2; xi < i1 - 1; xi++) acc[row + xi] += d * s;
                    acc[row + i1 - 1] += d * (1 - (second + (i1 - i0 - 3) * s) - end);
                }

                acc[row + i1] += d * end;
            }

            x = next;
        }
    }
}
