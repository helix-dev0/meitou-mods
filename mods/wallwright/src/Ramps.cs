using System.Numerics;

namespace Wallwright;

/// <summary>One finished, planned or queued wall piece a ramp may stand against.</summary>
readonly record struct StandingWall(string Record, Vector3 Position, Quaternion Rotation, float Length);

/// <summary>Where a ramp goes: its flights, the one at the wall first, all turned the same way.</summary>
sealed record RampPlan(List<Vector3> Flights, Quaternion Rotation, bool ReachesGround);

/// <summary>
/// A building's collision triangles in its own space, asked for the height of what can be walked on. Walls run along +Z from their origin, with the
/// walkway on the -X side; a ramp is modelled in its wall's space, so at the wall's own place its top is flush with the walkway.
/// </summary>
sealed class Solid(Vector3[] corners)
{
    /// <summary>Steepest slope that counts as a floor (the normal's height).</summary>
    const float Walkable = 0.6f;

    public readonly Vector3[] Corners = corners;

    public float? Height(float x, float z)
    {
        float? best = null;
        for (int i = 0; i + 2 < Corners.Length; i += 3)
        {
            Vector3 a = Corners[i], b = Corners[i + 1], c = Corners[i + 2];
            if (x < MathF.Min(a.X, MathF.Min(b.X, c.X)) || x > MathF.Max(a.X, MathF.Max(b.X, c.X)) || z < MathF.Min(a.Z, MathF.Min(b.Z, c.Z)) || z > MathF.Max(a.Z, MathF.Max(b.Z, c.Z)))
                continue;
            var n = Vector3.Cross(b - a, c - a);
            if (MathF.Abs(n.Y) < 1e-4f || MathF.Abs(n.Y) < Walkable * n.Length()) continue;
            float u = (b.X - x) * (c.Z - z) - (c.X - x) * (b.Z - z), v = (c.X - x) * (a.Z - z) - (a.X - x) * (c.Z - z), w = (a.X - x) * (b.Z - z) - (b.X - x) * (a.Z - z);
            if (!(u >= 0 && v >= 0 && w >= 0 || u <= 0 && v <= 0 && w <= 0) || u + v + w == 0) continue;
            float y = (u * a.Y + v * b.Y + w * c.Y) / (u + v + w);
            if (best is null || y > best) best = y;
        }
        return best;
    }
}

/// <summary>What of a ramp matters: its slope, and the strip of wall its top meets.</summary>
sealed record RampShape(Vector3 High, Vector3 Run, Vector3 Across, float Width, float JointFrom, float JointTo, float Top)
{
    /// <summary>
    /// Reads the slope off the largest set of tilted floor triangles facing one way. Null for a building without one. The slope counts as far as the
    /// ramp is drawn (<paramref name="drawn"/>, its model's bounds): some reach on unseen, up to twice as far, and a flight set on that foot would hang
    /// apart from the one before.
    /// </summary>
    public static RampShape? Of(Solid solid, (Vector3 Min, Vector3 Max)? drawn = null)
    {
        var c = solid.Corners;
        var planes = new List<(Vector3 Normal, float Offset, float Area, List<Vector3> Points)>();
        for (int i = 0; i + 2 < c.Length; i += 3)
        {
            var n = Vector3.Cross(c[i + 1] - c[i], c[i + 2] - c[i]);
            float area = n.Length();
            if (area < 1) continue;
            n /= area;
            if (n.Y < 0) n = -n;
            if (n.Y is > 0.985f or < 0.6f) continue;
            float offset = Vector3.Dot(c[i], n);
            int at = planes.FindIndex(s => Vector3.Dot(s.Normal, n) > 0.998f && MathF.Abs(s.Offset - offset) < 1.5f);
            if (at < 0) planes.Add((n, offset, area, [c[i], c[i + 1], c[i + 2]]));
            else
            {
                planes[at].Points.AddRange([c[i], c[i + 1], c[i + 2]]);
                planes[at] = planes[at] with { Area = planes[at].Area + area };
            }
        }
        if (planes.Count == 0) return null;
        // A handrail is a smaller plane over the treads; the underside of the stair is as large as they are, and lower.
        float largest = planes.Max(s => s.Area);
        var (normal, _, _, top) = planes.FindAll(s => s.Area > largest / 2).MaxBy(s => s.Offset);

        // Down the slope, square to the wall or along it.
        var down = MathF.Abs(normal.X) > MathF.Abs(normal.Z) ? new Vector3(MathF.Sign(normal.X), 0, 0) : new Vector3(0, 0, MathF.Sign(normal.Z));
        var across = new Vector3(MathF.Abs(down.Z), 0, MathF.Abs(down.X));
        float from = top.Min(p => Vector3.Dot(p, down)), to = top.Max(p => Vector3.Dot(p, down)), high = top.Max(p => p.Y), low = top.Min(p => p.Y);
        float left = top.Min(p => Vector3.Dot(p, across)), right = top.Max(p => Vector3.Dot(p, across));
        if (to - from < 10 || high - low < 10) return null;
        var start = down * from + across * ((left + right) / 2) + new Vector3(0, high, 0);
        var run = down * (to - from) + new Vector3(0, low - high, 0);
        if (drawn is { } box)
        {
            float end = MathF.Max(Vector3.Dot(box.Min, down), Vector3.Dot(box.Max, down)) - 1;
            if (end > from + 10 && end < to) run *= (end - from) / (to - from);
        }

        float jointFrom = left, jointTo = right;
        if (down.X == 0)
        {
            // It runs along the wall: its landing, level with its top, is what meets the walkway.
            var landing = new List<float>();
            for (int i = 0; i + 2 < c.Length; i += 3)
            {
                var n = Vector3.Cross(c[i + 1] - c[i], c[i + 2] - c[i]);
                if (n.Length() < 1 || MathF.Abs(n.Y) < 0.985f * n.Length() || MathF.Abs(c[i].Y - high) > 3) continue;
                landing.AddRange([c[i].Z, c[i + 1].Z, c[i + 2].Z]);
            }
            (jointFrom, jointTo) = landing.Count > 0 ? (landing.Min(), landing.Max()) : down.Z > 0 ? (start.Z, start.Z + 15) : (start.Z - 15, start.Z);
        }
        return new(start, run, across, right - left, jointFrom, jointTo, high);
    }
}

