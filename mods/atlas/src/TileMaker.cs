using System.Numerics;
using System.Runtime.CompilerServices;

namespace Atlas;

/// <summary>
/// The picture of one map tile, computed from the game's own files: the colours of the game's 8192 map (<c>GUI_Map.dds</c>), times fine relief from
/// the 18-unit height data (smoothed by one sample, hill shading lit as the game's map is, high-passed so only detail finer than the game's map is added) and the
/// brightness detail of the 16384 ground tint. Nothing is invented: past the data's 18 units per sample the heights are interpolated smoothly
/// (Catmull-Rom) and shaded again, and the colours likewise. No engine types here, so that the maths runs and is checked outside the game
/// (tools/ref.py is the same in numpy). Worker threads; one <see cref="Scratch"/> per thread.
/// </summary>
/// <remarks>
/// Coordinates: u, v in "16K pixels" (18 world units; pixel centres at +0.5); height sample (i, j) sits at u = i, v = j, a pixel corner
/// (docs/formats/terrain.md: sample (i, j) = world (18 i - 147456, 18 j - 147456)), so a pixel's slope comes from its four corners. A level has
/// <c>f</c> pixels per 16K pixel: 1 (16384 across), 2 (32768) or 4 (65536). The game's map is level 1/2.
/// </remarks>
public sealed class TileMaker
{
    /// <summary>A tile's own pixels per side, the border around them copied from its neighbours' ground (for filtering across tile edges), the
    /// texture's side, and the side of its half-size second level.</summary>
    public const int Content = 256, Gutter = 4, Side = Content + 2 * Gutter, HalfSide = Side / 2;

    /// <summary>16K pixels around a tile that the blur needs (three boxes of radius 5 reach 15) plus the resampling taps.</summary>
    const int Margin = 24;

    /// <summary>The light, measured from the game's own map (north-north-west), and the look: strength of relief and tint detail, the floor of the
    /// shading (so that cliffs do not turn into flat black steps), where the darkening and the brightening level off, and the side weight of the
    /// heights' smoothing.</summary>
    const float LightX = -.33f, LightY = -.6f, LightZ = .73f, Relief = .9f, TintDetail = .4f, ShadeFloor = .3f, Darkest = .35f, Brightest = .45f,
        Smooth = .25f;

    const int World16 = 16384, TintTile = 2048, BlurRadius = 5;

    readonly byte[] _map;
    readonly int _mapOffset, _mapSize;
    readonly Action<int, int, int, int, ushort[]> _heights;
    readonly Func<int, int, byte[]?> _tint;

    /// <summary>log(brightness + 12) of a tint byte, and the gain exp(soft clip(x)) for x in [-4, 4] in steps of 1/256.</summary>
    static readonly float[] s_logLum = MakeLogLum(), s_gain = MakeGain(), s_logShade = MakeLogShade();

    /// <summary>The shading's log table: <see cref="ShadeTable"/> entries from <see cref="ShadeFloor"/> to 2.</summary>
    const int ShadeTable = 4097;
    const float ShadeSteps = (ShadeTable - 1) / (2 - ShadeFloor);

    /// <param name="map">The game's map file: BC1, <paramref name="mapSize"/> pixels square, its top level at <paramref name="mapOffset"/>.</param>
    /// <param name="heights">Fills the array with the raw height samples (column0, row0, columns, rows), row-major, edge samples repeated outside
    /// the world.</param>
    /// <param name="tint">The brightness (0-255) of ground tint tile (x, y), 2048 x 2048 row-major, or null when the file is missing.</param>
    public TileMaker(byte[] map, int mapOffset, int mapSize, Action<int, int, int, int, ushort[]> heights, Func<int, int, byte[]?> tint) =>
        (_map, _mapOffset, _mapSize, _heights, _tint) = (map, mapOffset, mapSize, heights, tint);

    /// <summary>A thread's reusable buffers.</summary>
    public sealed class Scratch
    {
        internal float[] H = [], S = [], Q = [], C = [], T = [], Hk = [], X = [], P = [], R = [];
        internal byte[] Rgb = [];
        internal ushort[] Raw = [];
        internal int[] Ix = [], Iy = [];
        internal float[] Wx = [], Wy = [];
        internal int A0x, A0y, Aw, Ah;

