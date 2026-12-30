using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Dialogue;
using Meitou.Simulation.Population;

namespace SharedDialogue;

/// <summary>
/// Who answers an NPC that walks up to a character. The game takes the clan member whose camera is nearest (DialogueSystem.NearestCameraSeat), also
/// one who may not control that character; here only those who may control its squad count. The game's choice stands when none of them is there.
/// </summary>
static class WalkUp
{
    public static void Install(ModContext context)
    {
        var pick = typeof(DialogueSystem).GetMethod("NearestCameraSeat", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(World), typeof(CharacterId)])
            ?? throw new MissingMethodException(nameof(DialogueSystem), "NearestCameraSeat");
        context.Harmony.Patch(pick, postfix: new HarmonyMethod(typeof(WalkUp), nameof(ToController)));
    }

    static void ToController(World world, CharacterId talker, ref int __result)
    {
        // Nobody of the clan is there (-1), or a single player's game (0).
        if (__result <= 0 || world.Players.Seat(__result) is not { } picked) return;
        if (!world.Characters.TryResolveNext(talker, out int slot) || world.Characters.Cold(slot) is not { } cold) return;

        var roles = picked.Faction.Roles;
        if (roles.MayControl(cold.SquadId, picked.MemberKey)) return;

        var at = world.Characters.Next[slot].Position;
        var cameras = world.SystemOf<PopulationSystem>();
        float nearest = float.MaxValue;
        foreach (var seat in world.Players.Seats)
        {
            if (seat.Id == 0 || seat.Away || seat.Faction != picked.Faction || !roles.MayControl(cold.SquadId, seat.MemberKey)) continue;

            // The game opens no talk farther than this from the camera of the one who answers.
            float distance = cameras?.FocusOf(seat.Id) is { } focus ? Vector3.Distance(at, focus) : DialogueSystem.CameraReach;
            if (distance > DialogueSystem.CameraReach || distance >= nearest) continue;

            (__result, nearest) = (seat.Id, distance);
        }
    }
}
