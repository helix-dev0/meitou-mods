using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Data.Gameplay.Construction;
using Meitou.Game.Building;
using Meitou.Simulation.Construction;

namespace Wallwright;

using Checked = (WallPiece Piece, PlacementFailure Failure, Vector2[]? Hull, string? Refusal);
using Line = (BuildingBuildData Master, Vector3 Start, WallSnap? StartSnap, bool Reversed);

/// <summary>
/// The patches on the game's wall tool (Meitou.Game.Building.BuildMode, internal, by name). Runs on the interface's thread.
/// </summary>
static partial class Tool
{
    /// <summary>The server drops a whole order of more buildings than this (CommandGuards.MaxPlans).</summary>
    const int MaxPlans = 64;
    /// <summary>How near a joint (on the ground plane) a wall and a piece of the line must come to be let through each other.</summary>
    const float JointReach = 120;

    static readonly Type Mode = AccessTools.TypeByName("Meitou.Game.Building.BuildMode") ?? throw new TypeLoadException("BuildMode");
    static readonly Type Player = AccessTools.TypeByName("Meitou.Game.PlayerInterface") ?? throw new TypeLoadException("PlayerInterface");
    static readonly FieldInfo Active = Field(Mode, "Active"), PlayerField = Field(Mode, "<player>P");

    public static WallSettings Settings = new();
    public static Action<string, object> Keep = (_, _) => { };

    /// <summary>What BeforeClick tells AfterClick of a click that starts a line.</summary>
    const int Begins = -2;

    static Members? s_members;
    static (Vector3 Start, Vector3 End, WallSnap? EndSnap)? s_curve;

    /// <summary>The line under the cursor; null when none is laid or the game lays it.</summary>
    public static Plan? Current { get; private set; }

    #region Members

    static FieldInfo Field(Type type, string name) => AccessTools.Field(type, name) ?? throw new MissingFieldException(type.Name, name);

    static MethodInfo Method(Type type, string name, params Type[]? parameters) =>
        AccessTools.DeclaredMethod(type, name, parameters is { Length: 0 } ? null : parameters) ?? throw new MissingMethodException(type.Name, name);

    static MethodInfo Getter(Type type, string name) => AccessTools.PropertyGetter(type, name) ?? throw new MissingMemberException(type.Name, name);

    static readonly MethodInfo Check = Method(Mode, "CheckWallPiece"), Data = Method(Mode, "BuildData"), Links = Method(Mode, "WallLinks"),
        Unlocked = Method(Mode, "Unlocked"), Holding = Method(Mode, "CurrentBuilding"), Bounds = Method(Mode, "GhostBoundsSize"),
        Say = Method(Player, "Say"), Notice = Method(Player, "Notice"), Session = Getter(Player, "Session"), Editor = Getter(Player, "LevelEditorPanel"),
        Building = Getter(Player, "Build");
    static readonly FieldInfo LevelBuild = Field(Editor.ReturnType, "LevelBuild");
    static readonly MethodInfo RayAt = Method(Player, "Ray", typeof(Vector2)), Snapshot = Getter(Session.ReturnType, "CurrentSnapshot");
    static readonly FieldInfo Mouse = Field(Player, "Mouse"), LineField = Field(Mode, "WallLine");

    /// <summary>One build mode's private methods, bound once: joining another server makes a new one.</summary>
    sealed class Members(object mode)
    {
        public readonly object Mode = mode, Player = PlayerField.GetValue(mode)!;
        public readonly Func<BuildServices, WallPiece, bool, Func<string, Vector3, Quaternion, bool>, Checked> Check =
            Tool.Check.CreateDelegate<Func<BuildServices, WallPiece, bool, Func<string, Vector3, Quaternion, bool>, Checked>>(mode);
        public readonly Func<string, BuildingBuildData?> Data = Tool.Data.CreateDelegate<Func<string, BuildingBuildData?>>(mode);
        public readonly Func<Vector3, List<WallLink>> Links = Tool.Links.CreateDelegate<Func<Vector3, List<WallLink>>>(mode);
        public readonly Func<IReadOnlySet<string>> Unlocked = Tool.Unlocked.CreateDelegate<Func<IReadOnlySet<string>>>(mode);
        public readonly Func<BuildingBuildData?> Holding = Tool.Holding.CreateDelegate<Func<BuildingBuildData?>>(mode);
        public readonly Func<BuildingBuildData, Vector3> Bounds = Tool.Bounds.CreateDelegate<Func<BuildingBuildData, Vector3>>(mode);
    }

    static Members Of(object mode) => s_members is { } m && m.Mode == mode ? m : s_members = new(mode);