        internal static void Fit<T>(ref T[] a, int n)
        {
            if (a.Length < n) a = new T[n];
        }
    }

    static float[] MakeLogLum()
    {
        var t = new float[256];
        for (int i = 0; i < 256; i++) t[i] = MathF.Log(i + 12f);
        return t;
    }

    static float[] MakeLogShade()
    {
        var t = new float[ShadeTable];
        for (int i = 0; i < ShadeTable; i++) t[i] = MathF.Log(ShadeFloor + i / ShadeSteps);
        return t;
    }

    static float[] MakeGain()
    {
        var t = new float[2049];
        for (int i = 0; i <= 2048; i++)
        {
            float x = (i - 1024) / 256f;
            t[i] = MathF.Exp(x < 0 ? Darkest * MathF.Tanh(x / Darkest) : Brightest * MathF.Tanh(x / Brightest));
        }

        return t;
    }

    /// <summary>
    /// Fills tile (<paramref name="tx"/>, <paramref name="ty"/>) of level <paramref name="level"/> (1 = 16384 across, 2 = 32768, 3 = 65536):
    /// <paramref name="top"/> (<see cref="Side"/> squared RGBA) is the level itself, <paramref name="half"/> (<see cref="HalfSide"/> squared) the
    /// level below it over the same ground (for level 1 the game's own map), so that the two blend as the zoom changes.
    /// </summary>
    public void Make(int level, int tx, int ty, Scratch w, Span<byte> top, Span<byte> half)
    {
        int f = 1 << (level - 1);
        int x0 = tx * Content - Gutter, y0 = ty * Content - Gutter;
        Prepare(f, x0, y0, Side, Side, w);
        Level(f, x0, y0, Side, Side, w, top);
        if (f == 1) MapPixels(x0 / 2, y0 / 2, HalfSide, HalfSide, w, half);
        else Level(f / 2, x0 / 2, y0 / 2, HalfSide, HalfSide, w, half);
    }

    /// <summary>The 16K-grid inputs around level pixels [x0, x0 + n) x [y0, y0 + m): heights, shading, tint brightness and their blurs.</summary>
    void Prepare(int f, int x0, int y0, int n, int m, Scratch w)
    {
        int a0x = FloorDiv(x0, f) - Margin, a0y = FloorDiv(y0, f) - Margin;
        int aw = -FloorDiv(-(x0 + n), f) + Margin - a0x, ah = -FloorDiv(-(y0 + m), f) + Margin - a0y;
        (w.A0x, w.A0y, w.Aw, w.Ah) = (a0x, a0y, aw, ah);
        int count = aw * ah, hw = aw + 1;
        Scratch.Fit(ref w.H, hw * (ah + 1));
        Scratch.Fit(ref w.S, count);
        Scratch.Fit(ref w.Q, count);
        Scratch.Fit(ref w.C, count);
        Scratch.Fit(ref w.T, count);
        Scratch.Fit(ref w.P, aw);

        int hh = ah + 1;
        Scratch.Fit(ref w.Raw, hw * hh);
        var raw = w.Raw;
        _heights(a0x, a0y, hw, hh, raw);
        var h = w.H;
        Scratch.Fit(ref w.T, hw * hh);
        var t = w.T;
        for (int i = 0; i < hw * hh; i++) t[i] = raw[i] * (9800f / 65535f);

        // Smoothed a little, [1 2 1] / 4 each way (the window's edge samples kept): the data has single-sample steps and pits, which
        // shaded as they are show as dotted, jagged lines.
        Array.Copy(t, h, hw * hh);
        for (int y = 1; y < hh - 1; y++)
        {
            int o = y * hw;
            for (int x = 0; x < hw; x++) h[o + x] = Smooth * (t[o + x - hw] + t[o + x + hw]) + (1 - 2 * Smooth) * t[o + x];
        }

        for (int y = 0; y < hh; y++)
        {
            int o = y * hw;
            float before = h[o];
            for (int x = 1; x < hw - 1; x++)
            {
                float here = h[o + x];
                h[o + x] = Smooth * (before + h[o + x + 1]) + (1 - 2 * Smooth) * here;
                before = here;
            }
        }

        Shade(h, hw, aw, ah, 18f, w.S);

        // Tint brightness as log, edge pixels repeated outside the world.
        var c = w.C;
        for (int y = 0; y < ah; y++)
        {
            int v = Math.Clamp(a0y + y, 0, World16 - 1);
            int x = 0;
            while (x < aw)
            {
                int u = Math.Clamp(a0x + x, 0, World16 - 1);
                byte[]? tile = _tint(u / TintTile, v / TintTile);
                int run = a0x + x < 0 ? -(a0x + x) : a0x + x >= World16 ? aw - x : Math.Min(aw - x, TintTile - u % TintTile);
                int row = (v % TintTile) * TintTile, at = y * aw + x;
                if (tile is null) c.AsSpan(at, run).Fill(s_logLum[128]);
                else if (a0x + x < 0 || a0x + x >= World16) c.AsSpan(at, run).Fill(s_logLum[tile[row + u % TintTile]]);
                else
                    for (int k = 0; k < run; k++) c[at + k] = s_logLum[tile[row + u % TintTile + k]];
                x += run;
            }
        }

        // Q = blur(Relief * shade + TintDetail * tint): what the level's own shade and tint are measured against.
        var s = w.S;
        for (int i = 0; i < count; i++) t[i] = Relief * s[i] + TintDetail * c[i];
        Blur(t, w.Q, w.P, aw, ah, BlurRadius);
    }

