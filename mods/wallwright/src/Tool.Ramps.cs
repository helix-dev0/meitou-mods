using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Content;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.Physics;
using Meitou.Game.Building;

namespace Wallwright;

using Checked = (WallPiece Piece, PlacementFailure Failure, Vector2[]? Hull, string? Refusal);

/// <summary>
/// Ramps and stairs that <c>snaps to</c> a wall. The game sets one on the origin of the nearest wall of that record, a foundation's too; here it goes
/// to the place along the run nearest the pointer, short pieces included, with flights added down to the ground.
/// </summary>
static partial class Tool
{
    static readonly Dictionary<string, Solid> s_solids = [];
    static readonly Dictionary<string, WalkShape?> s_walks = [];
    static readonly Dictionary<string, RampShape?> s_ramps = [];
    static readonly GameInstall? s_install = GameInstall.Locate();

    static readonly MethodInfo Record = Method(Mode, "RecordEdit");
    static readonly ConstructorInfo Added = AccessTools.Constructor(AccessTools.Inner(Mode, "QueueAddEdit"), [typeof(int), typeof(QueuedGhost)])
        ?? throw new MissingMethodException("QueueAddEdit", ".ctor");

    static RampPlan? s_ramp;
    static PlacementQuery? s_rampQuery;

    /// <summary>The flights of the ramp under the cursor, for the line over the plate; none for a ramp that stands free.</summary>
    public static (BuildingBuildData Ramp, int Flights)? CurrentRamp => s_ramp is { } plan && s_rampQuery is { } q ? (q.Building, plan.Flights.Count) : null;

    /// <summary>Whether <paramref name="building"/> is a ramp made for a wall.</summary>
    static bool IsRamp(Members m, BuildingBuildData building) =>
        !building.LinksTogether && !building.HasGunTurret && building.SnapsTo.Any(id => m.Data(id) is { LinksTogether: true });

    static void BeforeGhost() => (s_ramp, s_rampQuery, Current) = (null, null, null);   // no line is laid: its cost goes too

    /// <summary>After BuildMode.SnapToTarget, inside PlaceGhost: the ramp's own place. The game's stays when there is none.</summary>
    static void AfterSnapToTarget(object __instance, BuildServices host, PlacementQuery q, Vector3 cursor, (Vector3 Origin, Vector3 Direction) ray,
        List<QueuedGhost> ___BuildQueue, ref PlacementQuery? __result)
    {
        if (!Settings.Join) return;
        var m = Of(__instance);
        if (!IsRamp(m, q.Building) || Ramp(host, q.Building) is not { } ramp) return;

        // Every wall round the pointer, those a finished foundation stands under apart.
        const float around = 700;
        var solids = new List<StandingWall>();
        void Take(string record, Vector3 position, Quaternion rotation)
        {
            if (Flat(position, cursor) < around && m.Data(record) is { LinksTogether: true } wall) solids.Add(new(record, position, rotation, wall.LinkLength));
        }
        foreach (var site in q.Sites) Take(site.Record, site.Position, site.Rotation);
        foreach (var queued in ___BuildQueue) Take(queued.Building.Id, queued.Position, queued.Rotation);
        var tops = solids.FindAll(low => !solids.Exists(top => top.Record == low.Record && top.Position.Y - low.Position.Y > 20 && Flat(top.Position, low.Position) < 1));

        foreach (string id in q.Building.SnapsTo)
        {
            if (m.Data(id) is not { LinksTogether: true } made || Walk(host, made) is not { } native) continue;
            var kin = tops.FindAll(w => w.Record == id || made.WallSubsections.Contains(w.Record));
            if (kin.Count == 0) continue;
            var plan = Ramps.Place(ramp, native, record => m.Data(record) is { } wall ? Walk(host, wall) : null, kin, solids, host.Placement.Ground, cursor, ray);
            if (plan is null) continue;

            __result = q with
            {
                Position = plan.Flights[0], Rotation = plan.Rotation, Yaw = PlacementCheck.YawOf(plan.Rotation), Floor = 0, On = null, Surface = null, StoodOn = null,
                Snapped = true, NeedsSnap = false, PassThrough = record => m.Data(record) is { LinksTogether: true },
            };
            (s_ramp, s_rampQuery) = (plan, __result);
            return;
        }
    }

