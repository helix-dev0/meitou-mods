using Meitou.Data.Gameplay;
using Meitou.Data.Save;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;

namespace ClaimRuins;

/// <summary>
/// The claims in force: which placed towns a human faction holds, and the owner that gives each of their buildings. Rebuilt from the saved twins at
/// every load. Read from worker threads, so a change swaps the whole table.
/// </summary>
static class Claims
{
    sealed record Table(PopulationData Data, Dictionary<int, int> Sites, Dictionary<string, int> Buildings);

    static volatile Table? s_table;

    public static int? ClaimantOf(PopulationData data, string building) =>
        s_table is { } t && ReferenceEquals(t.Data, data) && t.Buildings.TryGetValue(building, out int owner) ? owner : null;

    public static int? ClaimantOf(PopulationData data, int site) =>
        s_table is { } t && ReferenceEquals(t.Data, data) && t.Sites.TryGetValue(site, out int owner) ? owner : null;

    /// <summary>
    /// How many placed towns a faction holds.
    /// </summary>
    public static int HeldBy(PopulationData data, int faction) =>
        s_table is { } t && ReferenceEquals(t.Data, data) ? t.Sites.Values.Count(owner => owner == faction) : 0;

    /// <summary>
    /// Makes <paramref name="faction"/> the faction of a placed town and of every building in it. The only way to a claim, so the log line here
    /// names the cause of each: <paramref name="how"/>.
    /// </summary>
    public static void Set(PopulationData data, TownSite site, int faction, string how)
    {
        var (sites, buildings) = Copy(data);
        sites[site.Index] = faction;
        foreach (var b in site.Buildings) buildings[b.Key] = faction;
        s_table = new(data, sites, buildings);
        KeepFaction(data, site.Index);
        Console.WriteLine($"mod       helix.claim-ruins: {site.Town.Name} is held by {data.FactionRecord(faction).Name} ({how})");
    }

    /// <summary>
    /// Gives a placed town back to the faction its own record names.
    /// </summary>
    public static void Clear(PopulationData data, TownSite site)
    {
        var (sites, buildings) = Copy(data);
        sites.Remove(site.Index);
        foreach (var b in site.Buildings) buildings.Remove(b.Key);
        s_table = sites.Count > 0 ? new(data, sites, buildings) : null;

        // A world state's override of the town keeps its own id through a claim (KeepFaction changes the faction only).
        var overridden = site.Town.Id == site.Record.Id ? null : data.Db.Find(site.Town.Id);
        data.SetReplacement(site.Index, overridden is null ? null : TownData.From(overridden));
    }

    public static void Reset(PopulationData data)
    {
        if (ReferenceEquals(s_table?.Data, data)) s_table = null;
    }

    /// <summary>
    /// Puts the claimant back as the town's faction after anything else set the town's record. The id stays the town's own, so a save names only
    /// records every game has, with or without this mod.
    /// </summary>
    public static void KeepFaction(PopulationData data, int site)
    {
        if (ClaimantOf(data, site) is not { } claimant || data.FactionOfSite(site) == claimant) return;

        data.SetReplacement(site, data.Sites[site].Town with { Faction = data.FactionRecord(claimant).Id });
    }

    /// <summary>
    /// The claims a save holds: its twins of ruins with a human owner.
    /// </summary>
    public static void Restore(World world, PopulationData data)
    {
        foreach (var site in data.Sites)
        {
            if (site.Record.Type != TownType.Ruins || TwinOf(world, site) is not { } twin || !Engine.IsHuman(world, twin.Owner)) continue;

            Set(data, site, twin.Owner, "claimed in the loaded save");
        }
    }

    /// <summary>
    /// Corrects a save being written so that an unclaimed ruin stays unclaimed at its next load. Every save starts again from the one the world was
    /// loaded from (SaveCapture.PrepareBase), which still names the player's faction as the ruin's, and the engine takes a gone outpost out of the
    /// first save after it only (BuildingSave.RemoveObsoleteTowns forgets it then); from the second on, the load would make the twin again. The
    /// town's state is kept with the faction it has now, as it also holds what the player knows of the town.
    /// </summary>
    public static void WriteUnclaimed(SaveGame game, World world, PopulationData data, string playerFaction)
    {
        foreach (var site in data.Sites)
        {
            if (site.Record.Type != TownType.Ruins || site.InstanceId.Length == 0 || TwinOf(world, site)?.Owner == data.PlayerFaction) continue;

            var states = game.Towns.Where(t => t.Instance == site.InstanceId && !t.IsNest && t.FactionId == playerFaction).ToList();
            bool listed = game.TownInstanceList?.Instances.RemoveAll(i => i.Id == site.InstanceId) > 0;
            if (states.Count == 0 && !listed) continue;

            int owner = data.FactionOfSite(site.Index);
            foreach (var state in states) state.FactionId = owner >= 0 ? data.FactionRecord(owner).Id : "";
            Engine.ImportedTowns(world).Remove(site.InstanceId);   // or the engine drops the corrected state too
        }
    }

    public static PlayerTown? TwinOf(World world, TownSite site) =>
        site.InstanceId.Length == 0 ? null
        : world.Buildings.Towns.FirstOrDefault(t => t.SaveTemplate is not null && t.SaveInstance == site.InstanceId);

    static (Dictionary<int, int> Sites, Dictionary<string, int> Buildings) Copy(PopulationData data) =>
        s_table is { } t && ReferenceEquals(t.Data, data) ? (new(t.Sites), new(t.Buildings, StringComparer.Ordinal)) : ([], new(StringComparer.Ordinal));
}