    /// <summary>log of the hill shading at the centres of n x m pixels whose corner heights are <paramref name="h"/> (row length
    /// <paramref name="stride"/>), <paramref name="pitch"/> world units apart.</summary>
    static void Shade(float[] h, int stride, int n, int m, float pitch, float[] s)
    {
        float k = 1 / (2 * pitch);
        var log = s_logShade;
        for (int y = 0; y < m; y++)
        {
            int a = y * stride, b = a + stride, o = y * n;
            float h00 = h[a], h01 = h[b];
            for (int x = 0; x < n; x++)
            {
                float h10 = h[a + x + 1], h11 = h[b + x + 1];
                float gx = (h10 + h11 - h00 - h01) * k, gy = (h01 + h11 - h00 - h10) * k;
                float sh = (LightZ - (gx * LightX + gy * LightY)) / MathF.Sqrt(1 + gx * gx + gy * gy);
                float p = Math.Clamp((sh - ShadeFloor) * ShadeSteps, 0f, ShadeTable - 1.001f);
                int i = (int)p;
                s[o + x] = log[i] + (log[i + 1] - log[i]) * (p - i);
                (h00, h01) = (h10, h11);
            }
        }
    }

    /// <summary>Three box blurs of radius <paramref name="r"/> each way (close to a Gaussian), the edge repeated outward. <paramref name="src"/>
    /// is used as working space.</summary>
    static void Blur(float[] src, float[] dst, float[] tmp, int n, int m, int r)
    {
        BoxRows(src, dst, n, m, r);
        BoxRows(dst, src, n, m, r);
        BoxRows(src, dst, n, m, r);
        BoxColumns(dst, src, tmp, n, m, r);
        BoxColumns(src, dst, tmp, n, m, r);
        BoxColumns(dst, src, tmp, n, m, r);
        Array.Copy(src, dst, n * m);
    }

    static void BoxRows(float[] src, float[] dst, int n, int m, int r)
    {
        float inv = 1f / (2 * r + 1);
        for (int y = 0; y < m; y++)
        {
            var row = src.AsSpan(y * n, n);
            var to = dst.AsSpan(y * n, n);
            float first = row[0], last = row[n - 1], sum = first * (r + 1);
            for (int k = 1; k <= r; k++) sum += row[Math.Min(k, n - 1)];
            int x = 0;
            for (; x < Math.Min(r, n); x++)
            {
                to[x] = sum * inv;
                sum += row[Math.Min(x + r + 1, n - 1)] - first;
            }

            for (; x < n - r - 1; x++)
            {
                to[x] = sum * inv;
                sum += row[x + r + 1] - row[x - r];
            }

            for (; x < n; x++)
            {
                to[x] = sum * inv;
                sum += last - row[Math.Max(x - r, 0)];
            }
        }
    }

