using System.Diagnostics;
using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Game;
using Meitou.Game.Building;

namespace Plumbline;

/// <summary>Shift and the wheel turn the piece in hand, 15 degrees a notch, instead of zooming.</summary>
static class Turn
{
    const float Notch = 15 * MathF.PI / 180;
    /// <summary>A built piece's turns are sent as one move this long after the last notch.</summary>
    const double Settle = 0.3;

    static float s_part;
    /// <summary>When the last notch turned a selected piece; 0 when nothing waits to be sent.</summary>
    static long s_waiting;

    public static void Reset()
    {
        s_part = 0;
        s_waiting = 0;
    }

    /// <summary>True when the wheel was taken: the camera does not zoom.</summary>
    public static bool Wheel(PlayerInterface player, float steps)
    {
        if (!Mod.On || steps == 0 || !player.UiVisible || !player.SlowModifier || !player.Build.Active || player.LevelEditorPanel.LevelBuild)
            return false;

        var build = player.Build;
        var gizmo = build.Gizmo;
        bool dragging = gizmo.Dragging, selected = !dragging && gizmo.HasSelection && build.CurrentBuilding() is null;
        var data = dragging || selected ? gizmo.TargetInfo(build)?.Data : build.CurrentBuilding();
        if (data is null || data.LinksTogether) return false;
        if (!dragging && !selected && (build.WallLine is not null || player.PointerPanel.PointerOverUi)) return false;

        s_part += steps;
        int notches = (int)s_part;
        s_part -= notches;
        if (notches == 0) return true;

        float angle = notches * Notch;
        if (dragging) Drag.Turned(gizmo, build, angle);
        else if (selected) TurnSelected(gizmo, build, angle);
        else
        {
            build._ghostYaw += angle;
            if (build._placeDrag is { } held) held.RawYaw += angle;
        }
        return true;
    }

    /// <summary>A selected piece turns about its own up, previewed as the game previews a key turn and sent once.</summary>
    static void TurnSelected(BuildGizmo gizmo, BuildMode build, float angle)
    {
        if (gizmo.TargetInfo(build) is not { } info) return;

        if (!gizmo._nudging) gizmo.BeginNudge(build, info.Position, info.Rotation);
        gizmo.DragRotation = Quaternion.Normalize(gizmo.DragRotation * Pieces.Upright(angle));
        gizmo.JudgeDrag(build, info.Data, info.Parent, info.Floor);
        s_waiting = Stopwatch.GetTimestamp();
    }

    /// <summary>
    /// The game commits a nudge the first frame no key is held. While notches wait, hide ours from it; true when the caller must put it back.
    /// </summary>
    public static bool Hold(BuildGizmo gizmo, BuildMode build, bool keys)
    {
        if (s_waiting == 0) return false;
        if (keys || !gizmo._nudging || !gizmo.HasSelection)
        {
            s_waiting = 0;
            return false;
        }
        if (Stopwatch.GetElapsedTime(s_waiting).TotalSeconds >= Settle)
        {
            Flush(build);
            return false;
        }
        gizmo._nudging = false;
        return true;
    }

    /// <summary>Sends the waiting turns now.</summary>
    public static void Flush(BuildMode build)
    {
        if (s_waiting == 0) return;

        s_waiting = 0;
        Commit(build.Gizmo, build);
    }

    /// <summary>Ends a nudge as releasing the key does, saying why when the game refuses it.</summary>
    public static void Commit(BuildGizmo gizmo, BuildMode build)
    {
        if (!gizmo._nudging) return;

        if (gizmo.DragFailure != PlacementFailure.None)
        {
            var player = Patches.Player(build);
            player.InterfaceSounds.Sound("Building_Cant_Build_There");
            player.Notice(PlacementCheck.Message(gizmo.DragFailure, gizmo.DragRefusal), error: true);
        }
        gizmo.CommitNudge(build);
    }
}
