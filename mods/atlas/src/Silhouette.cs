using System.Numerics;

namespace Atlas;

/// <summary>
/// The outline of a set of flat triangles: they are marked on a fine grid (thin ones as a line, so that fences and walls stay), the border
/// between marked and empty cells is followed round, and the steps are straightened.
/// </summary>
static class Silhouette
{
    /// <summary>The grid's cell in world units (more for very large things, so that the grid stays within <see cref="MostCells"/> a side).</summary>
    const float Cell = 2.5f;
    const int MostCells = 512;

    /// <summary>How far (in cells) the straightened outline may leave the traced one, and the least cells a loop encloses.</summary>
    const float Tolerance = 1.3f, LeastArea = 10;

    /// <param name="corners">Three per triangle.</param>
    public static Vector2[][] Trace(List<Vector2> corners)
    {
        if (corners.Count < 3) return [];

        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var p in corners)
        {
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }

        var span = max - min;
        if (!float.IsFinite(span.X + span.Y) || MathF.Max(span.X, span.Y) < 1) return [];

        float cell = MathF.Max(Cell, MathF.Max(span.X, span.Y) / MostCells);
        int width = (int)(span.X / cell) + 3, height = (int)(span.Y / cell) + 3;
        var origin = min - new Vector2(cell);
        var marked = new bool[width * height];
        for (int t = 0; t + 2 < corners.Count; t += 3)
        {
            Vector2 a = (corners[t] - origin) / cell, b = (corners[t + 1] - origin) / cell, c = (corners[t + 2] - origin) / cell;
            // A triangle thinner than a cell (a wall or fence face seen edge-on) may hold no cell's centre: its longest side is drawn instead.
            float twice = MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X));
            float ab = Vector2.DistanceSquared(a, b), bc = Vector2.DistanceSquared(b, c), ca = Vector2.DistanceSquared(c, a);
            var (from, to, longest) = ab >= bc && ab >= ca ? (a, b, ab) : bc >= ca ? (b, c, bc) : (c, a, ca);
            if (twice * twice < 2.25f * longest) Line(marked, width, height, from, to);
            else Fill(marked, width, height, a, b, c);
        }

        var loops = new List<Vector2[]>();
        foreach (var loop in Borders(marked, width, height))
        {
            if (MathF.Abs(Area(loop)) < LeastArea) continue;

            var plain = Simplify(loop, Tolerance);
            if (plain.Length < 3) continue;

            for (int i = 0; i < plain.Length; i++) plain[i] = origin + plain[i] * cell;
            loops.Add(plain);
        }

        return [.. loops];
    }

    /// <summary>Marks the cells whose centre is inside the triangle.</summary>
    static void Fill(bool[] marked, int width, int height, Vector2 a, Vector2 b, Vector2 c)
    {
        float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        if (MathF.Abs(area) < 1e-3f) return;

        if (area < 0) (b, c) = (c, b);
        int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)))), y1 = Math.Min(height - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));
        int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)))), x1 = Math.Min(width - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));
        for (int y = y0; y <= y1; y++)
        {
            float py = y + .5f;
            for (int x = x0; x <= x1; x++)
            {
                float px = x + .5f;
                if (!marked[y * width + x]
                    && (b.X - a.X) * (py - a.Y) - (b.Y - a.Y) * (px - a.X) >= 0 && (c.X - b.X) * (py - b.Y) - (c.Y - b.Y) * (px - b.X) >= 0
                    && (a.X - c.X) * (py - c.Y) - (a.Y - c.Y) * (px - c.X) >= 0) marked[y * width + x] = true;
            }
        }
    }

    static void Line(bool[] marked, int width, int height, Vector2 a, Vector2 b)
    {
        var d = b - a;
        int steps = (int)(MathF.Max(MathF.Abs(d.X), MathF.Abs(d.Y)) * 1.5f) + 1;
        for (int i = 0; i <= steps; i++)
        {
            var p = a + d * (i / (float)steps);
            int x = (int)p.X, y = (int)p.Y;
            if ((uint)x < (uint)width && (uint)y < (uint)height) marked[y * width + x] = true;
        }
    }

    /// <summary>The closed borders between marked and unmarked cells, along cell edges, each with the marked side on the same hand.</summary>
    static List<List<Vector2>> Borders(bool[] marked, int width, int height)
    {
        // Edges by their start corner; a corner where two marked cells meet diagonally has two.
        int stride = width + 1;
        var next = new Dictionary<int, (int First, int Second)>();
        void Edge(int x0, int y0, int x1, int y1)
        {
            int from = y0 * stride + x0, to = y1 * stride + x1;
            next[from] = next.TryGetValue(from, out var there) ? (there.First, to) : (to, -1);
        }

        bool Marked(int x, int y) => (uint)x < (uint)width && (uint)y < (uint)height && marked[y * width + x];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!marked[y * width + x]) continue;

                if (!Marked(x, y - 1)) Edge(x + 1, y, x, y);
                if (!Marked(x - 1, y)) Edge(x, y, x, y + 1);
                if (!Marked(x, y + 1)) Edge(x, y + 1, x + 1, y + 1);
                if (!Marked(x + 1, y)) Edge(x + 1, y + 1, x + 1, y);
            }
        }

        var loops = new List<List<Vector2>>();
        foreach (int start in (int[])[.. next.Keys])
        {
            if (!next.ContainsKey(start)) continue;

            int at = start;
            var loop = new List<Vector2>();
            while (next.TryGetValue(at, out var to))
            {
                if (to.Second < 0) next.Remove(at);
                else next[at] = (to.Second, -1);
                loop.Add(new Vector2(at % stride, at / stride));
                at = to.First;
                if (at == start) break;
            }

            loops.Add(loop);
        }

        return loops;
    }

    static float Area(List<Vector2> loop)
    {
        float twice = 0;
        for (int i = 0; i < loop.Count; i++)
        {
            Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
            twice += a.X * b.Y - b.X * a.Y;
        }

        return twice / 2;
    }

    /// <summary>Douglas-Peucker on a closed loop, split at its first point and the point farthest from it.</summary>
    static Vector2[] Simplify(List<Vector2> loop, float tolerance)
    {
        int n = loop.Count, far = 0;
        float farthest = 0;
        for (int i = 1; i < n; i++)
        {
            float d = Vector2.DistanceSquared(loop[0], loop[i]);
            if (d > farthest) (farthest, far) = (d, i);
        }

        var keep = new bool[n + 1];
        keep[0] = keep[far] = keep[n] = true;
        var work = new Stack<(int A, int B)>();
        work.Push((0, far));
        work.Push((far, n));
        while (work.TryPop(out var run))
        {
            Vector2 a = loop[run.A], e = loop[run.B % n] - a;
            float length = e.Length(), worst = tolerance;
            int at = -1;
            for (int i = run.A + 1; i < run.B; i++)
            {
                var p = loop[i] - a;
                float d = length < 1e-3f ? p.Length() : MathF.Abs(e.X * p.Y - e.Y * p.X) / length;
                if (d > worst) (worst, at) = (d, i);
            }

            if (at < 0) continue;

            keep[at] = true;
            work.Push((run.A, at));
            work.Push((at, run.B));
        }

        var result = new List<Vector2>();
        for (int i = 0; i < n; i++)
            if (keep[i]) result.Add(loop[i]);
        return [.. result];
    }
}
