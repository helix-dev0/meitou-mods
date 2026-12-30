using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Game.Building;

namespace Wallwright;

/// <summary>A wall piece's collision box in its own space: height (Y) and side to side (X).</summary>
public readonly record struct Shape(float Low, float High, float Left, float Right);

/// <summary>A line to lay: its two ends, the walls they snapped to, and how it runs between them.</summary>
public readonly record struct Request(Vector3 Start, WallSnap? StartSnap, Vector3 End, WallSnap? EndSnap, bool Reversed)
{
    /// <summary>How far the middle of the line stands off the straight one, to the side <see cref="Layout.Side"/> gives; 0 for a straight line.</summary>
    public float Bow { get; init; }
    /// <summary>The line stops exactly at its end, which joins no wall: it is on a building's side.</summary>
    public bool EndFixed { get; init; }
    /// <summary>The height keys' offset.</summary>
    public float Lift { get; init; }
    /// <summary>False: every joint stands on the ground, as the game's walls do.</summary>
    public bool Level { get; init; }
}

/// <summary>
/// The pieces, foundation first and the line's last piece last (the game goes on from that one), and what to tell the player: a problem refuses the line.
/// </summary>
public sealed record Plan(List<WallPiece> Pieces, int Foundation, Vector3 End, Vector3 Direction, string? Problem, string? Warning);

/// <summary>
/// Lays a wall line as pieces: level, or one even slope between two fixed ends; straight, or along an arc; with rows of wall underneath where the
/// ground falls away. Takes the place of the game's WallLine.Layout, which follows the ground. Units: 10 to the metre.
/// </summary>
public static class Layout
{
    public const int Connector = 1, Wedge = 2, Single = 3;
    /// <summary>The game's own limits: the longest line, and one bend piece per this many degrees at a snapped joint.</summary>
    const float MaxRun = 10000, BendStep = 60;
    /// <summary>How far a foundation row reaches into the wall above it, the gap under a wall that needs one, and the most rows.</summary>
    const float RowOverlap = 8, Gap = 1, GroundStep = 15;
    const int MaxRows = 12;
    /// <summary>A free wall goes down by up to this share of its height rather than take a whole row for a small gap under it.</summary>
    const float MostSunk = 0.35f;
    const int BendPasses = 6;
    /// <summary>Long pieces bend at most this much at each joint of a curve; beyond it the short ones are used.</summary>
    const float LongBend = 15 * MathF.PI / 180;

    /// <summary>The horizontal unit vector to the side a positive bow goes.</summary>
    public static Vector3 Side(Vector3 start, Vector3 end) => Flat(end - start) is var d ? new Vector3(d.Z, 0, -d.X) : default;

