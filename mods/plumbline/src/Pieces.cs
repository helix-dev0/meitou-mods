using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Game;
using Meitou.Game.Building;

namespace Plumbline;

/// <summary>How a kind of piece stands on open ground.</summary>
enum Stance
{
    /// <summary>Buildings, and tall or walkable pieces: upright, leaning only where the game refuses it level.</summary>
    Level,
    /// <summary>Everything else, low and wide or small: all the way to the slope.</summary>
    Flush,
    /// <summary>Turrets and pieces that snap: the game's own rule, upright.</summary>
    Own,
    /// <summary>Walls, left alone.</summary>
    Wall,
}

/// <summary>Where a piece stands: its transform, the floor under it, on a raised walkway or not, and the height it would rest at.</summary>
readonly record struct Spot(Vector3 Position, Quaternion Rotation, GhostFloor? On, bool Deck, float Rest);

/// <summary>The rules for where a moved piece stands, shared by the gizmo drag and the level switch.</summary>
static class Pieces
{
    /// <summary>The game's gap between a hanging piece and its ceiling (BuildMode.CeilingHang).</summary>
    const float CeilingHang = 1;

    #region Level or flush

    /// <summary>
    /// A piece is tall when its meshes stand at least this high and at least this share of their widest side: masts, towers, silos, statues and
    /// lamp posts, and none of the game's mines, processors, tents or farms.
    /// </summary>
    const float TallHeight = 55, TallShape = 0.9f;

    /// <summary>A pole or post is this many times as high as its widest side or more: the torch posts, however short.</summary>
    const float PoleShape = 4;

    /// <summary>A walkable piece is a raised one (a deck, walkway or platform) when its record says it is at least this high.</summary>
    const float DeckHeight = 100;

    /// <summary>A walkable piece's <c>path mode</c>.</summary>
    const int Walkable = 3;

    /// <summary>What the shape rule misses, by record: the Holy Sinner Torch is a torch to stand upright, and its meshes measure 22 high by 33 wide.</summary>
    static readonly string[] AlsoLevel = ["42310-Newwworld.mod"];

    static readonly Dictionary<string, Stance> s_stances = new(StringComparer.Ordinal);

    /// <summary>The build mode last seen, for the meshes the shape rule measures.</summary>
    public static BuildMode? Build;

    public static Stance StanceOf(BuildingBuildData b)
    {
        if (s_stances.TryGetValue(b.Id, out var known)) return known;

        var stance = b.LinksTogether ? Stance.Wall
            : PlacementCheck.SnappingGhost(b) ? Stance.Own
            : b.HasInterior || Raised(b) || AlsoLevel.Contains(b.Id) ? Stance.Level
            : Stance.Flush;

        // Without meshes to measure yet, the answer is not kept.
        if (stance == Stance.Flush && !b.MatchSlope)
        {
            if (Build?.Services is null) return stance;
            var size = Build.BoundsSizeOf(b) * b.Scale;
            float wide = MathF.Max(size.X, size.Z);
            // Indoor-only furniture and what hangs from a ceiling are left flush; the torch posts are furniture both in and out.
            bool pole = size.Y >= PoleShape * wide && !b.CeilingPlacement && !(b.IsInteriorFurniture && !b.IsExteriorFurniture);
            if (pole || size.Y >= TallHeight && size.Y >= TallShape * wide) stance = Stance.Level;
        }
        s_stances[b.Id] = stance;
        return stance;
    }

    static bool Raised(BuildingBuildData b) => b.PathMode == Walkable && !b.IsInteriorFurniture && b.BuildingHeight >= DeckHeight;

    #endregion

