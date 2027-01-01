using System.Numerics;
using HarmonyLib;
using Meitou.Data.Gameplay.Construction;
using Meitou.Game;
using Meitou.Game.Building;
using Meitou.Simulation.Construction;

namespace Plumbline;

/// <summary>
/// The gizmo's centre handle and its two flat arrows: the piece stays on the floor or ground under it, at that surface's tilt, kept as high above
/// it as the player raised it. The centre follows the cursor onto other floors; the arrows stay on the floor the drag began on.
/// </summary>
static class Drag
{
    /// <summary>A click that moves the cursor no further than this (pixels) and meets the same height moves nothing.</summary>
    const float Still = 3, SameHeight = 4;
    /// <summary>A height above the surface smaller than this is the ground's own noise, not something the player raised.</summary>
    const float Noise = 1;

    static bool s_ours, s_armed, s_indoors, s_left;
    static Vector2 s_grab, s_mouse;
    static Vector3 s_axis;
    static float s_yaw, s_turn, s_raised, s_surface, s_cursor, s_param;
    /// <summary>The floor or walkway a lowered piece began the drag on.</summary>
    static (string?, int)? s_began;

    public sealed record Ending(bool Committed, GizmoAxis Axis, QueuedGhost? Original, int Queued, string? Site);

    /// <summary>Build mode was opened or closed: no drag goes on.</summary>
    public static void Reset() => s_ours = s_left = false;

    /// <summary>The object's own axes, chosen on the actions plate; Meitou 0.56.0 on, so looked up.</summary>
    static readonly Func<BuildGizmo, bool>? s_localAxis =
        AccessTools.PropertyGetter(typeof(BuildGizmo), "LocalAxis")?.CreateDelegate<Func<BuildGizmo, bool>>();

    static bool Local(BuildGizmo gizmo) => s_localAxis?.Invoke(gizmo) == true;

    static bool Flat(GizmoAxis axis) => axis is GizmoAxis.XZ or GizmoAxis.X or GizmoAxis.Z;

    public static void Begin(BuildGizmo gizmo, BuildMode build, GizmoAxis axis, Vector2 mouse)
    {
        s_ours = s_armed = s_left = Switch.Changed = false;
        s_turn = 0;
        var player = Patches.Player(build);
        if (!Mod.On || player.LevelEditorPanel.LevelBuild || !Flat(axis) || gizmo.SelectedLevelKey is not null || build.Services is not { } host)
            return;
        if (gizmo.TargetInfo(build) is not { } info || info.Data.LinksTogether || player.Ray(mouse) is not { } ray) return;

        Switch.Holding(info.Data.Id);
        var origin = info.Position;
        s_indoors = BuildGizmo.IsFurnitureRecord(info.Data, info.Parent);
        s_yaw = Pieces.YawOf(info.Rotation);
        s_raised = Raised(gizmo, build, origin);
        s_surface = Surface(host, info.Data, origin, s_raised, s_indoors, gizmo.SelectedSiteId);
        s_began = s_raised < 0
            ? Storey(Pieces.Stand(player, host, info.Data, origin, origin.Y - s_raised, 24, s_indoors, s_yaw, 0, null, gizmo.SelectedSiteId))
            : null;
        if (Pieces.Cursor(player, host, ray, s_indoors, gizmo.SelectedSiteId) is not { } under) return;

        s_grab = new(origin.X - under.X, origin.Z - under.Z);
        s_cursor = under.Y;
        s_mouse = mouse;
        if (axis != GizmoAxis.XZ)
        {
            var along = gizmo.AxisVector(axis) with { Y = 0 };
            if (along.LengthSquared() < 1e-6f) return;
            s_axis = Vector3.Normalize(along);
            s_param = BuildGizmo.ClosestParamOnAxis(origin, s_axis, ray.Origin, ray.Direction);
        }
        s_ours = true;
    }

    /// <summary>What the player raised the selected piece by: a queued one carries it, a built one is looked up where it stands.</summary>
    public static float Raised(BuildGizmo gizmo, BuildMode build, Vector3 origin)
    {
        if (gizmo.SelectedSiteId is not { } id)
        {
            int i = gizmo.SelectedQueuedIndex;
            return i >= 0 && i < build.BuildQueue.Count ? build.BuildQueue[i].GizmoSurfaceOffset ?? 0 : 0;
        }
        return Memory.Raised(id, origin);
    }