    public static Plan? Lay(BuildingBuildData master, Func<string, BuildingBuildData?> data, Func<string, Shape> shape,
        Func<float, float, float> ground, Request r)
    {
        var set = PieceSet.Of(master, data);
        if (set is null) return null;

        var (start, end) = (r.Start, r.End);
        if (Distance(start, end) > MaxRun) end = start + Flat(end - start) * MaxRun;
        if (Distance(start, end) < 1) return null;
        var far = end;

        // Bend pieces at the ends that join another wall; the line then runs between what they leave. They take room, which turns the line a little, so
        // they are laid again for the way it then goes until both agree.
        var bends = new List<WallPiece>();
        var arc = Arc.Of(start, end, r.Bow, set.Tightest(shape));
        for (int pass = 0; pass < BendPasses && (r.StartSnap ?? r.EndSnap) is not null; pass++)
        {
            bends.Clear();
            (start, end) = (r.Start, far);
            if (r.StartSnap is { } s) start = Bend(set, bends, start, Outward(s, r.Reversed ? -1 : 1), arc.StartDirection, r.Reversed);
            if (r.EndSnap is { } e) end = Bend(set, bends, end, Outward(e, r.Reversed ? 1 : -1), -arc.EndDirection, !r.Reversed);
            if (Distance(start, end) < 1) return null;
            arc = Arc.Of(start, end, r.Bow, set.Tightest(shape));
            if (bends.Count == 0) break;
        }

        var steps = set.Master.LinkType == Single ? [new Step(set.Master, set.Master.LinkLength)]
            : arc.Straight ? StraightSteps(set, start, end, r) : CurveSteps(set, shape, arc);

        // The heights of the two ends: a joined end keeps its own.
        float high = Highest(ground, arc, shape(set.Master.Id), r.Reversed);
        float y0 = r.StartSnap is not null ? start.Y : r.EndSnap is not null ? end.Y + r.Lift : high + r.Lift;
        float y1 = r.EndSnap is not null ? end.Y : r.StartSnap is not null ? start.Y + r.Lift : high + r.Lift;
        if (!r.Level && r.StartSnap is null) y0 = ground(start.X, start.Z) + r.Lift;
        if (!r.Level && r.EndSnap is null) y1 = ground(end.X, end.Z) + r.Lift;

        // The points between the pieces, by distance along the line. A free straight line ends where its last piece does.
        float length = arc.Length;
        var at = new float[steps.Count + 1];
        for (int i = 0; i < steps.Count; i++) at[i + 1] = at[i] + steps[i].Advance;
        if (!arc.Straight || Closes(r) && steps[0].Piece.LinkType != Single) at[^1] = length;
        float slope = MathF.Atan2(MathF.Abs(y1 - y0), MathF.Max(at[^1], 1));

        float Height(float along)
        {
            float t = Math.Clamp(along / at[^1], 0, 1);
            if (r.Level) return float.Lerp(y0, y1, t);
            var p = arc.At(along);
            float from = y0 - ground(start.X, start.Z), to = y1 - ground(end.X, end.Z);
            return ground(p.X, p.Z) + float.Lerp(from, to, t);
        }

        var line = new List<WallPiece>();
        Vector3 last = default, direction = arc.EndDirection;
        for (int i = 0; i < steps.Count; i++)
        {
            var piece = steps[i].Piece;
            var a = arc.At(at[i]) with { Y = Height(at[i]) };
            var b = arc.At(at[i + 1]) with { Y = Height(at[i + 1]) };
            var d = Vector3.Normalize(b - a);
            // Each piece starts at its joint and reaches past the next one, which closes the outside of a bend; the last ends at the line's end.
            bool ends = i == steps.Count - 1 && steps.Count > 1;
            var from = ends ? b - d * piece.LinkLength : a;
            if (steps.Count == 1 && Closes(r)) from = (a + b) / 2 - d * (piece.LinkLength / 2);
            var to = from + d * piece.LinkLength;
            line.Add(new WallPiece(piece, r.Reversed ? to : from, WallLine.LookRotation(r.Reversed ? -d : d)));
            last = to;
        }

        string? problem = null, warning = null;
        if (r.Level && master.MaxSlope > 0 && slope * 180 / MathF.PI > master.MaxSlope)
            problem = $"Too steep: one end is {MathF.Abs(y1 - y0) / 10:0.#} m higher than the other.";

        // A free wall whose underside is only a little off the ground somewhere goes down that much: a row under it would lie buried but for a strip.
        float sunk = 0;
        if (r.Level && set.Master.LinkType != Single && r.StartSnap is null && r.EndSnap is null && r.Lift == 0)
        {
            float open = line.Max(p => Opening(p, shape(p.Data.Id), ground)), row = RowHeight(shape(set.Master.Id));
            float over = open - MathF.Floor(open / row) * row;
            if (over > Gap && over <= shape(set.Master.Id).High * MostSunk)
            {
                sunk = over;
                line = [.. line.Select(p => p with { Position = p.Position - new Vector3(0, sunk, 0) })];
                last.Y -= sunk;
            }
        }

        var pieces = new List<WallPiece>();
        if (r.Level && set.Master.LinkType != Single)
            foreach (var piece in bends.Concat(line))
            {
                int rows = Rows(piece, shape(piece.Data.Id), ground);
                if (rows > MaxRows)
                {
                    problem ??= "The ground falls too far below this wall.";
                    rows = 0;
                }
                float row = RowHeight(shape(piece.Data.Id));
                for (int k = rows; k >= 1; k--) pieces.Add(piece with { Position = piece.Position - new Vector3(0, k * row, 0), Joint = false });
            }
        int foundation = pieces.Count;

        if (r.Level)
        {
            float buried = 0;
            for (float x = 0; x <= at[^1]; x += GroundStep) buried = MathF.Max(buried, ground(arc.At(x).X, arc.At(x).Z) - Height(x) + sunk);
            if (buried > shape(set.Master.Id).High * 0.5f) warning = $"The ground rises {buried / 10:0.#} m up this wall.";
        }

        pieces.AddRange(bends);
        pieces.AddRange(line);
        return new Plan(pieces, foundation, last, direction, problem, warning);
    }

    static bool Closes(Request r) => r.EndSnap is not null || r.EndFixed;

    #region Which pieces

    readonly record struct Step(BuildingBuildData Piece, float Advance);

    /// <summary>A wall's own pieces: itself, its short piece and its connector.</summary>
    sealed record PieceSet(BuildingBuildData Master, BuildingBuildData Long, BuildingBuildData Short, BuildingBuildData? Connector)
    {
        public static PieceSet? Of(BuildingBuildData master, Func<string, BuildingBuildData?> data)
        {
            if (master.LinkLength <= 0) return null;
            var parts = master.WallSubsections.Select(data).OfType<BuildingBuildData>().ToList();
            var runs = parts.Where(p => p.LinkLength > 0 && p.LinkType is not (Layout.Connector or Wedge or Single)).Append(master).ToList();
            return new(master, runs.MaxBy(p => p.LinkLength)!, runs.MinBy(p => p.LinkLength)!, parts.Find(p => p.LinkType == Layout.Connector));
        }

