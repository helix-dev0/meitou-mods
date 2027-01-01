using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.Ui;
using Meitou.Game;
using Meitou.Game.Building;
using Meitou.Game.Ui.Hud;
using Meitou.Game.Ui.Kit;
using Meitou.Simulation.Construction;

namespace Plumbline;

/// <summary>
/// The patches. Meitou has no hook for the ghost, the gizmo or the wheel, so these are Harmony patches on their internals, all looked up before
/// the first is applied. Every body catches: a fault is logged once and the game's own behaviour returns.
/// </summary>
static class Patches
{
    static AccessTools.FieldRef<BuildMode, PlayerInterface>? s_player;

    /// <summary>The player a build mode belongs to (its primary constructor's argument).</summary>
    public static PlayerInterface Player(BuildMode build) => s_player!(build);

    public static string Install(Harmony harmony)
    {
        s_player = AccessTools.FieldRefAccess<BuildMode, PlayerInterface>("<player>P");

        var targets = new (Type Type, string Method, string? Before, string? After)[]
        {
            (typeof(BuildMode), nameof(BuildMode.PlaceGhost), nameof(BeforeGhost), nameof(AfterGhost)),
            (typeof(BuildMode), nameof(BuildMode.Settled), nameof(BeforeSettled), null),
            (typeof(BuildMode), nameof(BuildMode.GhostTilt), nameof(BeforeTilt), null),
            (typeof(BuildMode), nameof(BuildMode.QueueGhost), nameof(BeforeQueue), nameof(AfterQueue)),
            (typeof(BuildMode), nameof(BuildMode.SetBuildMode), nameof(BeforeSetBuildMode), nameof(AfterSetBuildMode)),
            (typeof(BuildMode), nameof(BuildMode.BuildUndo), nameof(BeforeEdit), null),
            (typeof(BuildMode), nameof(BuildMode.BuildRedo), nameof(BeforeEdit), null),
            (typeof(BuildMode), nameof(BuildMode.BuildConfirm), nameof(BeforeEdit), null),
            (typeof(BuildMode), nameof(BuildMode.ApplyEdit), null, nameof(AfterApplyEdit)),
            (typeof(BuildGizmo), nameof(BuildGizmo.Update), nameof(BeforeGizmo), nameof(AfterGizmo)),
            (typeof(BuildGizmo), nameof(BuildGizmo.BeginAxisDrag), null, nameof(AfterBeginDrag)),
            (typeof(BuildGizmo), nameof(BuildGizmo.UpdateAxisDrag), nameof(BeforeDragMove), null),
            (typeof(BuildGizmo), nameof(BuildGizmo.EndDrag), nameof(BeforeEndDrag), nameof(AfterEndDrag)),
            (typeof(BuildGizmo), nameof(BuildGizmo.CommitSite), nameof(BeforeCommitSite), nameof(AfterCommitSite)),
            (typeof(BuildGizmo), nameof(BuildGizmo.TargetInfo), null, nameof(AfterTargetInfo)),
            (typeof(BuildGizmo), nameof(BuildGizmo.CommitNudge), nameof(BeforeCommitNudge), nameof(AfterCommitNudge)),
            (typeof(PlayerInterface), nameof(PlayerInterface.UiScroll), null, nameof(AfterScroll)),
            (typeof(MeitouBuildWindow), nameof(MeitouBuildWindow.DrawActionsPlate), null, nameof(AfterActionsPlate)),
        };
        var found = targets.Select(t => (Target: AccessTools.Method(t.Type, t.Method) ?? throw new MissingMethodException(t.Type.Name, t.Method),
            t.Before, t.After)).ToList();

        foreach (var (target, before, after) in found)
            harmony.Patch(target, before is null ? null : Own(before), after is null ? null : Own(after));

        return string.Join(", ", targets.Select(t => $"{t.Type.Name}.{t.Method}"));
    }

