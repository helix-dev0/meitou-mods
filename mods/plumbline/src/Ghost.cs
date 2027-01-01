using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Game.Building;

namespace Plumbline;

/// <summary>
/// The new piece on the cursor. Its height is the surface plus only what the height keys added (the game's ground nudge no longer sticks), and
/// its tilt is its kind's: level for a building, flush for the rest.
/// </summary>
static class Ghost
{
    /// <summary>The leans tried, in order, where a level building is refused.</summary>
    static readonly float[] Leans = [0.05f, 0.10f, 0.15f, 0.20f];

    static string? s_record;
    static float s_raised, s_shown;
    /// <summary>The game's tilt factor while ours is in its place; the value written, below 0 for none; whether the player changed it since.</summary>
    static float s_gameTilt = BuildMode.DefaultTilt, s_wrote = -1;
    static bool s_playerTilt, s_again;
    /// <summary>What the ghost last stood on, as the game tells it apart: a walkway, a floor, neither.</summary>
    static (bool Walkway, bool Floor) s_stand;
    static (string, Vector3, Vector3, float, float, bool) s_frame, s_leanFor;
    static float s_lean;

    public static void Reset()
    {
        s_record = null;
        s_raised = s_shown = s_lean = 0;
        s_wrote = -1;
        s_playerTilt = false;
        s_leanFor = default;
        s_stand = default;
    }

    /// <summary>The switch changed the kind's tilt: the player's own no longer stands.</summary>
    public static void Retilt(BuildMode build)
    {
        s_playerTilt = false;
        if (s_wrote >= 0) s_wrote = build._ghostTilt;
        s_leanFor = default;
    }

    public static void Before(BuildMode build, BuildingBuildData building, (Vector3 Origin, Vector3 Direction) ray)
    {
        if (s_again) return;
        if (!Mod.On || Patches.Player(build).LevelEditorPanel.LevelBuild)
        {
            GiveBackTilt(build);
            s_record = null;
            return;
        }

        bool another = building.Id != s_record;
        s_record = building.Id;
        Pieces.Build = build;
        Switch.Holding(building.Id);
        if (Pieces.StanceOf(building) == Stance.Wall)
        {
            GiveBackTilt(build);
            return;
        }

        // What the height keys (or Alt and the mouse) did since the last frame is the player's; 0 is the game starting the height over.
        if (another) s_raised = 0;
        else if (build._ghostLift != s_shown) s_raised = build._ghostLift == 0 ? 0 : s_raised + (build._ghostLift - s_shown);
        build._ghostLift = s_raised;

        if (another) s_playerTilt = false;
        // The tilt keys do nothing to a piece the game lays along the slope, so there is no choice of the player's to keep for one.
        else if (s_wrote >= 0 && build._ghostTilt != s_wrote && !building.GhostMatchesSlope) s_playerTilt = true;
        if (s_wrote < 0 && !s_playerTilt) s_gameTilt = build._ghostTilt;

        bool level = Switch.Level(building);
        s_frame = (building.Id, ray.Origin, ray.Direction, build._ghostYaw, s_raised, level);
        if (!s_playerTilt) build._ghostTilt = s_wrote = !level ? 1 : s_frame == s_leanFor ? s_lean : 0;
    }

    static void GiveBackTilt(BuildMode build)
    {
        if (s_wrote < 0) return;
        build._ghostTilt = s_gameTilt;
        s_wrote = -1;
    }

    /// <summary>A level building the game refuses as not level leans the least that fits, up to its old 20%.</summary>
    public static void After(BuildMode build, BuildServices host, BuildingBuildData building, (Vector3 Origin, Vector3 Direction) ray,
        Vector3 terrainHit)
    {
        if (s_again || s_record is null || !Mod.On || Pieces.StanceOf(building) == Stance.Wall) return;

        Arrived(build, host, building, ray, terrainHit);

        if (!s_playerTilt && Pieces.StanceOf(building) != Stance.Own && Switch.Level(building) && s_frame != s_leanFor)
        {
            s_leanFor = s_frame;
            s_lean = 0;
            // A low piece the game lays along the slope is only stood level or left flush.
            if (build.Ghost is { Failure: PlacementFailure.NotLevel }
                && !(building.GhostMatchesSlope && Pieces.StanceOf(building) == Stance.Flush))
            {
                s_again = true;
                try
                {
                    foreach (float share in Leans)
                    {
                        if (PlaceAgain(build, host, building, ray, terrainHit, share) == PlacementFailure.NotLevel) continue;
                        s_lean = share;
                        break;
                    }
                    if (s_lean == 0) PlaceAgain(build, host, building, ray, terrainHit, 0);
                }
                finally
                {
                    s_again = false;
                }
                s_wrote = s_lean;
            }
        }

        s_shown = build._ghostLift;
    }