    /// <summary>The same down the columns, a row at a time: <paramref name="acc"/> holds each column's running sum.</summary>
    static void BoxColumns(float[] src, float[] dst, float[] acc, int n, int m, int r)
    {
        float inv = 1f / (2 * r + 1);
        var sum = acc.AsSpan(0, n);
        sum.Clear();
        for (int k = -r; k <= r; k++) Add(sum, src.AsSpan(Math.Clamp(k, 0, m - 1) * n, n));
        for (int y = 0; y < m; y++)
        {
            Scale(sum, inv, dst.AsSpan(y * n, n));
            AddSub(sum, src.AsSpan(Math.Min(y + r + 1, m - 1) * n, n), src.AsSpan(Math.Max(y - r, 0) * n, n));
        }
    }

    static void Add(Span<float> a, ReadOnlySpan<float> b)
    {
        int i = 0, step = Vector<float>.Count;
        for (; i <= a.Length - step; i += step) (new Vector<float>(a[i..]) + new Vector<float>(b[i..])).CopyTo(a[i..]);
        for (; i < a.Length; i++) a[i] += b[i];
    }

    static void AddSub(Span<float> a, ReadOnlySpan<float> plus, ReadOnlySpan<float> minus)
    {
        int i = 0, step = Vector<float>.Count;
        for (; i <= a.Length - step; i += step)
            (new Vector<float>(a[i..]) + new Vector<float>(plus[i..]) - new Vector<float>(minus[i..])).CopyTo(a[i..]);
        for (; i < a.Length; i++) a[i] += plus[i] - minus[i];
    }

    static void Scale(ReadOnlySpan<float> a, float k, Span<float> to)
    {
        int i = 0, step = Vector<float>.Count;
        for (; i <= a.Length - step; i += step) (new Vector<float>(a[i..]) * k).CopyTo(to[i..]);
        for (; i < a.Length; i++) to[i] = a[i] * k;
    }

    /// <summary>to = a * k, or to += a * k.</summary>
    static void Weigh(ReadOnlySpan<float> a, float k, Span<float> to, bool add)
    {
        if (!add)
        {
            Scale(a, k, to);
            return;
        }

        int i = 0, step = Vector<float>.Count;
        for (; i <= a.Length - step; i += step) (new Vector<float>(to[i..]) + new Vector<float>(a[i..]) * k).CopyTo(to[i..]);
        for (; i < a.Length; i++) to[i] += a[i] * k;
    }

    /// <summary>Level <paramref name="f"/>'s pixels [x0, x0 + n) x [y0, y0 + m) as RGBA, from the inputs <see cref="Prepare"/> left.</summary>
    void Level(int f, int x0, int y0, int n, int m, Scratch w, Span<byte> rgba)
    {
        int aw = w.Aw, ah = w.Ah, count = n * m;
        Scratch.Fit(ref w.X, count);
        var x = w.X;
        if (f == 1)
        {
            // The level is the 16K grid itself: its own shade and tint against their blurs.
            for (int j = 0; j < m; j++)
            {
                int o = (y0 + j - w.A0y) * aw + x0 - w.A0x, d = j * n;
                for (int i = 0; i < n; i++) x[d + i] = Relief * w.S[o + i] + TintDetail * w.C[o + i] - w.Q[o + i];
            }
        }
        else
        {
            // Heights at the level's pixel corners, interpolated; shaded at the level's pitch.
            int cn = n + 1, cm = m + 1;
            Scratch.Fit(ref w.Hk, cn * cm);
            Taps(w, cn, cm, x0, y0, f, 0f, -w.A0x, -w.A0y, cubic: true);
            Resample(w.H, aw + 1, ah + 1, w, cn, cm, 4, w.Hk);
            Shade(w.Hk, cn, n, m, 18f / f, x);

            // Tint brightness (cubic) and the blurred reference (linear) at the level's pixel centres.
            Scratch.Fit(ref w.R, count);
            Taps(w, n, m, x0, y0, f, .5f, -.5f - w.A0x, -.5f - w.A0y, cubic: true);
            Resample(w.C, aw, ah, w, n, m, 4, w.R);
            for (int i = 0; i < count; i++) x[i] = Relief * x[i] + TintDetail * w.R[i];
            Taps(w, n, m, x0, y0, f, .5f, -.5f - w.A0x, -.5f - w.A0y, cubic: false);
            Resample(w.Q, aw, ah, w, n, m, 2, w.R);
            for (int i = 0; i < count; i++) x[i] -= w.R[i];
        }

        // The game's map at the level's pixel centres (its pixel centres are at (i + .5) * 2 in 16K pixels), times the gain.
        float scale = 1f / (2 * f);
        int b0x = (int)MathF.Floor((x0 + .5f) * scale - .5f) - 1, b0y = (int)MathF.Floor((y0 + .5f) * scale - .5f) - 1;
        int bw = (int)MathF.Floor((x0 + n - .5f) * scale - .5f) + 3 - b0x, bh = (int)MathF.Floor((y0 + m - .5f) * scale - .5f) + 3 - b0y;
        Scratch.Fit(ref w.Rgb, bw * bh * 3);
        Decode(b0x, b0y, bw, bh, w.Rgb);
        Scratch.Fit(ref w.Hk, bw * bh);
        Scratch.Fit(ref w.R, count);
        Taps(w, n, m, x0, y0, 2 * f, .5f, -.5f - b0x, -.5f - b0y, cubic: true);
        var gain = s_gain;
        for (int i = 0; i < count; i++)
        {
            float gx = Math.Clamp(x[i] * 256f + 1024f, 0f, 2047.99f);
            int gi = (int)gx;
            x[i] = gain[gi] + (gain[gi + 1] - gain[gi]) * (gx - gi);
        }

        for (int ch = 0; ch < 3; ch++)
        {
            var plane = w.Hk;
            var rgb = w.Rgb;
            for (int i = 0; i < bw * bh; i++) plane[i] = rgb[i * 3 + ch];
            Resample(plane, bw, bh, w, n, m, 4, w.R);
            var r = w.R;
            for (int i = 0; i < count; i++) rgba[i * 4 + ch] = (byte)Math.Clamp(r[i] * x[i] + .5f, 0f, 255f);
        }

        for (int i = 0; i < count; i++) rgba[i * 4 + 3] = 255;
    }