    static HarmonyMethod Own(string name) => new(typeof(Patches).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));

    public static void Guard(string what, Action run)
    {
        if (Mod.Broken) return;
        try { run(); }
        catch (Exception e) { Fault(what, e); }
    }

    static void Fault(string what, Exception e)
    {
        Mod.Broken = true;
        Mod.Context.LogError($"off until the game restarts, {what} failed: {e}");
    }

    #region The new piece

    static void BeforeGhost(BuildMode __instance, BuildingBuildData building, (Vector3 Origin, Vector3 Direction) ray)
    {
        if (Mod.Broken) return;
        try { Ghost.Before(__instance, building, ray); }
        catch (Exception e) { Fault("PlaceGhost", e); }
    }

    static void AfterGhost(BuildMode __instance, BuildServices host, BuildingBuildData building, (Vector3 Origin, Vector3 Direction) ray,
        Vector3 terrainHit)
    {
        if (Mod.Broken) return;
        try { Ghost.After(__instance, host, building, ray, terrainHit); }
        catch (Exception e) { Fault("PlaceGhost", e); }
    }

    static bool BeforeSettled(BuildMode __instance, PlacementQuery q, ref PlacementQuery __result)
    {
        if (Mod.Broken) return true;
        try { return Ghost.Settle(__instance, q, ref __result); }
        catch (Exception e) { Fault("Settled", e); return true; }
    }

    /// <summary>Never clears <paramref name="level"/> and leaves walls alone, so Wallwright's patch of the same method works in either order.</summary>
    static void BeforeTilt(BuildMode __instance, BuildServices host, BuildingBuildData building, ref bool level, ref Vector3? floorNormal,
        Vector2 at, (Vector2 Min, Vector2 Max) box)
    {
        if (Mod.Broken) return;
        try { Ghost.Stands(__instance, host, building, ref level, ref floorNormal, at, box); }
        catch (Exception e) { Fault("GhostTilt", e); }
    }

    static void BeforeQueue(BuildMode __instance, out int __state) => __state = __instance.BuildQueue.Count;

    static void AfterQueue(BuildMode __instance, int __state)
    {
        if (Mod.Broken) return;
        try { Ghost.Queued(__instance, __state); }
        catch (Exception e) { Fault("QueueGhost", e); }
    }

    static void BeforeSetBuildMode(BuildMode __instance)
    {
        if (Mod.Broken) return;
        try { Turn.Flush(__instance); }
        catch (Exception e) { Fault("SetBuildMode", e); }
    }

    static void AfterSetBuildMode()
    {
        if (Mod.Broken) return;
        try
        {
            Ghost.Reset();
            Drag.Reset();
            Turn.Reset();
            Switch.Reset();
        }
        catch (Exception e) { Fault("SetBuildMode", e); }
    }

    static void BeforeEdit(BuildMode __instance)
    {
        if (Mod.Broken) return;
        try { Turn.Flush(__instance); }
        catch (Exception e) { Fault("undo, redo or confirm", e); }
    }

    #endregion

    #region The gizmo

    static void BeforeGizmo(BuildGizmo __instance, BuildMode build, float rotateInput, float heightInput, float tiltInput, out bool __state)
    {
        __state = false;
        if (Mod.Broken) return;
        Switch.Watch(build);
        try
        {
            Memory.Watch(Player(build));
            __state = Turn.Hold(__instance, build, rotateInput != 0f || heightInput != 0f || tiltInput != 0f);
        }
        catch (Exception e) { Fault("the gizmo", e); }
    }

    static void AfterGizmo(BuildGizmo __instance, bool __state)
    {
        if (__state && __instance.HasSelection) __instance._nudging = true;
    }

    static void AfterBeginDrag(BuildGizmo __instance, BuildMode build, GizmoAxis axis, Vector2 mouse, bool __result)
    {
        if (Mod.Broken || !__result) return;
        try { Drag.Begin(__instance, build, axis, mouse); }
        catch (Exception e) { Fault("the drag", e); }
    }

    static bool BeforeDragMove(BuildGizmo __instance, BuildMode build, Vector2 mouse, bool precision, bool gridSnap)
    {
        if (Mod.Broken) return true;
        try { return !Drag.Move(__instance, build, mouse, precision, gridSnap); }
        catch (Exception e) { Fault("the drag", e); return true; }
    }

    static void BeforeEndDrag(BuildGizmo __instance, BuildMode build, bool cancel, out Drag.Ending? __state)
    {
        __state = null;
        if (Mod.Broken) return;
        try { __state = Drag.Before(__instance, build, cancel); }
        catch (Exception e) { Fault("the end of a drag", e); }
    }

    static void AfterEndDrag(BuildGizmo __instance, BuildMode build, Drag.Ending? __state)
    {
        if (Mod.Broken || __state is null) return;
        try { Drag.After(__instance, build, __state); }
        catch (Exception e) { Fault("the end of a drag", e); }
    }

    /// <summary>
    /// A move starts from where the last one put the piece, so its undo takes one step. <c>__state</c> is the newest undo step before this one.
    /// </summary>
    static bool BeforeCommitSite(BuildGizmo __instance, BuildMode build, ref BuildingSnapshot site, bool yAdjusted, ref string __result,
        out object? __state)
    {
        __state = null;
        if (Mod.Broken) return true;
        try
        {
            __state = build._undoStack.LastOrDefault();
            site = Memory.AsSent(site);
            return !Drag.LeaveBuilding(__instance, build, site, yAdjusted, ref __result);
        }
        catch (Exception e) { Fault("moving a built piece", e); return true; }
    }

    static void AfterCommitSite(BuildMode build, object? __state)
    {
        if (Mod.Broken || build._undoStack.LastOrDefault() is not { } edit || ReferenceEquals(edit, __state)) return;
        try { Memory.Moved(edit, undo: false); }
        catch (Exception e) { Fault("moving a built piece", e); }
    }

    static void AfterApplyEdit(object edit, bool undo)
    {
        if (Mod.Broken) return;
        try { Memory.Moved(edit, undo); }
        catch (Exception e) { Fault("undo or redo", e); }
    }

    /// <summary>A selected built piece is where the last move sent it, before the snapshot says so.</summary>
    static void AfterTargetInfo(BuildGizmo __instance, BuildMode build,
        ref (Vector3 Position, Quaternion Rotation, BuildingBuildData Data, string? Parent, int Floor, Vector3 BoundsSize)? __result)
    {
        if (Mod.Broken || __result is not { } info || __instance.SelectedSiteId is not { } id) return;
        try
        {
            int queued = __instance.SelectedQueuedIndex;
            if (queued >= 0 && queued < build.BuildQueue.Count || !Memory.Waiting(id) || __instance.FindSite(id) is not { } site) return;

            var sent = Memory.AsSent(site);
            if (ReferenceEquals(sent, site)) return;

            // While a drag or a nudge previews, the place and turn are its own.
            if (!__instance.Previewing) (info.Position, info.Rotation) = (sent.Position, sent.Rotation);
            (info.Parent, info.Floor) = (sent.Parent, sent.Floor);
            __result = info;
        }
        catch (Exception e) { Fault("the gizmo", e); }
    }

    static void BeforeCommitNudge(BuildGizmo __instance, BuildMode build, out (int Queued, float By) __state)
    {
        __state = (-1, 0);
        if (Mod.Broken) return;
        try { __state = Drag.Nudged(__instance); }
        catch (Exception e) { Fault("a nudge", e); }
    }

    static void AfterCommitNudge(BuildMode build, (int Queued, float By) __state)
    {
        if (Mod.Broken || __state.Queued < 0) return;
        try { Drag.KeepNudge(build, __state.Queued, __state.By); }
        catch (Exception e) { Fault("a nudge", e); }
    }

    #endregion

    #region Wheel and button

    static void AfterScroll(PlayerInterface __instance, float steps, ref bool __result)
    {
        if (Mod.Broken || __result) return;
        try { __result = Turn.Wheel(__instance, steps); }
        catch (Exception e) { Fault("the wheel", e); }
    }

    static void AfterActionsPlate(KitCanvas canvas, PlayerInterface player, UiRect r, float s, bool interactive)
    {
        if (Mod.Broken || !interactive) return;
        try { Switch.Draw(canvas, player, r, s); }
        catch (Exception e) { Fault("the level button", e); }
    }

    #endregion
}