/// <summary>The walkway of a wall piece: how far back it reaches, and how high, by distance along the piece.</summary>
sealed class WalkShape
{
    const float Step = 2;
    readonly (float Back, float Height)?[] _at;

    public WalkShape(Solid solid, float length)
    {
        _at = new (float, float)?[(int)(length / Step) + 1];
        float back = solid.Corners.Length == 0 ? 0 : solid.Corners.Min(p => p.X);
        for (int i = 0; i < _at.Length; i++)
        {
            float z = Math.Clamp(i * Step, 0.5f, MathF.Max(0.5f, length - 0.5f));
            // The walkway is the floor behind the parapet, whose front stands around X 0. Back from there until it ends or steps up.
            if (solid.Height(-10, z) is not { } y) continue;
            float x = -10;
            while (x - 1 >= back && solid.Height(x - 1, z) is { } next && MathF.Abs(next - y) < 3) x--;
            _at[i] = (x, y);
        }
    }

    public (float Back, float Height)? At(float z)
    {
        int i = (int)MathF.Round(z / Step);
        return i >= 0 && i < _at.Length ? _at[i] : null;
    }
}

/// <summary>
/// Puts a ramp against a run of walls: anywhere along it that has the walkway edge the ramp was modelled for, clear of the other walls, with flights
/// added until it reaches the ground. No game state in here.
/// </summary>
static class Ramps
{
    public const int MaxFlights = 12;
    const float Step = 2, Reach = 180, EdgeSlack = 3;
    /// <summary>The step up onto the foot a character still takes (the navmesh climbs 5).</summary>
    const float GroundSlack = 4.5f;

    /// <param name="native">The wall record the ramp is made for.</param>
    /// <param name="walls">The walls near the pointer, foundations left out.</param>
    /// <param name="solids">Every wall near it, foundations too: what a ramp must not run into.</param>
    /// <param name="hit">Where the pointer meets the ground or a floor.</param>
    public static RampPlan? Place(RampShape ramp, WalkShape native, Func<string, WalkShape?> walk, List<StandingWall> walls, List<StandingWall> solids,
        Func<float, float, float> ground, Vector3 hit, (Vector3 Origin, Vector3 Direction) ray)
    {
        float middle = (ramp.JointFrom + ramp.JointTo) / 2;
        if (native.At(middle) is not { } made) return null;

        var spots = new List<(float Distance, StandingWall Wall, float Shift)>();
        foreach (var wall in walls)
            for (float z = 0; z <= wall.Length; z += Step)
            {
                var joint = World(wall, new Vector3(made.Back, made.Height, z));
                float along = MathF.Max(0, Vector3.Dot(joint - ray.Origin, ray.Direction)), near = Vector3.Distance(joint, ray.Origin + ray.Direction * along);
                if (MathF.Min(near, Vector2.Distance(new(joint.X, joint.Z), new(hit.X, hit.Z))) <= Reach) spots.Add((near, wall, z - middle));
            }
        spots.Sort((a, b) => a.Distance.CompareTo(b.Distance));

        foreach (var (_, wall, shift) in spots)
        {
            if (Fits(ramp, native, walk, walls, wall, shift) is not { } rise) continue;
            var at = World(wall, new Vector3(0, rise, shift));
            var flights = Flights(ramp, at, wall.Rotation, ground);
            if (!Clear(ramp, at, wall.Rotation, flights.Used, walk, wall, solids)) continue;
            return new(flights.Positions, wall.Rotation, flights.Reaches);
        }
        return null;
    }

