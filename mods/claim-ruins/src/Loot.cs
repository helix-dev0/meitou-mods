using Meitou.Data;
using Meitou.Data.Gameplay.Economy;
using Meitou.Data.World;
using Meitou.Modding;
using Meitou.Simulation.Population;

namespace ClaimRuins;

/// <summary>
/// The server's rules for claiming; every player on it sees its values.
/// </summary>
sealed class Settings
{
    public const string GoodLoot = "All good loot", UniqueLoot = "Unique loot only", Nothing = "Nothing";

    [Setting("Ruins that can't be claimed", Options = [GoodLoot, UniqueLoot, Nothing], Server = true,
        Hint = "A claimed ruin's chests don't refill. Good loot: unique items (AI Cores, science books, the best gear), special maps and documents")]
    public string Protected { get; set; } = GoodLoot;

    [Setting("Most ruins per clan", Min = 0, Max = 20, Server = true, Hint = "0: no limit. A clan that holds more already keeps them")]
    public int MostPerClan { get; set; }
}

/// <summary>
/// Which ruins hold loot worth keeping for everyone, read from the loaded game data, so ruins that other mods add or change count too. What a ruin
/// was given at the start counts, not what is left in it: a server can refill chests and bring unique items back, and so does an import.
/// </summary>
static class Loot
{
    static volatile Tuple<PopulationData, HashSet<int>>? s_unique;

    public static bool IsProtected(PopulationData data, TownSite site, string setting) => setting switch
    {
        Settings.Nothing => false,
        Settings.UniqueLoot => HasUnique(data, site),
        _ => HasUnique(data, site) || HasSpecial(data, site),
    };

    /// <summary>
    /// Whether the town has a share of the world's unique items ("artifacts", docs/game/economy.md), as a new game or an import deals them out.
    /// </summary>
    static bool HasUnique(PopulationData data, TownSite site)
    {
        if (s_unique is not { } known || !ReferenceEquals(known.Item1, data))
        {
            var plan = Artifacts.Plan(data.Db, data.Sites.Select(s => new ArtifactTown(s.Index, s.Record, s.Position)));
            s_unique = known = new(data, [.. plan.Keys]);
        }

        return known.Item2.Contains(site.Index);
    }

    /// <summary>
    /// Whether a household the town can get puts special items or maps in its home, as the lost libraries' do.
    /// </summary>
    static bool HasSpecial(PopulationData data, TownSite site)
    {
        if (data.Db.Find(site.Town.Id) is not { } town) return false;

        return town.GetReferences("residents").Concat(town.GetReferences("default resident")).Any(household =>
            data.Db.Find(household.TargetStringId) is { } r && (Holds(r, "special items") || Holds(r, "special map items")));

        bool Holds(GameRecord household, string list) =>
            household.GetReferences(list).Any(item => item.Values.Value0 > 0 && data.Db.Find(item.TargetStringId) is not null);
    }
}