    /// <summary>
    /// The taps of n columns and m rows: output i reads source index floor(p) - 1 .. + 2 (cubic) or floor(p), + 1 (linear) with
    /// p = (x0 + i + centre) / f + shift.
    /// </summary>
    static void Taps(Scratch w, int n, int m, int x0, int y0, int f, float centre, float shiftX, float shiftY, bool cubic)
    {
        int taps = cubic ? 4 : 2;
        Scratch.Fit(ref w.Ix, n);
        Scratch.Fit(ref w.Iy, m);
        Scratch.Fit(ref w.Wx, n * 4);
        Scratch.Fit(ref w.Wy, m * 4);
        Fill(w.Ix, w.Wx, n, x0, shiftX);
        Fill(w.Iy, w.Wy, m, y0, shiftY);

        void Fill(int[] index, float[] weight, int count, int first, float shift)
        {
            for (int i = 0; i < count; i++)
            {
                // Exact in float: f is a power of two and the numbers are small.
                float p = (first + i + centre) / f + shift;
                float fl = MathF.Floor(p), t = p - fl;
                index[i] = (int)fl - (cubic ? 1 : 0);
                int o = i * taps;
                if (cubic)
                {
                    // Catmull-Rom.
                    weight[o] = ((-t + 2) * t - 1) * t / 2;
                    weight[o + 1] = ((3 * t - 5) * t * t + 2) / 2;
                    weight[o + 2] = ((-3 * t + 4) * t + 1) * t / 2;
                    weight[o + 3] = (t - 1) * t * t / 2;
                }
                else
                {
                    weight[o] = 1 - t;
                    weight[o + 1] = t;
                }
            }
        }
    }