    static Vector3 World(StandingWall wall, Vector3 local) => wall.Position + Vector3.Transform(local, wall.Rotation);

    /// <summary>
    /// Whether the walkway at the shifted joint ends where it ends at the place the ramp was made for, and how much higher it lies there. The joint may
    /// cross from one piece to the next one in line.
    /// </summary>
    static float? Fits(RampShape ramp, WalkShape native, Func<string, WalkShape?> walk, List<StandingWall> walls, StandingWall wall, float shift)
    {
        const int samples = 6;
        float rise = 0;
        for (int i = 0; i <= samples; i++)
        {
            float z = float.Lerp(ramp.JointFrom + 1, ramp.JointTo - 1, i / (float)samples);
            if (native.At(z) is not { } made) continue;
            if (Edge(walk, walls, wall, z + shift) is not { } edge || MathF.Abs(edge.Back - made.Back) > EdgeSlack) return null;
            if (i == samples / 2) rise = edge.Height - made.Height;
        }
        return rise;
    }

    /// <summary>The walkway at a distance along <paramref name="wall"/>, past its ends that of a piece in line with it.</summary>
    static (float Back, float Height)? Edge(Func<string, WalkShape?> walk, List<StandingWall> walls, StandingWall wall, float z)
    {
        if (z >= 0 && z <= wall.Length) return walk(wall.Record)?.At(z);
        var point = World(wall, new Vector3(0, 0, z));
        var way = Vector3.Transform(Vector3.UnitZ, wall.Rotation);
        foreach (var other in walls)
        {
            if (Vector3.Dot(Vector3.Transform(Vector3.UnitZ, other.Rotation), way) < 0.9995f) continue;
            var local = Vector3.Transform(point - other.Position, Quaternion.Conjugate(other.Rotation));
            if (local.Z < 0 || local.Z > other.Length || MathF.Abs(local.X) > 1 || MathF.Abs(local.Y) > 1) continue;
            return walk(other.Record)?.At(local.Z);
        }
        return null;
    }

    /// <summary>The ramp and copies of it, each from the last one's foot, until the slope meets the ground over its whole width.</summary>
    static (List<Vector3> Positions, float Used, bool Reaches) Flights(RampShape ramp, Vector3 at, Quaternion turn, Func<float, float, float> ground)
    {
        var positions = new List<Vector3>();
        var run = Vector3.Transform(ramp.Run, turn);
        for (int flight = 0; flight < MaxFlights; flight++)
        {
            positions.Add(at + run * flight);
            for (float t = 0; t <= 1.001f; t += 0.05f)
            {
                float over = float.NegativeInfinity;
                for (int side = -1; side <= 1; side++)
                {
                    var p = positions[^1] + Vector3.Transform(ramp.High + ramp.Run * t + ramp.Across * (side * ramp.Width * 0.4f), turn);
                    over = MathF.Max(over, p.Y - ground(p.X, p.Z));
                }
                if (over <= GroundSlack) return (positions, flight + t, true);
            }
        }
        return (positions, positions.Count, false);
    }

    /// <summary>Whether no wall stands on the slope down to the ground, or so low over it that a head would touch it.</summary>
    static bool Clear(RampShape ramp, Vector3 at, Quaternion turn, float used, Func<string, WalkShape?> walk, StandingWall own, List<StandingWall> solids)
    {
        const float head = 18, inset = 5;
        bool Free(Vector3 onRamp)
        {
            var p = at + Vector3.Transform(onRamp, turn);
            foreach (var wall in solids)
            {
                if (wall == own) continue;
                var local = Vector3.Transform(p - wall.Position, Quaternion.Conjugate(wall.Rotation));
                if (local.Z < 0 || local.Z > wall.Length || local.X > 5 || local.Y < -54 - head || local.Y > 57) continue;
                if (local.X > (walk(wall.Record)?.At(local.Z)?.Back ?? -5) + inset) return false;
            }
            return true;
        }

        for (int side = -1; side <= 1; side++)
        {
            var edge = ramp.Across * (side * (ramp.Width / 2 - inset));
            for (float t = 0; t <= used + 0.01f; t += 0.1f)
                if (!Free(ramp.High + ramp.Run * t + edge)) return false;
            // The landing of one that runs along the wall.
            if (ramp.Run.X == 0)
                for (float z = ramp.JointFrom; z <= ramp.JointTo; z += 8)
                    if (!Free(ramp.High with { Z = z } + edge)) return false;
        }
        return true;
    }
}
