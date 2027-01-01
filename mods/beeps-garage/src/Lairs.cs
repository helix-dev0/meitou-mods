using System.Numerics;

namespace BeepsGarage;

/// <summary>Where thieves take a vehicle, and when.</summary>
static class Lairs
{
    /// <summary>How far they go to a place of their own faction's, and else to a ruin (units): 8 km and 3 km.</summary>
    public const float OwnReach = 80000, RuinReach = 30000;

    /// <summary>1 km in units: a game hour of the way.</summary>
    public const float Kilometre = 10000;

    /// <summary>A town of the world: its site, where it is, whose it is, whether it is a ruin.</summary>
    public readonly record struct Place(int Site, Vector2 At, int Faction, bool Ruin);

    /// <summary>
    /// The lair for a vehicle at <paramref name="at"/> taken by the faction at <paramref name="thief"/>: the nearest place of that faction within
    /// <see cref="OwnReach"/>, else the nearest ruin within <see cref="RuinReach"/>; null: nowhere, and they don't steal it.
    /// </summary>
    public static Place? Choose(IEnumerable<Place> places, Vector2 at, int thief)
    {
        Place? own = null, ruin = null;
        float ownAt = OwnReach * OwnReach, ruinAt = RuinReach * RuinReach;
        foreach (var place in places)
        {
            float away = Vector2.DistanceSquared(place.At, at);
            if (place.Faction == thief && away <= ownAt) (own, ownAt) = (place, away);
            if (place.Ruin && away <= ruinAt) (ruin, ruinAt) = (place, away);
        }

        return own ?? ruin;
    }

    /// <summary>
    /// Whether a taken vehicle is at its lair now, out of sight: the way there has passed, a game hour a kilometre and at least one, and no
    /// player's character stands by it or by the lair.
    /// </summary>
    public static bool MayMove(double now, double taken, float distance, bool watched) =>
        !watched && now - taken >= Math.Max(1.0, distance / Kilometre);

    /// <summary>A building as thieves park round it: its place on the ground and how far it reaches from there.</summary>
    public readonly record struct Block(Vector2 At, float Reach);

    /// <summary>
    /// The bands past the outermost building of the place a vehicle is left in (units), the nearest first: 20 to 80 m, and where the ground there
    /// is too steep, as round most ruins in the hills, to 200 m and then 300 m.
    /// </summary>
    static readonly float[] Bands = [200, 800, 2000, 3000];
    /// <summary>The open ground kept round a vehicle's own length, and between two spots for one vehicle (units): 10 m and 30 m.</summary>
    public const float Around = 100, Apart = 300;
    /// <summary>The steepest ground one is left on, and driven off over (degrees).</summary>
    public const float Gentle = 8, Drivable = 15;
    /// <summary>How far the ground round a spot may be off its own slope (units): 1 m.</summary>
    const float Bump = 10;
    /// <summary>
    /// The most the ground under a vehicle's corners may differ, as a share of its length: the framework's own measure of level
    /// (<c>VehicleRecovery.LevelShare</c>), so <c>MoveTo</c> puts it on the spot asked for and not on another near by.
    /// </summary>
    const float Level = 0.15f;
    const int Directions = 64;
    /// <summary>A band's rings of spots; the way off's grid step, and how much farther from the place than the spot it leads (units): 10, 3 and 200 m.</summary>
    const float Ring = 100, Stride = 30, Leaving = 2000;

    /// <summary>
    /// The spots for a vehicle of <paramref name="width"/> by <paramref name="length"/> at a place in <paramref name="middle"/>, at most
    /// <paramref name="most"/> of them and the best first: beyond the outermost building of <paramref name="place"/> (<see cref="Bands"/>),
    /// clear of every one of <paramref name="blocks"/>, on open, gentle, dry ground with a way off that leads farther out. In each band the side
    /// towards <paramref name="toward"/> comes first, then round to the far one. <paramref name="turn"/> and <paramref name="step"/>, 0 to 1,
    /// are the dice: they turn the directions and move the rings. Empty: there is no such ground.
    /// </summary>
    public static List<Vector2> Spots(Vector2 middle, IReadOnlyList<Block> place, IReadOnlyList<Block> blocks, Func<float, float, float> height,
        float water, float width, float length, Vector2 toward, float turn, float step, int most)
    {
        float outermost = 0;
        foreach (var block in place) outermost = MathF.Max(outermost, Vector2.Distance(middle, block.At) + block.Reach);

        float clear = length / 2 + Around;
        var side = toward - middle;
        float first = MathF.Atan2(side.Y, side.X) + (turn - 0.5f) * MathF.Tau / Directions;
        var spots = new List<Vector2>();
        for (int band = 0; band + 1 < Bands.Length && spots.Count < most; band++)
        for (int k = 0; k < Directions && spots.Count < most; k++)
        {
            // 0, 1, -1, 2, -2 and so on, in steps of a direction.
            int turned = (k + 1) / 2 * (k % 2 == 1 ? 1 : -1);
            float angle = first + turned * MathF.Tau / Directions;
            var way = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            for (float away = Bands[band] + step * Ring; away < Bands[band + 1] && spots.Count < most; away += Ring)
            {
                var at = middle + way * (outermost + away);
                if (!spots.Exists(s => Vector2.Distance(s, at) < Apart) && !Built(blocks, at, clear) && Open(height, water, at, clear)
                    && Stands(height, at, way, width, length) && WayOff(middle, blocks, height, water, at))
                    spots.Add(at);
            }
        }

        return spots;
    }