        /// <summary>The smallest radius: the inside of the curve must still have room, and a short piece must not cross it.</summary>
        public float Tightest(Func<string, Shape> shape) => shape(Short.Id) is var s ? MathF.Max(MathF.Max(-s.Left, s.Right) * 1.5f, Short.LinkLength) : 0;
    }

    /// <summary>
    /// Long pieces, then short ones for the rest. A free end stops at the nearest whole piece; a joined one is covered, all pieces sharing the overlap.
    /// </summary>
    static List<Step> StraightSteps(PieceSet set, Vector3 start, Vector3 end, Request r)
    {
        float flat = Distance(start, end);
        float rise = r.StartSnap is not null && r.EndSnap is not null ? end.Y - start.Y : r.StartSnap is not null || r.EndSnap is not null ? r.Lift : 0;
        float cos = r.Level ? flat / MathF.Sqrt(flat * flat + rise * rise) : 1;
        float longer = set.Long.LinkLength * cos, shorter = set.Short.LinkLength * cos;
        bool cover = Closes(r);

        int longs = (int)((flat + 1) / longer);
        float rest = flat - longs * longer;
        int shorts = Math.Max(0, cover ? (int)MathF.Ceiling((rest - 1) / shorter) : (int)MathF.Round(rest / shorter));
        if (shorts * shorter >= longer - 1) (longs, shorts) = (longs + 1, 0);
        if (longs + shorts == 0) shorts = 1;

        float over = cover ? MathF.Max(0, (longs * longer + shorts * shorter - flat) / (longs + shorts)) : 0;
        return [.. Enumerable.Repeat(new Step(set.Long, longer - over), longs), .. Enumerable.Repeat(new Step(set.Short, shorter - over), shorts)];
    }

    /// <summary>Equal chords of one kind of piece, each reaching far enough past its joint to close the outside of the bend.</summary>
    static List<Step> CurveSteps(PieceSet set, Func<string, Shape> shape, Arc arc)
    {
        (int Count, float Bend) Fit(BuildingBuildData piece)
        {
            var s = shape(piece.Id);
            float thick = MathF.Max(-s.Left, s.Right), bend = piece.LinkLength / arc.Radius;
            for (int i = 0; i < 8; i++) bend = 2 * MathF.Asin(Math.Clamp((piece.LinkLength - thick * MathF.Sin(MathF.Min(bend, 1.5f))) / (2 * arc.Radius), 0.01f, 1));
            int count = Math.Max(1, (int)MathF.Ceiling(arc.Angle / bend - 0.02f));
            return (count, arc.Angle / count);
        }

        var piece = set.Long;
        var (count, bend) = Fit(piece);
        float waste = count * piece.LinkLength - arc.Length;
        if (bend > LongBend || waste > MathF.Max(arc.Length * 0.25f, set.Short.LinkLength * 2)) (piece, (count, _)) = (set.Short, Fit(set.Short));
        return [.. Enumerable.Repeat(new Step(piece, arc.Length / count), count)];
    }

    #endregion

    #region Joints

    /// <summary>
    /// The way a line leaves the wall it snapped to. A free end and a free start each point away from their wall; at a joint of two walls it is the
    /// game's own rule, by the way the line runs.
    /// </summary>
    static Vector3 Outward(WallSnap snap, int joined) => snap.Direction * (snap.Code switch { 1 => 1, 2 => -1, _ => joined });

    /// <summary>
    /// The game's bend at a snapped joint (WallLine.Bend, private): a short piece per 60 degrees of turn and a connector on the side that opens.
    /// None at a joint that hardly turns. Returns where the line goes on from.
    /// </summary>
    static Vector3 Bend(PieceSet set, List<WallPiece> pieces, Vector3 point, Vector3 from, Vector3 to, bool reversed)
    {
        var (a, b) = (Flat(from), Flat(to));
        if (a == Vector3.Zero || b == Vector3.Zero || set.Master.LinkType == Single) return point;
        float angle = MathF.Acos(Math.Clamp(Vector3.Dot(a, b), -1, 1)) * 180 / MathF.PI;
        if (angle < 3) return point;

        bool opens = Vector3.Dot(new Vector3(a.Z, 0, -a.X), b) > -0.01f ^ reversed;
        int shorts = set.Short == set.Master ? 0 : (int)(angle / BendStep);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (Vector3.Cross(a, b).Y >= 0 ? 1 : -1) * angle / (shorts + 1) * MathF.PI / 180);
        var (at, way) = (point, a);
        // A connector fills the opening on from the piece before it in the wall's own direction. In a backwards line that is the piece laid next (the
        // game takes the last one there too, and its connector ends up inside the wall).
        void Corner()
        {
            if (opens && set.Connector is { } c) pieces.Add(new WallPiece(c, at, WallLine.LookRotation(reversed ? -Vector3.Transform(way, turn) : way), true));
        }