    /// <summary>
    /// What the player added to the height, up or down, starts over where the ghost comes onto a floor or a walkway, as Meitou 0.61.0 has the
    /// game's own. The ghost is placed again without it, so no frame shows the old height there.
    /// </summary>
    static void Arrived(BuildMode build, BuildServices host, BuildingBuildData building, (Vector3 Origin, Vector3 Direction) ray,
        Vector3 terrainHit)
    {
        var stand = build.Ghost is { } g ? (Walkway: g.OffTerrain && g.On is null, Floor: g.On is not null) : default;
        bool arrived = stand != s_stand && stand != default;
        s_stand = stand;
        if (!arrived || s_raised == 0) return;

        s_raised = 0;
        s_frame.Item5 = 0;
        s_again = true;
        try
        {
            PlaceAgain(build, host, building, ray, terrainHit, build._ghostTilt);
        }
        finally
        {
            s_again = false;
        }
    }

    /// <summary>
    /// The game turns a piece that matches the slope all the way to the ground whatever the tilt factor says. Where such a piece is to stand
    /// level it is told so; where it has to lean, it is handed a surface that leans by that much.
    /// </summary>
    public static void Stands(BuildMode build, BuildServices host, BuildingBuildData building, ref bool level, ref Vector3? floorNormal,
        Vector2 at, (Vector2 Min, Vector2 Max) box)
    {
        if (!Mod.On || level || floorNormal is not null || !building.GhostMatchesSlope || building.Id != s_record || !Switch.Level(building))
            return;

        var stance = Pieces.StanceOf(building);
        if (stance is not (Stance.Level or Stance.Flush)) return;

        float share = stance == Stance.Level ? build._ghostTilt : 0;
        if (share <= 0 || share >= 1)
        {
            level = true;
            return;
        }
        var ground = PlacementCheck.GroundNormal(host.Placement.Ground, at, build._ghostYaw, box);
        floorNormal = Vector3.Transform(Vector3.UnitY, Pieces.Lean(ground, share, 0, 0));
    }

    static PlacementFailure? PlaceAgain(BuildMode build, BuildServices host, BuildingBuildData building, (Vector3 Origin, Vector3 Direction) ray,
        Vector3 terrainHit, float share)
    {
        build._ghostTilt = share;
        build._ghostLift = s_raised;
        build._ghostMargins = PlacementCheck.VerticalMargins.Unlimited;
        build._ghostSnappedOn = null;
        build._ghostSocket = null;
        build.PlaceGhost(host, building, ray, terrainHit);
        return build.Ghost?.Failure;
    }

    /// <summary>
    /// The game's settle with a raised ghost: settle as if it were not raised, then raise it from there, so a press of the height key shows even
    /// where the ground had already pushed the ghost up. False when <paramref name="result"/> was set.
    /// </summary>
    public static bool Settle(BuildMode build, PlacementQuery q, ref PlacementQuery result)
    {
        if (!Mod.On || s_record is null || s_raised == 0 || q.Building.IsInteriorFurniture || q.Building.IsNode) return true;

        var up = new Vector3(0, s_raised, 0);
        if (PlacementCheck.Settle(q with { Position = q.Position - up, Lift = 0 }) is not { } rest) return true;

        var lifted = q with { Position = q.Position + new Vector3(0, rest.Step, 0), Lift = s_raised + rest.Step };
        if (PlacementCheck.Settle(lifted) is not { } held) return true;

        build._ghostLift = lifted.Lift + held.Step;
        build._ghostMargins = held.After;
        result = lifted with { Position = lifted.Position + new Vector3(0, held.Step, 0), Lift = build._ghostLift };
        return false;
    }

    /// <summary>A ghost was queued: it keeps what it was raised by, for the gizmo; the next starts on the ground.</summary>
    public static void Queued(BuildMode build, int before)
    {
        if (!Mod.On || build.BuildQueue.Count <= before) return;

        for (int i = before; i < build.BuildQueue.Count; i++)
        {
            if (!build.BuildQueue[i].Building.LinksTogether) build.BuildQueue[i] = build.BuildQueue[i] with { GizmoSurfaceOffset = s_raised };
        }
        s_raised = s_shown = 0;
    }
}