    public static void Install(Harmony harmony)
    {
        // Every patch target is looked up before the first is patched, so a renamed one leaves the game's tool whole.
        var patches = new[]
        {
            (Method(Mode, "LayWall"), nameof(LayWall), null),
            (Method(Mode, "WallClick"), nameof(BeforeClick), nameof(AfterClick)),
            (Method(Mode, "WallCancel"), nameof(Cancel), null),
            (Links, null, (string?)nameof(AfterLinks)),
            (Method(Mode, "SnapToWall"), nameof(SnapToWall), nameof(AfterSnapToWall)),
            (Method(Mode, "GhostTilt"), nameof(Upright), null),
            (Method(Mode, "SnapToTarget"), null, nameof(AfterSnapToTarget)),
            (Method(Mode, "PlaceGhost"), nameof(BeforeGhost), nameof(AfterGhost)),
            (Method(Mode, "QueueGhost"), nameof(BeforeQueue), nameof(AfterQueue)),
            (Method(Mode, "BuildConfirm"), nameof(Confirm), null),
        };
        _ = Getter(Session.ReturnType, "CommandTick");
        _ = LevelBuild;
        foreach (var (target, before, after) in patches)
            harmony.Patch(target, before is null ? null : new HarmonyMethod(typeof(Tool), before), after is null ? null : new HarmonyMethod(typeof(Tool), after));
    }

    #endregion

    #region What the player sees and presses

    /// <summary>The wall held in build mode of <paramref name="player"/>; null when none is.</summary>
    public static BuildingBuildData? Held(object player) =>
        Building.Invoke(player, null) is { } mode && Active.GetValue(mode) is true && Of(mode).Holding() is { LinksTogether: true } wall ? wall : null;

    public static void Toggle(string key)
    {
        if (s_members is not { } m || Active.GetValue(m.Mode) is not true || m.Holding() is not { } held) return;
        if (!held.LinksTogether && !(key == nameof(WallSettings.Join) && IsRamp(m, held))) return;

        if (key == Flip)
        {
            Turn(m);
            return;
        }
        bool on = key switch { nameof(WallSettings.Level) => !Settings.Level, nameof(WallSettings.Curve) => !Settings.Curve, _ => !Settings.Join };
        Keep(key, on);
        s_curve = null;
        string what = key switch { nameof(WallSettings.Level) => "Level walls", nameof(WallSettings.Curve) => "Curved walls", _ => "Join walls" };
        Notice.Invoke(m.Player, [$"{what}: {(on ? "on" : "off")}", false, null]);
    }

    #endregion

    #region Laying a line

    /// <summary>
    /// Before BuildMode.GhostTilt: a gate or tower placed by itself stands upright, so the level walls off its two sides are at one height. The game
    /// leans it with the ground.
    /// </summary>
    static void Upright(BuildingBuildData building, ref bool level) => level |= Settings.Level && building is { LinksTogether: true, LinkType: Layout.Single };

    static Shape ShapeOf(BuildServices host, string id, float height)
    {
        if (host.Placement.Footprint(id) is not { } f) return new(0, height, -10, 10);
        var (min, max) = f.Bounds;
        return new(f.YMin, f.YMax, min.X, max.X);
    }

    /// <summary>In place of BuildMode.LayWall: the line from its start to the cursor, each piece checked by the game.</summary>
    static bool LayWall(object __instance, BuildServices host, Line line, Vector3 hit, List<Checked> ___WallPieces, ref WallSnap? ____wallEndSnap,
        ref Vector3 ____wallEnd, float ____ghostLift)
    {
        Current = null;
        var m = Of(__instance);
        if (s_curve is { } old && (old.Start != line.Start || !Settings.Curve)) s_curve = null;

        // The curve's end is fixed by its click; before that, the cursor's or the wall end nearest to it.
        var end = hit with { Y = hit.Y + ____ghostLift };
        WallSnap? endSnap = null;
        if (s_curve is { } c) endSnap = c.EndSnap;
        else
        {
            s_endSide = null;
            if (Settings.Join) (endSnap, s_endSide) = EndNear(m, host, line, end);
        }
        end = s_curve?.End ?? endSnap?.Point ?? s_endSide?.Point ?? end;
        if (s_start is { } begun && begun.Start != line.Start) s_start = null;
        ____wallEndSnap = endSnap;
        ____wallEnd = end;

        List<WallPiece> pieces;
        if (Settings.Level || s_curve is not null || s_endSide is not null)
        {
            var shape = ShapeOf(host, line.Master.Id, line.Master.BuildingHeight);
            var (from, to) = (line.Start, end);
            if (s_endSide is { } far && Flat(far.Point, line.Start) > 1) to = Into(far, line.Start, shape, line.Reversed);
            if (s_start is { } near && Flat(near.Of.Point, end) > 1) from = Into(near.Of, end, shape, !line.Reversed) with { Y = line.Start.Y };
            var middle = (line.Start + end) / 2;
            var plan = Layout.Lay(line.Master, m.Data, id => ShapeOf(host, id, line.Master.BuildingHeight), host.Placement.Ground,
                new Request(from, line.StartSnap, to, endSnap, line.Reversed)
                {
                    Bow = s_curve is null ? 0 : Vector3.Dot(hit - middle, Layout.Side(line.Start, end)), Lift = ____ghostLift, Level = Settings.Level, EndFixed = s_endSide is not null,
                });
            if (plan is null) return false;
            Current = plan;
            pieces = plan.Pieces;
        }
        else
        {
            // The game's own line. It expects the end of a line at the start of a wall, so a wall met at its other end is told the other way round.
            var told = endSnap is { } s && s.Code != 3 && (s.Code == 1) != line.Reversed ? s with { Direction = -s.Direction } : endSnap;
            pieces = WallLine.Layout(line.Master, m.Data, host.Placement.Ground, line.Start, line.StartSnap, end, told, line.Reversed);
        }

        var wide = ShapeOf(host, line.Master.Id, line.Master.BuildingHeight);
        bool available = m.Unlocked().Contains(line.Master.Id);
        foreach (var piece in pieces)
        {
            var judged = m.Check(host, piece, available, Passes(m, piece, wide.Right - wide.Left + 5, line.StartSnap is null ? null : line.Start, endSnap?.Point));
            if (judged.Failure == PlacementFailure.None && Current?.Problem is { } problem) judged = judged with { Failure = PlacementFailure.RefusedByMod, Refusal = problem };
            ___WallPieces.Add(judged);
        }
        return false;
    }