    /// <summary>The height the arrows look for a floor from: the floor under the piece, else where it would stand without the player's raise.</summary>
    static float Surface(BuildServices host, BuildingBuildData data, Vector3 origin, float raised, bool indoors, string? self)
    {
        if (data.CeilingPlacement) return origin.Y - raised - 16;
        // From above the floor however far the piece was lowered into it.
        if (indoors && host.Placement.FloorAlong(origin + new Vector3(0, 8 - MathF.Min(raised, 0), 0), -Vector3.UnitY, 96) is { } floor
            && !(self is not null && floor.Floor.Parent == self))
        {
            return floor.Position.Y;
        }
        return origin.Y - raised;
    }

    /// <summary>One step of a flat drag. False: not ours, the game's own runs.</summary>
    public static bool Move(BuildGizmo gizmo, BuildMode build, Vector2 mouse, bool precision, bool gridSnap)
    {
        var axis = gizmo.ActiveAxis;
        if (!s_ours || !Flat(axis) || !Mod.On) return false;

        var player = Patches.Player(build);
        if (build.Services is not { } host || player.Ray(mouse) is not { } ray || gizmo.TargetInfo(build) is not { } info) return true;
        if (Pieces.Cursor(player, host, ray, s_indoors, gizmo.SelectedSiteId) is not { } under) return true;
        if (!s_armed)
        {
            if (Vector2.Distance(mouse, s_mouse) <= Still && MathF.Abs(under.Y - s_cursor) <= SameHeight && s_turn == 0 && !Switch.Changed)
                return true;
            s_armed = true;
        }
        Switch.Changed = false;

        var origin = gizmo._dragOriginPos;
        // Shift turns with the wheel, so it no longer slows the centre handle; Precision still does.
        if (axis == GizmoAxis.XZ) precision = gizmo.PrecisionToggled;
        var next = Wanted(gizmo, ray, under, axis, precision, gridSnap);
        float probe = axis == GizmoAxis.XZ ? under.Y : s_surface;

        bool limited = player.BuildMovesLimited, past = false;
        if (limited && !s_indoors && gizmo.MoveLimitOrigin(build) is { } anchor)
        {
            float most = MathF.Max(2f, MathF.Max(info.BoundsSize.X, info.BoundsSize.Z) * 0.5f);
            var away = new Vector2(next.X - anchor.X, next.Z - anchor.Z);
            if (away.Length() > most)
            {
                away *= most / away.Length();
                (next.X, next.Z, past) = (anchor.X + away.X, anchor.Z + away.Y, true);
            }
        }

        var spot = Pieces.Stand(player, host, info.Data, next, probe, 24, s_indoors, s_yaw + s_turn, s_raised, null, gizmo.SelectedSiteId);
        // A lowered piece brought onto a floor or walkway it did not begin on would sink into it: from here on it stands on the surface.
        if (s_raised < 0 && Storey(spot) is { } storey && storey != s_began)
        {
            s_raised = 0;
            spot = Pieces.Stand(player, host, info.Data, next, probe, 24, s_indoors, s_yaw + s_turn, 0, null, gizmo.SelectedSiteId);
        }
        var (position, rotation) = (spot.Position, spot.Rotation);
        if (limited)
        {
            bool clamped;
            position = s_indoors
                ? BuildGizmo.ClampFurnitureY(position, spot.Rest, info.BoundsSize, out clamped)
                : gizmo.ClampToMoveLimit(build, position, info.Data, info.Parent, info.BoundsSize, out clamped);
            past |= clamped;
        }

        var joined = axis == GizmoAxis.XZ && !precision
            ? build.GizmoSocket(info.Data, position, rotation, info.Parent, info.Floor, gizmo.SelectedSiteId, gizmo.SelectedQueuedIndex)
            : null;
        if (joined is { } joint)
        {
            gizmo.ClampToMoveLimit(build, joint.Query.Position, info.Data, info.Parent, info.BoundsSize, out bool beyond);
            if (beyond) joined = null;
            else (position, rotation, past) = (joint.Query.Position, joint.Query.Rotation, false);
        }

        gizmo.MoveLimitReached = past;
        gizmo.DragDeltaVector = position - origin;
        gizmo.DragDeltaUnits = axis == GizmoAxis.XZ
            ? new Vector2(position.X - origin.X, position.Z - origin.Z).Length()
            : Vector3.Dot(position - origin, s_axis);
        (gizmo.DragPosition, gizmo.DragRotation) = (position, rotation);
        Judge(gizmo, build, info.Data, info.Parent, info.Floor, joined, spot);

        if (joined is null)
            LeanToFit(gizmo, build, player, host, info.Data, info.Parent, info.Floor, spot, next, probe, s_indoors, s_yaw + s_turn, s_raised);
        return true;
    }

    /// <summary>The floor or walkway a spot is on (every walkway as one); null on the ground.</summary>
    static (string?, int)? Storey(Spot spot) => spot.On is { } on ? (on.Parent, on.Floor) : spot.Deck ? (null, -1) : null;

