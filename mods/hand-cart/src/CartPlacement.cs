using System.Numerics;
using Meitou.Data.World;
using Meitou.Simulation;

namespace HandCart;

/// <summary>Where a cart set down by a character can go, from the walkable surface and the vehicles already there.</summary>
internal static class CartPlacement
{
    /// <summary>The cart on the ground, in vehicle space: half its width over the wheels, the bed's back and the shafts' front.</summary>
    public const float HalfWide = 7.6f, Back = -11, Front = 20;

    /// <summary>How far ahead of the character the cart's middle may go, nearest first.</summary>
    static readonly float[] Ahead = [18, 22, 26];

    /// <summary>The most the ground under the cart may differ from the character's feet, and from itself.</summary>
    const float Step = 5, Uneven = 4;

    const float Gap = 1;

    /// <summary>A vehicle standing there: its place and heading, and its ground plan as <see cref="HalfWide"/> and so on.</summary>
    public readonly record struct Plan(Vector3 Position, Quaternion Rotation, float HalfWide, float Back, float Front);

    public enum Blocked { None, Water, Indoors, NoRoom }

    /// <summary>
    /// A spot for a cart ahead of a character at <paramref name="from"/> heading <paramref name="yaw"/>, facing the same way.
    /// Refused: why the nearest spot would not do.
    /// </summary>
    public static Blocked Find(IWalkability walk, Vector3 from, float yaw, IReadOnlyList<Plan> vehicles, Func<Vector3, bool> indoors,
        out Vector3 spot)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        var forward = Vector3.Transform(Vector3.UnitZ, turn);
        var first = Blocked.None;
        foreach (float ahead in Ahead)
        {
            var at = from + forward * ahead;
            at.Y = walk.GroundHeight(at.X, at.Z, from.Y);
            var why = At(walk, from, at, turn, vehicles, indoors);
            if (why == Blocked.None)
            {
                spot = at;
                return why;
            }

            if (first == Blocked.None) first = why;
        }

        spot = default;
        return first;
    }

    static Blocked At(IWalkability walk, Vector3 from, Vector3 at, Quaternion turn, IReadOnlyList<Plan> vehicles,
        Func<Vector3, bool> indoors)
    {
        float low = float.MaxValue, high = float.MinValue;
        foreach (float x in (ReadOnlySpan<float>)[-HalfWide, 0, HalfWide])
        foreach (float z in (ReadOnlySpan<float>)[Back, -1.5f, 9, Front])
        {
            var p = at + Vector3.Transform(new Vector3(x, 0, z), turn);
            p.Y = walk.GroundHeight(p.X, p.Z, from.Y);
            // Over water the walkable height is the surface and the terrain is the bed; a bridge's deck stands above both.
            if (walk.TerrainHeight(p.X, p.Z) < WorldWater.Height && p.Y < WorldWater.Height + 0.5f) return Blocked.Water;
            if (indoors(p + Vector3.UnitY)) return Blocked.Indoors;
            // The straight line stops a spot on the far side of a wall.
            if (!walk.IsWalkable(p.X, p.Z, from.Y) || MathF.Abs(p.Y - from.Y) > Step || !walk.LineOfSight(from, p)) return Blocked.NoRoom;
            (low, high) = (MathF.Min(low, p.Y), MathF.Max(high, p.Y));
        }

        if (high - low > Uneven) return Blocked.NoRoom;

        var cart = new Plan(at, turn, HalfWide, Back, Front);
        foreach (var other in vehicles)
            if (MathF.Abs(other.Position.Y - at.Y) < 20 && Overlap(cart, other)) return Blocked.NoRoom;
        return Blocked.None;
    }

    /// <summary>Whether two ground plans overlap or are closer than a small gap (separating axes).</summary>
    static bool Overlap(in Plan a, in Plan b)
    {
        Span<Vector2> ca = stackalloc Vector2[4], cb = stackalloc Vector2[4];
        Corners(a, ca);
        Corners(b, cb);
        return !Apart(ca, cb, ca) && !Apart(ca, cb, cb);

        static bool Apart(ReadOnlySpan<Vector2> a, ReadOnlySpan<Vector2> b, ReadOnlySpan<Vector2> edges)
        {
            for (int e = 0; e < 2; e++)
            {
                var edge = edges[e + 1] - edges[e];
                if (edge.LengthSquared() < 1e-6f) continue;
                var axis = Vector2.Normalize(edge);
                var (aLow, aHigh) = Span(a, axis);
                var (bLow, bHigh) = Span(b, axis);
                if (aHigh + Gap < bLow || bHigh + Gap < aLow) return true;
            }

            return false;
        }

        static (float, float) Span(ReadOnlySpan<Vector2> corners, Vector2 axis)
        {
            float low = float.MaxValue, high = float.MinValue;
            foreach (var c in corners)
            {
                float d = Vector2.Dot(c, axis);
                (low, high) = (MathF.Min(low, d), MathF.Max(high, d));
            }

            return (low, high);
        }
    }

    static void Corners(in Plan plan, Span<Vector2> into)
    {
        ReadOnlySpan<(float X, float Z)> corners =
            [(-plan.HalfWide, plan.Back), (plan.HalfWide, plan.Back), (plan.HalfWide, plan.Front), (-plan.HalfWide, plan.Front)];
        for (int i = 0; i < 4; i++)
        {
            var p = plan.Position + Vector3.Transform(new Vector3(corners[i].X, 0, corners[i].Z), plan.Rotation);
            into[i] = new Vector2(p.X, p.Z);
        }
    }
}