    static bool Built(IReadOnlyList<Block> blocks, Vector2 at, float clear)
    {
        foreach (var block in blocks)
            if (Vector2.DistanceSquared(at, block.At) < (block.Reach + clear) * (block.Reach + clear)) return true;

        return false;
    }

    static float Rise(float degrees, float run) => MathF.Tan(degrees * MathF.PI / 180) * run;

    /// <summary>
    /// Dry, and over a square reaching <paramref name="clear"/> round: sloping no more than <see cref="Gentle"/>, nowhere <see cref="Bump"/> off
    /// that slope (the plane through a 5 by 5 grid of the heights).
    /// </summary>
    static bool Open(Func<float, float, float> height, float water, Vector2 at, float clear)
    {
        float step = clear / 2, mean = 0, east = 0, north = 0;
        Span<float> heights = stackalloc float[25];
        for (int i = 0; i < 25; i++)
        {
            float h = height(at.X + (i % 5 - 2) * step, at.Y + (i / 5 - 2) * step);
            if (h < water) return false;

            heights[i] = h;
            mean += h / 25;
            // The sum of the squares of -2 to 2, over five rows, is 50.
            east += (i % 5 - 2) * h / (50 * step);
            north += (i / 5 - 2) * h / (50 * step);
        }

        if (east * east + north * north > Rise(Gentle, 1) * Rise(Gentle, 1)) return false;

        for (int i = 0; i < 25; i++)
            if (MathF.Abs(heights[i] - mean - (i % 5 - 2) * step * east - (i / 5 - 2) * step * north) > Bump) return false;

        return true;
    }

    /// <summary>Level enough under a vehicle whose nose points <paramref name="way"/> (<see cref="Level"/>).</summary>
    static bool Stands(Func<float, float, float> height, Vector2 at, Vector2 way, float width, float length)
    {
        Vector2 along = way * (length / 2), across = new Vector2(way.Y, -way.X) * (width / 2);
        float low = float.MaxValue, high = float.MinValue;
        foreach (var corner in (ReadOnlySpan<Vector2>)[at + along + across, at + along - across, at - along + across, at - along - across])
        {
            float h = height(corner.X, corner.Y);
            (low, high) = (MathF.Min(low, h), MathF.Max(high, h));
        }

        return high - low <= Level * length;
    }

    /// <summary>
    /// Whether dry ground no steeper than <see cref="Drivable"/>, clear of buildings, leads from <paramref name="from"/> to
    /// <see cref="Leaving"/> farther from the place: not a shelf on a hillside, a hollow or a yard shut by walls.
    /// </summary>
    static bool WayOff(Vector2 middle, IReadOnlyList<Block> blocks, Func<float, float, float> height, float water, Vector2 from)
    {
        float far = Vector2.Distance(middle, from) + Leaving, most = Rise(Drivable, Stride);
        int span = (int)(Leaving * 2 / Stride), wide = span * 2 + 1;
        var seen = new bool[wide * wide];
        var next = new Queue<(int X, int Z, float Height)>();
        seen[span * wide + span] = true;
        next.Enqueue((0, 0, height(from.X, from.Y)));
        while (next.TryDequeue(out var cell))
        {
            foreach (var (dx, dz) in (ReadOnlySpan<(int, int)>)[(1, 0), (0, 1), (-1, 0), (0, -1)])
            {
                int x = cell.X + dx, z = cell.Z + dz;
                if (Math.Abs(x) > span || Math.Abs(z) > span || seen[(z + span) * wide + x + span]) continue;

                var at = from + new Vector2(x, z) * Stride;
                float h = height(at.X, at.Y);
                if (h < water || MathF.Abs(h - cell.Height) > most || Built(blocks, at, Stride / 2)) continue;

                if (Vector2.Distance(middle, at) >= far) return true;

                seen[(z + span) * wide + x + span] = true;
                next.Enqueue((x, z, h));
            }
        }

        return false;
    }
}