    /// <summary>After BuildMode.PlaceGhost: the further flights are shown and judged as pieces of a wall line are.</summary>
    static void AfterGhost(object __instance, BuildServices host, List<Checked> ___WallPieces)
    {
        if (s_ramp is not { } plan || s_rampQuery is not { } q) return;
        var m = Of(__instance);
        foreach (var at in plan.Flights.Skip(1))
        {
            var failure = PlacementCheck.Evaluate(q with
            {
                Position = at, Parts = host.PartsAt(q.Building.Id, at), PassThrough = record => record == q.Building.Id || m.Data(record) is { LinksTogether: true },
            }, out string? refusal);
            if (!plan.ReachesGround) (failure, refusal) = (PlacementFailure.RefusedByMod, "The ground is too far below this wall for a ramp.");
            var hull = host.Placement.Footprint(q.Building.Id)?.Place(at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, q.Yaw));
            ___WallPieces.Add((new WallPiece(q.Building, at, plan.Rotation), failure, hull, refusal));
        }
    }

    /// <summary>A click on a ramp queues all its flights, or none.</summary>
    static bool BeforeQueue(object __instance, List<Checked> ___WallPieces, List<QueuedGhost> ___BuildQueue, out int __state)
    {
        __state = -1;
        if (s_ramp is null) return true;
        if (___WallPieces.FirstOrDefault(p => p.Failure != PlacementFailure.None) is { Piece.Data: not null } bad)
        {
            Notice.Invoke(Of(__instance).Player, [PlacementCheck.Message(bad.Failure, bad.Refusal), true, null]);
            return false;
        }
        __state = ___BuildQueue.Count;
        return true;
    }

    static void AfterQueue(object __instance, List<Checked> ___WallPieces, List<QueuedGhost> ___BuildQueue, int __state)
    {
        if (__state < 0 || ___BuildQueue.Count <= __state || s_rampQuery is not { } q) return;
        foreach (var (piece, _, hull, _) in ___WallPieces)
        {
            var parts = q.Services;
            var added = new QueuedGhost(piece.Data, piece.Position, piece.Rotation, 0, hull)
            {
                Boxes = PlacementCheck.FootprintBoxes(q.Parts, parts.PartBounds, piece.Position, piece.Rotation),
            };
            ___BuildQueue.Add(added);
            Record.Invoke(__instance, [Added.Invoke([___BuildQueue.Count - 1, added])]);
        }
        ___WallPieces.Clear();
        BeforeGhost();
    }

    #region Shapes

    static RampShape? Ramp(BuildServices host, BuildingBuildData ramp) =>
        s_ramps.TryGetValue(ramp.Id, out var shape) ? shape : Drawn(host, ramp.Id) is null ? null : s_ramps[ramp.Id] = RampShape.Of(SolidOf(host, ramp.Id), Drawn(host, ramp.Id));

    /// <summary>The bounds of a building's drawn parts in its own space.</summary>
    static (Vector3 Min, Vector3 Max)? Drawn(BuildServices host, string record)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var part in host.PartsAt(record, default))
        {
            if (host.Placement.PartBounds(part.MeshPath) is not { } box) continue;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? box.Min.X : box.Max.X, (i & 2) == 0 ? box.Min.Y : box.Max.Y, (i & 4) == 0 ? box.Min.Z : box.Max.Z);
                corner = Vector3.Transform(corner, part.Transform);
                (min, max) = (Vector3.Min(min, corner), Vector3.Max(max, corner));
            }
        }
        return min.X <= max.X ? (min, max) : null;
    }

    static WalkShape? Walk(BuildServices host, BuildingBuildData wall) =>
        s_walks.TryGetValue(wall.Id, out var shape) ? shape : s_walks[wall.Id] = SolidOf(host, wall.Id) is { Corners.Length: > 0 } solid ? new WalkShape(solid, wall.LinkLength) : null;

    /// <summary>A building's collision, read once per record from the files its parts name.</summary>
    static Solid SolidOf(BuildServices host, string record)
    {
        if (s_solids.TryGetValue(record, out var known)) return known;
        var corners = new List<Vector3>();
        foreach (var part in host.PartsAt(record, default))
        {
            if (s_install is null || part.Source.GetPath("xml collision") is not { Length: > 0 } named || CollisionPaths.ResolveCollision(s_install, named) is not { } path) continue;
            try
            {
                foreach (var shape in CollisionFile.ReadFile(path).Shapes)
                {
                    var vertices = new List<Vector3>();
                    var indices = new List<int>();
                    CollisionTriangulator.Triangulate(shape, vertices, indices);
                    corners.AddRange(indices.Select(i => Vector3.Transform(CollisionTriangulator.ToWorldAxes(vertices[i]), part.Transform)));
                }
            }
            catch (Exception e) when (e is InvalidDataException or IOException or System.Xml.XmlException or FormatException)
            {
                // A file the game cannot read either: the building has no shape here, and the game's own snap stays.
            }
        }
        return s_solids[record] = new([.. corners]);
    }

    #endregion
}