    /// <summary>A level piece refused as not level leans the least that fits, up to 20%, as the new piece's ghost does.</summary>
    public static void LeanToFit(BuildGizmo gizmo, BuildMode build, PlayerInterface player, BuildServices host, BuildingBuildData data,
        string? parent, int floor, Spot spot, Vector3 at, float probe, bool indoors, float yaw, float raised)
    {
        if (spot.On is not null || spot.Deck || gizmo.DragFailure != PlacementFailure.NotLevel || Pieces.StanceOf(data) != Stance.Level
            || !Switch.Level(data))
            return;

        foreach (float share in (ReadOnlySpan<float>)[0.05f, 0.10f, 0.15f, 0.20f, 0f])
        {
            var leant = Pieces.Stand(player, host, data, at, probe, 24, indoors, yaw, raised, share, gizmo.SelectedSiteId);
            (gizmo.DragPosition, gizmo.DragRotation) = (leant.Position, leant.Rotation);
            Judge(gizmo, build, data, parent, floor, null, leant);
            if (gizmo.DragFailure != PlacementFailure.NotLevel) break;
        }
    }

    /// <summary>Where the cursor asks for the piece, before it is stood on anything.</summary>
    static Vector3 Wanted(BuildGizmo gizmo, (Vector3 Origin, Vector3 Direction) ray, Vector3 under, GizmoAxis axis, bool precision, bool gridSnap)
    {
        var origin = gizmo._dragOriginPos;
        float scale = precision ? BuildGizmo.PrecisionScale : 1, step = gizmo.GridStepFor(origin, precision);
        Vector3 next;
        if (axis == GizmoAxis.XZ)
        {
            var delta = new Vector3(under.X + s_grab.X - origin.X, 0, under.Z + s_grab.Y - origin.Z) * scale;
            if (gridSnap && Local(gizmo))
            {
                var flatX = Vector3.Normalize(gizmo.AxisVector(GizmoAxis.X) with { Y = 0 });
                var flatZ = Vector3.Normalize(gizmo.AxisVector(GizmoAxis.Z) with { Y = 0 });
                delta = flatX * BuildGrid.SnapAxis(Vector3.Dot(delta, flatX), step) + flatZ * BuildGrid.SnapAxis(Vector3.Dot(delta, flatZ), step);
            }
            next = origin + delta;
        }
        else
        {
            float delta = (BuildGizmo.ClosestParamOnAxis(origin, s_axis, ray.Origin, ray.Direction) - s_param) * scale;
            if (gridSnap && Local(gizmo)) delta = BuildGrid.SnapAxis(delta, step);
            next = origin + s_axis * delta;
        }
        return gridSnap && !Local(gizmo) ? gizmo._dragGrid.Snap(next, step, axis) : next;
    }

    /// <summary>
    /// The game's judgement of the dragged transform; where it took another floor than the piece stands on (a hanging piece, a walkway), it is
    /// judged again on ours. A queued piece taken outdoors leaves its building.
    /// </summary>
    public static void Judge(BuildGizmo gizmo, BuildMode build, BuildingBuildData data, string? parent, int floor, SocketSnap.SnapResult? joined,
        Spot spot)
    {
        gizmo.JudgeDrag(build, data, parent, floor, joined);
        bool indoors = BuildGizmo.IsFurnitureRecord(data, parent);
        if (joined is null && indoors && build.Services is { } host
            && (spot.Deck || spot.On is not null && (gizmo._dragFloor?.Parent != spot.On.Parent || gizmo._dragFloor?.Floor != spot.On.Floor)))
        {
            var query = build.GizmoQuery(host, data, gizmo.DragPosition, gizmo.DragRotation, parent, floor, gizmo.SelectedSiteId,
                gizmo.SelectedQueuedIndex);
            query = build.AtJoints(query with { On = spot.On, Floor = spot.On?.Floor ?? floor, Surface = spot.Deck ? spot.Rest : null });
            gizmo.DragFailure = PlacementCheck.Evaluate(query, out var refusal);
            gizmo.DragRefusal = refusal;
            gizmo._dragFloor = spot.On;
            if (spot.On is not null && gizmo.SelectedQueuedIndex >= 0)
                build.ReplaceQueuedTransform(gizmo.SelectedQueuedIndex, gizmo.DragPosition, gizmo.DragRotation, spot.On, gizmo._dragHull);
        }

        // Off every floor: it belongs to no building, as a piece newly built there.
        s_left = s_indoors && spot.On is null && gizmo._dragFloor is null;
        int i = gizmo.SelectedQueuedIndex;
        if (s_left && i >= 0 && i < build.BuildQueue.Count && build.BuildQueue[i].Parent is not null)
            build.BuildQueue[i] = build.BuildQueue[i] with { Parent = null, Floor = 0, Outside = false };
    }

