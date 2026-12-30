using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Game.Building;
using Meitou.Simulation;

namespace Wallwright;

using Line = (BuildingBuildData Master, Vector3 Start, WallSnap? StartSnap, bool Reversed);

/// <summary>
/// What the pointer is on. The game takes the ground under it, which lies far behind a wall or a tower that is pointed at; here a wall's end is
/// picked where it is seen, and a building's side holds a wall's end (the game only joins walls to walls).
/// </summary>
static partial class Tool
{
    /// <summary>How near the pointer's ray passes a wall's end to pick it, and how far up from the end that counts.</summary>
    const float RayReach = 25, EndHeight = 60;
    /// <summary>How near a building the pointer must be on the ground, and how high over the ground its side is measured.</summary>
    const float SideReach = 30, SideHeight = 30;
    /// <summary>Lower ones are furniture, lamps and the like.</summary>
    const float LowestBuilding = 60;

    static readonly Dictionary<(string, Vector3, Quaternion), Outline> s_outlines = [];

    /// <summary>A place on a building's side; Out is the way from it, on the ground plane.</summary>
    readonly record struct Side(Vector3 Point, Vector2 Out, Outline Of);

    /// <summary>The side the ghost stands on now, the one the line started from, and the one its end is on.</summary>
    static Side? s_ghostSide, s_endSide;
    static (Vector3 Start, Side Of)? s_start;
    /// <summary>Where the pointer holds a ghost by its other end.</summary>
    static Vector3? s_held;

    public const string Flip = "Flip";

    /// <summary>Whether the pointer holds the wall by its other end; for a line, whether it faces the other way.</summary>
    public static bool Flipped { get; private set; }

    static void Turn(Members m)
    {
        if (LineField.GetValue(m.Mode) is Line line)
        {
            if (line.StartSnap is not null)
            {
                Notice.Invoke(m.Player, ["This wall goes on from another one and faces the same way.", false, null]);
                return;
            }
            LineField.SetValue(m.Mode, (Line?)(line with { Reversed = !line.Reversed }));
        }
        Flipped = !Flipped;
    }

    static (Vector3 Origin, Vector3 Direction)? Pointer(Members m) =>
        RayAt.Invoke(m.Player, [Mouse.GetValue(m.Player)]) is ValueTuple<Vector3, Vector3> ray ? (ray.Item1, Vector3.Normalize(ray.Item2)) : null;

    /// <summary>The wall end the pointer is on as it is seen; a free one before a joint.</summary>
    static WallSnap? EndUnder(List<WallLink> links, (Vector3 Origin, Vector3 Direction) ray, Vector3? not)
    {
        float best = RayReach;
        Vector3? found = null;
        foreach (var link in links)
        {
            Consider(link.Start, link.JoinsAtStart == 0);
            Consider(link.End, link.JoinsAtEnd == 0);
        }
        return found is { } at ? WallLine.Find(links, at) : null;

        void Consider(Vector3 end, bool free)
        {
            if (not is { } own && Flat(own, end) < 1) return;
            float d = Apart(ray.Origin, ray.Direction, end, EndHeight) + (free ? 0 : RayReach / 2);
            if (d < best) (best, found) = (d, end);
        }
    }

    /// <summary>The distance between a ray and the upright line of <paramref name="height"/> from <paramref name="foot"/>.</summary>
    static float Apart(Vector3 origin, Vector3 direction, Vector3 foot, float height)
    {
        var w = foot - origin;
        float b = direction.Y, c = Vector3.Dot(w, direction), level = 1 - b * b;
        float up = level < 1e-4f ? 0 : Math.Clamp((b * c - w.Y) / level, 0, height);
        float along = MathF.Max(0, c + up * b);
        return Vector3.Distance(foot + new Vector3(0, up, 0), origin + direction * along);
    }

    /// <summary>The building's side the pointer is on, else the one beside the ground it is on.</summary>
    static Side? SideUnder(Members m, PlacementServices world, (Vector3 Origin, Vector3 Direction)? ray, Vector3 hit)
    {
        float length = ray is { } r ? Vector3.Distance(r.Origin, hit) : 0, nearest = float.MaxValue;
        Outline? met = null;
        var near = new List<Outline>();
        foreach (var o in Buildings(m, world, ray, hit))
        {
            near.Add(o);
            if (ray is { } eye && o.Hit(eye.Origin, eye.Direction, MathF.Min(length, nearest)) is { } t) (nearest, met) = (t, o);
        }
        if (met is not null)
        {
            var at = ray!.Value.Origin + ray.Value.Direction * nearest;
            return On(met, at, 150);
        }
        Side? best = null;
        foreach (var o in near)
            if (On(o, hit, SideReach) is { } side && (best is null || Flat(side.Point, hit) < Flat(best.Value.Point, hit))) best = side;
        return best;

        Side? On(Outline o, Vector3 at, float reach) =>
            o.Nearest(new(at.X, at.Z), world.Ground(at.X, at.Z) + SideHeight, reach) is { } s
                ? new(new(s.Point.X, world.Ground(s.Point.X, s.Point.Y), s.Point.Y), s.Out, o) : null;
    }

