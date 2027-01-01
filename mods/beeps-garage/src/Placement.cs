using System.Numerics;
using Meitou.Data.World;
using Meitou.Simulation;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// Where a vehicle set down by a character can go, from the walkable surface and the vehicles already there. From the Hand Cart mod's
/// placement, for a footprint of any size.
/// </summary>
static class Placement
{
    /// <summary>A vehicle's plan on the ground, in its own space: half its width, its back and its front.</summary>
    public readonly record struct Ground(float HalfWide, float Back, float Front)
    {
        /// <summary>The body, the wheels and a walking seat of <paramref name="d"/> (a wagon's shafts), whichever reaches furthest.</summary>
        public static Ground Of(VehicleDefinition d)
        {
            float wide = d.Size.X / 2, back = -d.Size.Z / 2, front = d.Size.Z / 2;
            foreach (var wheel in d.Wheels)
            {
                wide = MathF.Max(wide, MathF.Abs(wheel.Mount.X) + wheel.TreadWidth / 2);
                back = MathF.Min(back, wheel.Mount.Z - wheel.Radius);
                front = MathF.Max(front, wheel.Mount.Z + wheel.Radius);
            }

            foreach (var seat in d.Seats)
                if (seat.Walks) front = MathF.Max(front, seat.Position.Z);

            return new(wide, back, front);
        }
    }

    /// <summary>How far the vehicle's back end may be ahead of the character's middle, nearest first.</summary>
    static readonly float[] Clear = [7, 11, 15];

    /// <summary>
    /// The most the ground under the vehicle may differ from the character's feet, and from itself; and the slope a long one takes on top of
    /// that, as the rise per unit of the way, or a wagon and its shafts would be refused on all but level ground.
    /// </summary>
    const float Step = 5, Uneven = 4, Slope = 0.2f;

    const float Gap = 1;

    public readonly record struct Plan(Vector3 Position, Quaternion Rotation, Ground Ground);

    public enum Blocked { None, Water, Indoors, NoRoom, Outside }

    /// <summary>
    /// A spot for a vehicle of <paramref name="ground"/> ahead of a character at <paramref name="from"/> heading <paramref name="yaw"/>, facing
    /// the same way. Refused: why the nearest spot would not do.
    /// </summary>
    public static Blocked Find(IWalkability walk, Vector3 from, float yaw, Ground ground, IReadOnlyList<Plan> vehicles,
        Func<Vector3, bool> indoors, out Vector3 spot)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        var forward = Vector3.Transform(Vector3.UnitZ, turn);
        var first = Blocked.None;
        foreach (float clear in Clear)
        {
            var at = from + forward * (clear - ground.Back);
            at.Y = walk.GroundHeight(at.X, at.Z, from.Y);
            var why = At(walk, from, new Plan(at, turn, ground), vehicles, indoors);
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

    static Blocked At(IWalkability walk, Vector3 from, in Plan plan, IReadOnlyList<Plan> vehicles, Func<Vector3, bool> indoors)
    {
        var g = plan.Ground;
        float low = float.MaxValue, high = float.MinValue;
        // Both sides and the middle, every quarter of the length.
        for (int i = 0; i <= 4; i++)
        foreach (float x in (ReadOnlySpan<float>)[-g.HalfWide, 0, g.HalfWide])
        {
            var p = plan.Position + Vector3.Transform(new Vector3(x, 0, float.Lerp(g.Back, g.Front, i / 4f)), plan.Rotation);
            p.Y = walk.GroundHeight(p.X, p.Z, from.Y);
            // Over water the walkable height is the surface and the terrain is the bed; a bridge's deck stands above both.
            if (walk.TerrainHeight(p.X, p.Z) < WorldWater.Height && p.Y < WorldWater.Height + 0.5f) return Blocked.Water;
            if (indoors(p + Vector3.UnitY)) return Blocked.Indoors;
            // The straight line stops a spot on the far side of a wall.
            float away = Vector2.Distance(new(p.X, p.Z), new(from.X, from.Z));
            if (!walk.IsWalkable(p.X, p.Z, from.Y) || MathF.Abs(p.Y - from.Y) > MathF.Max(Step, away * Slope) || !walk.LineOfSight(from, p))
                return Blocked.NoRoom;
            (low, high) = (MathF.Min(low, p.Y), MathF.Max(high, p.Y));
        }

        if (high - low > MathF.Max(Uneven, (g.Front - g.Back) * Slope)) return Blocked.NoRoom;

        foreach (var other in vehicles)
            if (MathF.Abs(other.Position.Y - plan.Position.Y) < 20 && Overlap(plan, other)) return Blocked.NoRoom;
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
        var g = plan.Ground;
        ReadOnlySpan<(float X, float Z)> corners =
            [(-g.HalfWide, g.Back), (g.HalfWide, g.Back), (g.HalfWide, g.Front), (-g.HalfWide, g.Front)];
        for (int i = 0; i < 4; i++)
        {
            var p = plan.Position + Vector3.Transform(new Vector3(corners[i].X, 0, corners[i].Z), plan.Rotation);
            into[i] = new Vector2(p.X, p.Z);
        }
    }
}
