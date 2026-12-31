using HarmonyLib;
using Meitou.Modding;

namespace ClaimRuins;

/// <summary>
/// Gives an abandoned ruin (a placed town of type Ruins) to a human faction, walls and gate included, by the Claim button on its buildings or the server console's <c>claimruin</c>.
/// A claim is the engine's own twin outpost of a placed town (PlayerTown.Twin) with a human owner; the engine saves the twin, so the mod
/// saves nothing of its own.
/// </summary>
public sealed class ClaimRuinsMod : IMod
{
    public void Initialize(ModContext context)
    {
        context.AddSettings(Commands.Rules);
        Engine.Resolve();   // throws when a member is missing, so the mod fails at start and not in the middle of a claim
        Patches.Apply(context.Harmony);
        Button.Apply(context.Harmony);
        context.Log("ClaimRuins: Claim button, claimruin and unclaimruin ready");
    }
}
