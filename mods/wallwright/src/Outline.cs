using System.Numerics;

namespace Wallwright;

/// <summary>
/// A building that is no wall, as a wall's end meets it: its collision triangles in the world. All lengths on the ground plane.
/// </summary>
sealed class Outline(string record, Vector3 position, Quaternion rotation, Vector3[] corners)
{
    public readonly string Record = record;
    public readonly Vector3 Position = position;
    public readonly Quaternion Rotation = rotation;

    /// <summary>How far the building reaches from its position.</summary>
    readonly float _reach = corners.Length == 0 ? 0 : MathF.Sqrt(corners.Max(c => Vector3.DistanceSquared(c, position)));
    readonly Dictionary<float, List<(Vector2 A, Vector2 B)>> _sections = [];

    public static Outline Of(string record, Vector3 position, Quaternion rotation, Vector3[] local)
    {
        var turn = rotation.LengthSquared() < 1e-12f ? Quaternion.Identity : Quaternion.Normalize(rotation);
        return new(record, position, rotation, [.. local.Select(c => position + Vector3.Transform(c, turn))]);
    }

    /// <summary>How far along the ray it first meets the building; null when it does not within <paramref name="reach"/>.</summary>
    public float? Hit(Vector3 origin, Vector3 direction, float reach)
    {
        if (Vector3.Cross(Position - origin, direction).Length() > _reach) return null;
        float? best = null;
        for (int i = 0; i + 2 < corners.Length; i += 3)
        {
            Vector3 a = corners[i], ab = corners[i + 1] - a, ac = corners[i + 2] - a, p = Vector3.Cross(direction, ac);
            float det = Vector3.Dot(ab, p);
            if (MathF.Abs(det) < 1e-6f) continue;
            var s = origin - a;
            float u = Vector3.Dot(s, p) / det;
            if (u is < 0 or > 1) continue;
            var q = Vector3.Cross(s, ab);
            float v = Vector3.Dot(direction, q) / det, t = Vector3.Dot(ac, q) / det;
            if (v < 0 || u + v > 1 || t <= 0 || t > (best ?? reach)) continue;
            best = t;
        }
        return best;
    }

    /// <summary>Where the building is cut by the level plane at <paramref name="y"/>.</summary>
    List<(Vector2 A, Vector2 B)> Section(float y)
    {
        if (_sections.TryGetValue(y, out var known)) return known;
        if (_sections.Count > 32) _sections.Clear();
        var cut = new List<(Vector2, Vector2)>();
        Span<Vector2> on = stackalloc Vector2[3];
        for (int i = 0; i + 2 < corners.Length; i += 3)
        {
            int n = 0;
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = corners[i + k], b = corners[i + (k + 1) % 3];
                if (a.Y > y == b.Y > y) continue;
                var p = Vector3.Lerp(a, b, (y - a.Y) / (b.Y - a.Y));
                on[n++] = new(p.X, p.Z);
            }
            if (n == 2 && on[0] != on[1]) cut.Add((on[0], on[1]));
        }
        return _sections[y] = cut;
    }

    /// <summary>The place on the building's side at height <paramref name="y"/> nearest <paramref name="at"/>, and the way out from there.</summary>
    public (Vector2 Point, Vector2 Out)? Nearest(Vector2 at, float y, float reach)
    {
        (Vector2, Vector2)? found = null;
        foreach (var (a, b) in Section(y))
        {
            var ab = b - a;
            var p = a + ab * Math.Clamp(Vector2.Dot(at - a, ab) / ab.LengthSquared(), 0, 1);
            float d = Vector2.Distance(p, at);
            if (d > reach) continue;
            reach = d;
            var across = Vector2.Normalize(new Vector2(ab.Y, -ab.X));
            found = (p, Vector2.Dot(across, p - new Vector2(Position.X, Position.Z)) < 0 ? -across : across);
        }
        return found;
    }

    /// <summary>How far from <paramref name="from"/> a line along <paramref name="way"/> first meets the building at height <paramref name="y"/>; null when it does not.</summary>
    public float? Meets(Vector2 from, Vector2 way, float y)
    {
        float? first = null;
        foreach (var (a, b) in Section(y))
        {
            var ab = b - a;
            float det = way.X * ab.Y - way.Y * ab.X;
            if (MathF.Abs(det) < 1e-6f) continue;
            var s = a - from;
            float t = (s.X * ab.Y - s.Y * ab.X) / det, u = (s.X * way.Y - s.Y * way.X) / det;
            if (t >= 0 && u is >= 0 and <= 1 && !(t >= first)) first = t;
        }
        return first;
    }

    /// <summary>
    /// How much further than <paramref name="at"/> a wall running along <paramref name="way"/> must go for its whole end, from
    /// <paramref name="left"/> to <paramref name="right"/> across, to be in the building: on a face met at a slant its corners arrive one after another.
    /// </summary>
    public float Depth(Vector2 at, Vector2 way, Vector2 across, float left, float right, float y)
    {
        const float before = 60, most = 60, into = 4;
        float depth = 0;
        foreach (float x in (ReadOnlySpan<float>)[left, (left + right) / 2, right])
        {
            var from = at + across * x - way * before;
            float first = Meets(from, way, y) ?? float.MaxValue;
            if (first - before <= most) depth = MathF.Max(depth, first - before);
        }
        return depth + into;
    }
}