    /// <summary>The buildings that are no walls and stand near the ground point or in the way of the ray.</summary>
    static IEnumerable<Outline> Buildings(Members m, PlacementServices world, (Vector3 Origin, Vector3 Direction)? ray, Vector3 hit)
    {
        var sites = ((WorldSnapshot)Snapshot.Invoke(Session.Invoke(m.Player, null), null)!).Buildings.Where(s => !s.Hibernated && !s.Stowed && s.Parent is null)
            .Select(s => (s.Record, s.Position, s.Rotation));
        var level = world.StaticAround(new(hit.X, hit.Z), 400).Select(s => (s.Record, s.Position, s.Rotation));
        foreach (var (record, position, rotation) in sites.Concat(level))
        {
            if (world.Footprint(record) is not { Triangles.Length: > 0 } f || f.YMax - f.YMin < LowestBuilding || m.Data(record) is { LinksTogether: true }) continue;
            if (Flat(position, hit) > f.Reach + SideReach && !(ray is { } r && Apart(r.Origin, r.Direction, position, 0) < f.Reach && Vector3.Distance(position, hit) < 3000)) continue;
            var key = (record, position, rotation);
            if (!s_outlines.TryGetValue(key, out var o))
            {
                if (s_outlines.Count > 32) s_outlines.Clear();
                s_outlines[key] = o = Outline.Of(record, position, rotation, f.Triangles);
            }
            yield return o;
        }
    }

    /// <summary>
    /// Where a line from <paramref name="start"/> to a place on a building first meets it: seen from above, the pointer is often on another side than
    /// the one the line comes to. Null when it starts there.
    /// </summary>
    static Side? Facing(Side side, Vector3 start, Func<float, float, float> ground)
    {
        var from = new Vector2(start.X, start.Z);
        var to = new Vector2(side.Point.X, side.Point.Z) - from;
        float length = to.Length();
        if (length < 10) return null;
        var way = to / length;
        float first = length;
        // At three heights: a window or a stair is not at all of them.
        foreach (float up in (ReadOnlySpan<float>)[5, SideHeight, 55]) first = MathF.Min(first, side.Of.Meets(from, way, side.Point.Y + up) ?? length);
        if (first < 10) return null;
        var at = from + way * first;
        return side with { Point = new(at.X, ground(at.X, at.Y), at.Y) };
    }

    /// <summary>Where a line towards <paramref name="side"/> ends, so that its whole end is in the building.</summary>
    static Vector3 Into(Side side, Vector3 from, Shape shape, bool reversed)
    {
        var way = Vector2.Normalize(new Vector2(side.Point.X - from.X, side.Point.Z - from.Z));
        // A wall's own +X, seen along the line.
        var across = new Vector2(way.Y, -way.X) * (reversed ? -1 : 1);
        float depth = side.Of.Depth(new(side.Point.X, side.Point.Z), way, across, shape.Left, shape.Right, side.Point.Y + SideHeight);
        return side.Point + new Vector3(way.X, 0, way.Y) * depth;
    }

    static bool Same(Side? side, string record, Vector3 position) => side is { } s && s.Of.Record == record && Vector3.DistanceSquared(s.Of.Position, position) < 1;

    /// <summary>Before BuildMode.SnapToWall: a wall's end that is pointed at is looked for there, not on the ground behind it.</summary>
    static bool SnapToWall(object __instance, ref PlacementQuery q, out PlacementQuery __state)
    {
        __state = q;
        (s_ghostSide, s_held) = (null, null);
        if (!Settings.Join) return false;
        if (q.Building is not { LinksTogether: true, LinkType: 0 or Layout.Single }) return true;

        var m = Of(__instance);
        if (Pointer(m) is not { } ray) return true;
        if (EndUnder(m.Links(q.Position), ray, null) is { } end) q = q with { Position = end.Point };
        else if (q.Building.LinkType == 0 && SideUnder(m, q.Services, ray, q.Position) is { } side)
        {
            s_ghostSide = side;
            return false;
        }
        return true;
    }

    /// <summary>After it: a ghost on a building's side stands out from it; one that joined nothing may be held by its other end.</summary>
    static void AfterSnapToWall(PlacementQuery __state, ref PlacementQuery? __result)
    {
        if (__result is not null || __state.Building is not { LinksTogether: true, LinkType: 0 or Layout.Single } wall) return;

        if (s_ghostSide is { } side)
        {
            var away = new Vector3(side.Out.X, 0, side.Out.Y);
            var rotation = WallLine.LookRotation(Flipped ? -away : away);
            var at = side.Point + new Vector3(0, __state.Lift, 0);
            if (Flipped) s_held = at;
            __result = __state with
            {
                Position = at + away * (Flipped ? wall.LinkLength : 0), Rotation = rotation, Yaw = PlacementCheck.YawOf(rotation),
                Ignore = (record, position, _) => Same(side, record, position),
            };
        }
        else if (Flipped)
        {
            s_held = __state.Position;
            __result = __state with { Position = __state.Position - Vector3.Transform(new(0, 0, wall.LinkLength), __state.Rotation) };
        }
    }
}
