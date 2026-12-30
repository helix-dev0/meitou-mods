using System.Numerics;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.Save;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Population;
using Meitou.Simulation.Saving;

namespace ClaimRuins;

/// <summary>
/// The Harmony patches: who owns a claimed town's buildings, a repair site for its gate and walls, building on its open ground, and the commands.
/// All but the town block do nothing until something is claimed.
/// </summary>
static class Patches
{
    public static void Apply(Harmony harmony)
    {
        var fixtures = typeof(FixtureRegistry);
        var population = typeof(PopulationData);
        Type[] ofBuilding = [typeof(PopulationData), typeof(TownBuilding)];

        harmony.Patch(Engine.Method(typeof(PlacementRules), nameof(PlacementRules.TownBlock), typeof(BuildingBuildData), typeof(Vector2),
            typeof(IReadOnlyList<PlacementTown>), typeof(string), typeof(bool)), prefix: Mine(nameof(DropTwinnedTowns)));

        harmony.Patch(Engine.Method(population, "LevelOwnerOf", typeof(TownBuilding), typeof(int)), postfix: Mine(nameof(ClaimantOwnsLevel)));
        harmony.Patch(Engine.Method(population, "SetReplacement", typeof(int), typeof(Meitou.Data.Gameplay.TownData)), postfix: Mine(nameof(KeepFaction)));
        harmony.Patch(Engine.Method(population, "ClearReplacements"), prefix: Mine(nameof(ForgetClaims)));

        harmony.Patch(Engine.Method(fixtures, "SavedOwner", ofBuilding), postfix: Mine(nameof(IgnoreOldOwner)));
        harmony.Patch(Engine.Method(fixtures, "HumanOwned", typeof(PopulationData), typeof(int), typeof(TownBuilding), typeof(World)),
            postfix: Mine(nameof(ClaimedIsHumans)));
        harmony.Patch(Engine.Method(fixtures, "LayoutsFromSave", typeof(World), typeof(PopulationData), typeof(SaveGame), typeof(SaveHandles)),
            prefix: Mine(nameof(RestoreClaims)));
        harmony.Patch(Engine.Method(fixtures, "RegisterProperty", typeof(World), typeof(PopulationData), typeof(int), typeof(TownBuilding), typeof(int),
            typeof(bool), typeof(bool)), prefix: Mine(nameof(RuinIsBought)), postfix: Mine(nameof(AddRepairSite)));

        harmony.Patch(Engine.Method(typeof(BuildingSave), nameof(BuildingSave.Write), typeof(SaveGame), typeof(World), typeof(string), typeof(ulong),
            typeof(GameDatabase)), prefix: Mine(nameof(WriteUnclaimed)));

        harmony.Patch(Engine.Method(Engine.RconWorldEdits, "TryRun", typeof(string), typeof(List<string>), typeof(string).MakeByRefType()),
            prefix: Mine(nameof(RunCommand)));
    }

    static HarmonyMethod Mine(string name) => new(typeof(Patches), name);

    #region Building in the town

    static (IReadOnlyList<PlacementTown> Given, IReadOnlyList<PlacementTown> Without)? s_towns;

    /// <summary>
    /// A claimed town stands twice in the list, as its owner's outpost and as the placed town that blocks building: only the outpost counts, so its
    /// rules apply (the owner builds, others don't). Server and client both ask this; the ghost asks every frame, with the same list.
    /// </summary>
    static void DropTwinnedTowns(ref IReadOnlyList<PlacementTown> towns)
    {
        if (towns is null) return;
        if (s_towns is { } cached && ReferenceEquals(cached.Given, towns))
        {
            towns = cached.Without;
            return;
        }

        var given = towns;
        var outposts = given.Where(t => t.OwnRadius is not null).Select(t => t.Position).ToList();
        bool Twinned(PlacementTown t) => t.OwnRadius is null && outposts.Exists(o => Vector2.DistanceSquared(o, t.Position) < 1);
        IReadOnlyList<PlacementTown> without = outposts.Count > 0 && given.Any(Twinned) ? [.. given.Where(t => !Twinned(t))] : given;

        s_towns = (given, without);
        towns = without;
    }

    #endregion

    #region Ownership

    static void ClaimantOwnsLevel(PopulationData __instance, TownBuilding b, ref int __result) =>
        __result = Claims.ClaimantOf(__instance, b.Key) ?? __result;

    static void KeepFaction(PopulationData __instance, int site) => Claims.KeepFaction(__instance, site);

    static void ForgetClaims(PopulationData __instance) => Claims.Reset(__instance);

    /// <summary>
    /// A save made before the claim names the town's old faction as a building's owner; only a human faction's name counts in a claimed town.
    /// </summary>
    static void IgnoreOldOwner(PopulationData data, TownBuilding b, ref int? __result)
    {
        if (__result is { } owner && Claims.ClaimantOf(data, b.Key) is not null && !data.Relations.IsHuman(owner)) __result = null;
    }

    static void ClaimedIsHumans(PopulationData data, TownBuilding b, ref bool __result) =>
        __result = __result || Claims.ClaimantOf(data, b.Key) is not null;

    /// <summary>
    /// The first step of a load after both the outposts and the towns' own records are in place.
    /// </summary>
    static void RestoreClaims(World world, PopulationData data) => Claims.Restore(world, data);

    /// <summary>
    /// Before the save's outposts are written, and the towns' own records already are.
    /// </summary>
    static void WriteUnclaimed(SaveGame game, World world, string playerFactionId)
    {
        if (world.SystemOf<PopulationSystem>()?.Data is { } data) Claims.WriteUnclaimed(game, world, data, playerFactionId);
    }

    #endregion

    #region Repair

    /// <summary>
    /// A claimed ruined house registers as the bought ruin the claim made it.
    /// </summary>
    static void RuinIsBought(PopulationData data, TownBuilding building, bool takenOver, ref bool purchased)
    {
        if (building.Destroyed && !takenOver && Claims.ClaimantOf(data, building.Key) is not null) purchased = true;
    }

    /// <summary>
    /// A claimed gate, wall or other destroyed building the engine keeps no ownership record for gets one with a repair site.
    /// </summary>
    static void AddRepairSite(FixtureRegistry __instance, World world, PopulationData data, int site, TownBuilding building)
    {
        if (Claims.ClaimantOf(data, building.Key) is not { } claimant || Engine.PropertyOf(__instance, building.Key) is not null) return;
        if (data.Db.Find(building.BuildingId) is null) return;

        bool rebuilt = __instance.Saved?.GetValueOrDefault(building.Key)?.Bools.GetValueOrDefault("meitou town construction") ?? false;
        if (!rebuilt && !__instance.IsDestroyed(building)) return;

        Engine.AddRepairSite(__instance, world, Engine.AddProperty(__instance, data, site, building, claimant));
    }

    #endregion

    /// <summary>
    /// The console's world edits don't know a mod's commands, so these two are answered before the list is asked.
    /// </summary>
    static bool RunCommand(object __instance, string cmd, List<string> args, ref string reply, ref bool __result)
    {
        if (cmd is not ("claimruin" or "unclaimruin")) return true;

        reply = Engine.Scope(__instance) is var (world, data) ? Commands.Run(world, data, cmd, args) : "error: no world is loaded";
        __result = true;
        return false;
    }
}