    /// <summary>
    /// What the line's end joins: the wall end the pointer is on, else the building's side it is on, else the free end or the joint nearest it on the
    /// ground, either way round; nothing at the line's own start.
    /// </summary>
    static (WallSnap?, Side?) EndNear(Members m, BuildServices host, Line line, Vector3 at)
    {
        var links = m.Links(at);
        var ray = Pointer(m);
        if (ray is { } eye && EndUnder(links, eye, line.Start) is { } seen) return (seen, null);
        if (line.Master.LinkType != Layout.Single && SideUnder(m, host.Placement, ray, at) is { } side && Facing(side, line.Start, host.Placement.Ground) is { } met) return (null, met);
        if (WallLine.Find(links, at) is not { } snap) return default;
        float back = Flat(snap.Point, line.Start);
        return back < 1 || snap.Code == 3 && back < WallLine.SnapRadius * 2 ? default : (snap, null);
    }

    /// <summary>
    /// What a piece of the line may overlap: connectors and wedges, as in the game, near a joined end the walls that meet there, foundations too, and
    /// at an end on a building's side that building.
    /// </summary>
    static Func<string, Vector3, Quaternion, bool> Passes(Members m, WallPiece piece, float thick, Vector3? start, Vector3? end)
    {
        var (a, b) = WallLine.Ends(piece.Data, piece.Position, piece.Rotation);
        bool atStart = start is { } s && ToSegment(s, a, b) < JointReach, atEnd = end is { } e && ToSegment(e, a, b) < JointReach;
        // Only what is within the wall's thickness of that place: at a slant the piece before the last one touches it too. A line through the building is
        // refused as before.
        var (from, to) = (s_start?.Of, s_endSide);
        if (from is { } f && ToSegment(f.Point, a, b) > thick) from = null;
        if (to is { } t && ToSegment(t.Point, a, b) > thick) to = null;
        return (record, position, rotation) =>
        {
            if (Same(from, record, position) || Same(to, record, position)) return true;
            if (m.Data(record) is not { LinksTogether: true } other) return false;
            if (other.LinkType is 1 or 2) return true;
            if (!atStart && !atEnd) return false;
            var (p, q) = WallLine.Ends(other, position, rotation);
            return atStart && ToSegment(start!.Value, p, q) < JointReach || atEnd && ToSegment(end!.Value, p, q) < JointReach;
        };
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    /// <summary>The distance on the ground plane from a point to the line between two others.</summary>
    static float ToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = new Vector2(b.X - a.X, b.Z - a.Z);
        var ap = new Vector2(p.X - a.X, p.Z - a.Z);
        float t = ab.LengthSquared() < 1e-6f ? 0 : Math.Clamp(Vector2.Dot(ap, ab) / ab.LengthSquared(), 0, 1);
        return (ap - ab * t).Length();
    }

    #endregion

    #region Clicks