        Corner();
        for (int i = 0; i < shorts; i++)
        {
            way = Vector3.Transform(way, turn);
            var next = at + way * set.Short.LinkLength;
            pieces.Add(new WallPiece(set.Short, reversed ? next : at, WallLine.LookRotation(reversed ? -way : way), true));
            at = next;
            Corner();
        }
        return at;
    }

    #endregion

    #region Ground

    /// <summary>The highest ground under the line, across the wall's thickness.</summary>
    static float Highest(Func<float, float, float> ground, Arc arc, Shape shape, bool reversed)
    {
        float high = float.MinValue, length = arc.Length;
        int n = Math.Max(1, (int)MathF.Ceiling(length / GroundStep));
        for (int i = 0; i <= n; i++)
        {
            var p = arc.At(length * i / n);
            var d = arc.DirectionAt(length * i / n);
            var side = new Vector3(d.Z, 0, -d.X) * (reversed ? -1 : 1);
            foreach (float x in (ReadOnlySpan<float>)[shape.Left, 0, shape.Right])
                high = MathF.Max(high, ground(p.X + side.X * x, p.Z + side.Z * x));
        }
        return high;
    }

    static float RowHeight(Shape s) => MathF.Max(20, s.High - s.Low - RowOverlap);

    /// <summary>How many rows of wall go under a piece so that its underside meets the ground everywhere.</summary>
    static int Rows(WallPiece piece, Shape s, Func<float, float, float> ground) =>
        Opening(piece, s, ground) is var gap && gap <= Gap ? 0 : (int)MathF.Ceiling(gap / RowHeight(s));

    /// <summary>How far a piece's underside is off the ground at most.</summary>
    static float Opening(WallPiece piece, Shape s, Func<float, float, float> ground)
    {
        float gap = 0, length = MathF.Max(piece.Data.LinkLength, 1);
        int n = Math.Max(1, (int)MathF.Ceiling(length / GroundStep));
        for (int i = 0; i <= n; i++)
            foreach (float x in (ReadOnlySpan<float>)[s.Left, 0, s.Right])
            {
                var p = piece.Position + Vector3.Transform(new Vector3(x, s.Low, length * i / n), piece.Rotation);
                gap = MathF.Max(gap, p.Y - ground(p.X, p.Z));
            }
        return gap;
    }

    #endregion

    #region Plane geometry

    /// <summary>The line on the ground plane: straight, or an arc of at most half a circle.</summary>
    readonly record struct Arc(Vector3 Start, Vector3 StartDirection, Vector3 EndDirection, float Length, float Radius, float Angle, float Sign)
    {
        public bool Straight => Radius == 0;

        public static Arc Of(Vector3 start, Vector3 end, float bow, float tightest)
        {
            float chord = Distance(start, end), half = chord / 2;
            var d = Flat(end - start);
            float b = MathF.Min(MathF.Abs(bow), half);
            if (half < tightest) b = MathF.Min(b, tightest - MathF.Sqrt(tightest * tightest - half * half));
            if (b < MathF.Max(2, chord * 0.01f)) return new(start, d, d, chord, 0, 0, 0);

            float radius = (half * half + b * b) / (2 * b), angle = 4 * MathF.Atan2(b, half);
            // The bow is to the side (d.Z, 0, -d.X): the line leaves turned that way and comes back.
            float sign = MathF.Sign(bow);
            return new(start, Turn(d, sign * angle / 2), Turn(d, -sign * angle / 2), radius * angle, radius, angle, sign);
        }

        public Vector3 DirectionAt(float along) => Straight ? StartDirection : Turn(StartDirection, -Sign * along / Radius);

        public Vector3 At(float along)
        {
            if (Straight) return Start + StartDirection * along;
            float turned = along / Radius;
            return Start + Turn(StartDirection, -Sign * turned / 2) * (2 * Radius * MathF.Sin(turned / 2));
        }

        /// <summary>Turns a horizontal vector towards its side (Z, 0, -X).</summary>
        static Vector3 Turn(Vector3 v, float angle) => v * MathF.Cos(angle) + new Vector3(v.Z, 0, -v.X) * MathF.Sin(angle);
    }

    static float Distance(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    static Vector3 Flat(Vector3 v) => new Vector3(v.X, 0, v.Z) is var f && f.LengthSquared() < 1e-9f ? Vector3.Zero : Vector3.Normalize(f);

    #endregion
}