    /// <summary>Separable resampling of <paramref name="src"/> (sw x sh) with the taps in <paramref name="w"/> into n x m, indices clamped.</summary>
    static void Resample(float[] src, int sw, int sh, Scratch w, int n, int m, int taps, float[] dst)
    {
        int r0 = Math.Clamp(w.Iy[0], 0, sh - 1), r1 = Math.Clamp(w.Iy[m - 1] + taps - 1, 0, sh - 1), rows = r1 - r0 + 1;
        Scratch.Fit(ref w.T, Math.Max(rows * n, w.T.Length));
        var tmp = w.T;
        var ix = w.Ix;
        var wx = w.Wx;
        bool inside = ix[0] >= 0 && ix[n - 1] + taps - 1 < sw;
        for (int y = 0; y < rows; y++)
        {
            int so = (r0 + y) * sw, o = y * n;
            if (inside && taps == 4)
            {
                for (int i = 0; i < n; i++)
                {
                    int s = so + ix[i], k = i * 4;
                    tmp[o + i] = src[s] * wx[k] + src[s + 1] * wx[k + 1] + src[s + 2] * wx[k + 2] + src[s + 3] * wx[k + 3];
                }
            }
            else if (inside)
            {
                for (int i = 0; i < n; i++)
                {
                    int s = so + ix[i], k = i * 2;
                    tmp[o + i] = src[s] * wx[k] + src[s + 1] * wx[k + 1];
                }
            }
            else
            {
                for (int i = 0; i < n; i++)
                {
                    float sum = 0;
                    for (int k = 0; k < taps; k++) sum += src[so + Math.Clamp(ix[i] + k, 0, sw - 1)] * wx[i * taps + k];
                    tmp[o + i] = sum;
                }
            }
        }

        var iy = w.Iy;
        var wy = w.Wy;
        for (int j = 0; j < m; j++)
        {
            var to = dst.AsSpan(j * n, n);
            for (int k = 0; k < taps; k++)
                Weigh(tmp.AsSpan((Math.Clamp(iy[j] + k, 0, sh - 1) - r0) * n, n), wy[j * taps + k], to, add: k > 0);
        }
    }

    /// <summary>The game's map pixels [x0, x0 + n) x [y0, y0 + m) as RGBA, edge pixels repeated outside it.</summary>
    void MapPixels(int x0, int y0, int n, int m, Scratch w, Span<byte> rgba)
    {
        Scratch.Fit(ref w.Rgb, n * m * 3);
        var rgb = w.Rgb;
        Decode(x0, y0, n, m, rgb);
        for (int i = 0; i < n * m; i++)
        {
            rgba[i * 4] = rgb[i * 3];
            rgba[i * 4 + 1] = rgb[i * 3 + 1];
            rgba[i * 4 + 2] = rgb[i * 3 + 2];
            rgba[i * 4 + 3] = 255;
        }
    }

    /// <summary>Decodes BC1 pixels [x0, x0 + n) x [y0, y0 + m) of the game's map to RGB, edge pixels repeated outside it.</summary>
    void Decode(int x0, int y0, int n, int m, byte[] rgb)
    {
        int size = _mapSize, blocks = size / 4;
        Span<byte> palette = stackalloc byte[12];
        int lastBlock = -1;
        uint bits = 0;
        for (int j = 0; j < m; j++)
        {
            int y = Math.Clamp(y0 + j, 0, size - 1);
            for (int i = 0; i < n; i++)
            {
                int x = Math.Clamp(x0 + i, 0, size - 1);
                int block = (y >> 2) * blocks + (x >> 2);
                if (block != lastBlock)
                {
                    lastBlock = block;
                    bits = Palette(_map.AsSpan(_mapOffset + block * 8, 8), palette);
                }

                int p = (int)(bits >> (2 * ((y & 3) * 4 + (x & 3))) & 3) * 3, o = (j * n + i) * 3;
                rgb[o] = palette[p];
                rgb[o + 1] = palette[p + 1];
                rgb[o + 2] = palette[p + 2];
            }
        }
    }

    /// <summary>A BC1 block's four colours into <paramref name="palette"/> (RGB each); returns its 16 two-bit indices.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Palette(ReadOnlySpan<byte> block, Span<byte> palette)
    {
        int c0 = block[0] | block[1] << 8, c1 = block[2] | block[3] << 8;
        Expand(c0, palette);
        Expand(c1, palette[3..]);
        for (int k = 0; k < 3; k++)
        {
            int a = palette[k], b = palette[3 + k];
            palette[6 + k] = (byte)(c0 > c1 ? (2 * a + b) / 3 : (a + b) / 2);
            palette[9 + k] = (byte)(c0 > c1 ? (a + 2 * b) / 3 : 0);
        }

        return (uint)(block[4] | block[5] << 8 | block[6] << 16 | block[7] << 24);

        static void Expand(int c, Span<byte> rgb)
        {
            int r = c >> 11 & 31, g = c >> 5 & 63, b = c & 31;
            rgb[0] = (byte)(r << 3 | r >> 2);
            rgb[1] = (byte)(g << 2 | g >> 4);
            rgb[2] = (byte)(b << 3 | b >> 2);
        }
    }

    static int FloorDiv(int a, int b) => (a >= 0 ? a : a - b + 1) / b;
}