    /// <summary>In a curve, the click after the start fixes the end; the next one takes the line.</summary>
    static bool BeforeClick(object __instance, Line? ___WallLine, List<Checked> ___WallPieces, Vector3 ____wallEnd, WallSnap? ____wallEndSnap,
        List<QueuedGhost> ___BuildQueue, ref bool __result, out int __state)
    {
        __state = ___WallLine is null ? Begins : ___BuildQueue.Count;
        if (___WallLine is null) s_curve = null;   // a new line: nothing is left of one that was dropped by closing the window or by undo
        if (!Settings.Curve || ___WallLine is not { Master.LinkType: not 3 } line || s_curve is { } c && c.Start == line.Start || ___WallPieces.Count == 0) return true;

        s_curve = (line.Start, ____wallEnd, ____wallEndSnap);
        Notice.Invoke(Of(__instance).Player, ["The end is set. Move to bend the wall, click to place it, right click to move the end.", false, null]);
        __state = -1;
        __result = true;
        return false;
    }

    /// <summary>
    /// After a line is queued: the next one goes on the way this one ended, which for a curve is not the way from its start to its end, and from the
    /// height it stands at, so the height keys start again from nothing.
    /// </summary>
    static void AfterClick(ref Line? ___WallLine, List<QueuedGhost> ___BuildQueue, ref float ____ghostLift, int __state)
    {
        // A line's first click: it starts where the pointer holds the ghost.
        if (__state == Begins && ___WallLine is { } begun)
        {
            if (s_held is { } held) ___WallLine = begun = begun with { Start = held, Reversed = true };
            s_start = s_ghostSide is { } side ? (begun.Start, side) : null;
        }
        if (__state < 0 || ___BuildQueue.Count <= __state) return;

        s_curve = null;
        if (s_endSide is not null) ___WallLine = null;   // closed on a building, as one that joined a wall
        (s_start, s_endSide) = (null, null);
        if (Current is not { } plan) return;
        Current = null;
        ____ghostLift = 0;
        if (___WallLine is { } next)
            ___WallLine = next with { StartSnap = new WallSnap(next.Start, next.Reversed ? -plan.Direction : plan.Direction, next.Reversed ? 2 : 1) };
    }

    /// <summary>A right click takes back the curve's end first, then the line.</summary>
    static bool Cancel(Line? ___WallLine, ref bool __result)
    {
        if (___WallLine is null || s_curve is null) return true;
        s_curve = null;
        __result = true;
        return false;
    }

    #endregion

    #region Wall ends

    /// <summary>
    /// The ends a line can snap to. A foundation's lie under the wall's own and are left out. Where pieces overlap, neither end is free, though the
    /// game counts only ends that touch.
    /// </summary>
    static void AfterLinks(List<WallLink> __result, Vector3 near)
    {
        const float around = 400;
        var close = __result.FindAll(l => Flat(l.Start, near) < around || Flat(l.End, near) < around);
        var under = new HashSet<WallLink>();
        foreach (var low in close)
            foreach (var top in close)
                if (top.Start.Y - low.Start.Y > 20 && Flat(top.Start, low.Start) < 1 && Flat(top.End, low.End) < 1)
                {
                    under.Add(low);
                    break;
                }
        if (under.Count > 0)
        {
            __result.RemoveAll(under.Contains);
            close.RemoveAll(under.Contains);
        }

        foreach (var link in close)
            foreach (var other in close)
            {
                if (link == other) continue;
                if (link.JoinsAtStart == 0 && Inside(link.Start, other)) link.JoinsAtStart = 1;
                if (link.JoinsAtEnd == 0 && Inside(link.End, other)) link.JoinsAtEnd = 1;
            }

        static bool Inside(Vector3 p, WallLink wall) =>
            MathF.Abs(p.Y - (wall.Start.Y + wall.End.Y) / 2) < 30 && Flat(wall.Start, wall.End) > 1 && ToSegment(p, wall.Start, wall.End) < 10;
    }

    #endregion

    #region Confirm

    /// <summary>Sends all but the last 64 buildings of a longer queue in orders of their own; the game sends the rest.</summary>
    static void Confirm(object __instance, List<QueuedGhost> ___BuildQueue)
    {
        if (___BuildQueue.Count <= MaxPlans) return;
        var m = Of(__instance);
        if (LevelBuild.GetValue(Editor.Invoke(m.Player, null)) is true) return;

        while (___BuildQueue.Count > MaxPlans)
        {
            var plans = ___BuildQueue.Take(MaxPlans)
                .Select(q => new PlannedBuilding(q.Building.Id, q.Position, q.Rotation, q.Floor, q.Parent, m.Bounds(q.Building), q.Outside)).ToArray();
            object tick = Getter(Session.ReturnType, "CommandTick").Invoke(Session.Invoke(m.Player, null), null)!;
            Say.Invoke(m.Player, [new PlaceBuildings(plans) { Tick = Convert.ToInt64(tick) }]);
            ___BuildQueue.RemoveRange(0, MaxPlans);
        }
    }

    #endregion
}