    public static Quaternion Upright(float yaw) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);

    /// <summary>A rotation's turn about the world's up once its tilt is taken off, as <see cref="Lean"/> puts them together.</summary>
    public static float YawOf(Quaternion rotation)
    {
        var up = Vector3.Normalize(Vector3.Transform(Vector3.UnitY, rotation));
        var tilt = Tilt(up, MathF.Acos(Math.Clamp(up.Y, -1, 1)));
        var turn = Quaternion.Inverse(tilt) * rotation;
        return 2 * MathF.Atan2(turn.Y, turn.W);
    }

    static Quaternion Tilt(Vector3 normal, float angle)
    {
        var axis = Vector3.Cross(Vector3.UnitY, normal);
        return axis.LengthSquared() < 1e-10f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), angle);
    }

    /// <summary>The game's own ghost turn (BuildMode.GhostTilt): <paramref name="share"/> of the way to the surface, never past the slope limit.</summary>
    public static Quaternion Lean(Vector3 normal, float share, float maxSlope, float yaw)
    {
        float angle = MathF.Acos(Math.Clamp(normal.Y, -1, 1)) * share;
        if (maxSlope > 0) angle = MathF.Min(angle, maxSlope * MathF.PI / 180);
        return Quaternion.Normalize(Tilt(normal, angle) * Upright(yaw));
    }

    /// <summary>
    /// Stands <paramref name="b"/> at <paramref name="at"/> (its height is ignored): on the floor or walkway found going down from
    /// <paramref name="probeY"/>, else on the ground, tilted for that surface and settled there; <paramref name="raised"/> units above.
    /// </summary>
    /// <param name="indoors">Whether the piece may stand on floors and walkways (furniture and outdoor pieces); buildings only take the ground.</param>
    /// <param name="share">How far toward the slope on open ground; null takes the kind's own.</param>
    public static Spot Stand(PlayerInterface player, BuildServices host, BuildingBuildData b, Vector3 at, float probeY, float reach, bool indoors,
        float yaw, float raised, float? share, string? self)
    {
        float ground = player.Ground(at.X, at.Z), y = ground;
        GhostFloor? on = null;
        bool deck = false;
        if (indoors)
        {
            var probe = new Vector3(at.X, probeY + 8, at.Z);
            if (host.Placement.FloorAlong(probe, -Vector3.UnitY, reach) is { } floor && !(self is not null && floor.Floor.Parent == self))
            {
                on = floor.Floor;
                y = b.CeilingPlacement && on.Ceiling is { } ceiling ? ceiling - CeilingHang : floor.Position.Y;
            }
            else if (player.Picking.SurfaceMoveHit?.Invoke(probe, -Vector3.UnitY, MathF.Max(reach, probe.Y - ground + 4)) is { } top && top.Y <= probe.Y)
            {
                deck = true;
                y = top.Y;
            }
        }

        var position = new Vector3(at.X, y, at.Z);
        var stance = StanceOf(b);
        var box = host.Placement.Footprint(b.Id)?.Bounds ?? (new Vector2(-4), new Vector2(4));
        Quaternion rotation;
        if (stance == Stance.Own || deck) rotation = Upright(yaw);
        else if (on is not null) rotation = Lean(on.Normal ?? Vector3.UnitY, 1, b.MaxSlope, yaw);
        else
        {
            float toward = share ?? (Switch.Level(b) ? 0 : 1);
            var normal = toward == 0 ? Vector3.UnitY : PlacementCheck.GroundNormal(host.Placement.Ground, new(at.X, at.Z), yaw, box);
            rotation = Lean(normal, toward, b.MaxSlope, yaw);
        }
        rotation = BuildMode.FloorTurn(player.Session.CurrentSnapshot, position, yaw, player.Picking.CarrierHidden) ?? rotation;

        // The nudge the game gives a ghost on open ground, asked for with no lift, so none is carried from where the piece was.
        if (on is null && !deck && !b.CeilingPlacement
            && PlacementCheck.Settle(new PlacementQuery(b, position, rotation, yaw, 0, host.PartsAt(b.Id, position), [], [], [], [], "",
                host.Placement)) is { } settled)
        {
            position.Y += settled.Step;
        }

        return new(position with { Y = position.Y + raised }, rotation, on, deck, position.Y);
    }

    /// <summary>
    /// The surface under the cursor, in the ghost's order: a floor at or below the viewed one, else a walkway, else the ground. Floors of
    /// <paramref name="self"/>, the piece in hand, are passed over.
    /// </summary>
    public static Vector3? Cursor(PlayerInterface player, BuildServices host, (Vector3 Origin, Vector3 Direction) ray, bool indoors, string? self)
    {
        var terrain = player.Picking.GroundHit(ray.Origin, ray.Direction);
        if (!indoors) return terrain;

        float reach = player.Picking.FloorReach(ray.Origin, ray.Direction, terrain);
        if (host.Placement.FloorAlong(ray.Origin, ray.Direction, reach) is { } floor && !(self is not null && floor.Floor.Parent == self))
            return floor.Position;

        float length = terrain is { } t ? Vector3.Distance(ray.Origin, t) : reach;
        return player.Picking.SurfaceMoveHit?.Invoke(ray.Origin, ray.Direction, length) ?? terrain;
    }
}