    /// <summary>The move command for a built piece taken out of its building; the game's own would name the old one. False: the game's runs.</summary>
    public static bool LeaveBuilding(BuildGizmo gizmo, BuildMode build, BuildingSnapshot site, bool yAdjusted, ref string sound)
    {
        if (!s_left || !s_ours || site.Parent is null || build.DataOf(site.Record) is not { } data || !BuildGizmo.IsFurnitureRecord(data, site.Parent))
            return false;

        if (yAdjusted) gizmo._siteYAdjusted.Add(site.Id);
        build.RecordSiteMove(site.Id, site.Position, site.Rotation, site.Floor, site.Parent, site.Outside,
            gizmo.DragPosition, gizmo.DragRotation, 0, null, false);
        var player = Patches.Player(build);
        player.Say(new MoveBuilding(site.Id, gizmo.DragPosition, gizmo.DragRotation, 0, null, false) { Tick = player.Session.CommandTick });
        sound = "Outdoors";
        return true;
    }

    public static Ending? Before(BuildGizmo gizmo, BuildMode build, bool cancel)
    {
        if (!Mod.On || !gizmo.Dragging || Patches.Player(build).LevelEditorPanel.LevelBuild) return null;
        if (!s_ours && gizmo.ActiveAxis != GizmoAxis.Y) return null;

        return new(!cancel && gizmo.DragFailure == PlacementFailure.None, gizmo.ActiveAxis, gizmo._dragOriginGhost, gizmo.SelectedQueuedIndex,
            gizmo.SelectedSiteId);
    }

    /// <summary>Keeps what the piece is raised by; a queued piece put back gets its building back too.</summary>
    public static void After(BuildGizmo gizmo, BuildMode build, Ending end)
    {
        s_ours = s_left = false;
        bool queued = end.Queued >= 0 && end.Queued < build.BuildQueue.Count;
        if (!end.Committed)
        {
            if (queued && end.Original is not null) build.BuildQueue[end.Queued] = end.Original;
            return;
        }

        float raised = s_raised;
        if (end.Axis == GizmoAxis.Y)
        {
            // Only a height the player actually moved is theirs.
            if (MathF.Abs(gizmo.DragPosition.Y - gizmo._dragOriginPos.Y) < 0.01f) return;
            var player = Patches.Player(build);
            if (build.Services is not { } host || gizmo.TargetInfo(build) is not { } info) return;
            var at = gizmo.DragPosition;
            var spot = Pieces.Stand(player, host, info.Data, at, at.Y, 48, BuildGizmo.IsFurnitureRecord(info.Data, info.Parent),
                Pieces.YawOf(gizmo.DragRotation), 0, null, end.Site);
            raised = MathF.Abs(at.Y - spot.Rest) < Noise ? 0 : at.Y - spot.Rest;
        }

        if (end.Site is { } site) Memory.Keep(site, gizmo.DragPosition, raised);
        else if (queued) build.BuildQueue[end.Queued] = build.BuildQueue[end.Queued] with { GizmoSurfaceOffset = raised };
    }

    /// <summary>The height keys' share of a nudge about to be committed on a queued piece (the game nudges no built piece's height).</summary>
    public static (int Queued, float By) Nudged(BuildGizmo gizmo)
    {
        float by = gizmo.DragPosition.Y - gizmo._dragOriginPos.Y;
        return Mod.On && gizmo._nudging && by != 0 && gizmo.DragFailure == PlacementFailure.None && gizmo.SelectedSiteId is null
            ? (gizmo.SelectedQueuedIndex, by)
            : (-1, 0);
    }

    public static void KeepNudge(BuildMode build, int queued, float by)
    {
        if (queued >= build.BuildQueue.Count) return;

        var ghost = build.BuildQueue[queued];
        build.BuildQueue[queued] = ghost with { GizmoSurfaceOffset = (ghost.GizmoSurfaceOffset ?? 0) + by };
    }

    /// <summary>The wheel turned the piece during a drag.</summary>
    public static void Turned(BuildGizmo gizmo, BuildMode build, float angle)
    {
        var axis = gizmo.ActiveAxis;
        if (s_ours && Flat(axis))
        {
            s_turn += angle;
        }
        else if (axis == GizmoAxis.Yaw)
        {
            gizmo._dragRawAngle += angle;
        }
        else if (axis == GizmoAxis.Y && gizmo.TargetInfo(build) is { } info)
        {
            gizmo.DragRotation = Quaternion.Normalize(gizmo.DragRotation * Pieces.Upright(angle));
            gizmo.JudgeDrag(build, info.Data, info.Parent, info.Floor);
        }
    }
}
