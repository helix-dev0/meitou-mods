using System.Globalization;
using System.Numerics;
using System.Text;
using Meitou.Data.Gameplay;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;
using Meitou.Simulation.Towns;

namespace ClaimRuins;

/// <summary>
/// The console commands <c>claimruin</c> and <c>unclaimruin</c>. Each checks everything first, then changes the world in one operator step.
/// </summary>
static class Commands
{
    const string ClaimUsage = "usage: claimruin <town> <player|clan> [--force] | claimruin <town> --list";
    const string UnclaimUsage = "usage: unclaimruin <town>";

    public static readonly Settings Rules = new();

    public static string Run(World world, PopulationData data, string cmd, List<string> args)
    {
        bool claim = cmd == "claimruin";
        bool list = claim && Flag(args, "--list"), force = claim && Flag(args, "--force");
        if (args.Exists(a => a.StartsWith("--", StringComparison.Ordinal)) || args.Count != (claim && !list ? 2 : 1)) return claim ? ClaimUsage : UnclaimUsage;
        if (FindRuin(world, data, args[0], out string error) is not { } site) return $"error: {error}";
        if (list) return List(world, data, site);

        return claim ? Claim(world, data, site, args[1], force) : Unclaim(world, data, site);
    }

    static bool Flag(List<string> args, string flag) => args.RemoveAll(a => a.Equals(flag, StringComparison.OrdinalIgnoreCase)) > 0;

    /// <summary>
    /// The ruin a typed name or <c>towns</c> number means. A claimed ruin is also listed as an outpost: that number means the same ruin.
    /// </summary>
    static TownSite? FindRuin(World world, PopulationData data, string typed, out string error)
    {
        error = $"no town matches '{typed}' (towns lists them)";
        if (TownReport.Find(world, data, typed, out _) is not { } entry) return null;

        // Several ruins share a name (two are "Waystation Ruins"); a number means one of them.
        var namesakes = TownReport.Entries(world, data).Where(e => e.Placed?.Town.Type == TownType.Ruins && e.Name == entry.Name).ToList();
        if (namesakes.Count > 1 && !int.TryParse(typed, out _))
        {
            var each = namesakes.Select(e => string.Create(CultureInfo.InvariantCulture, $"{e.Number} at {e.Position.X:0}, {e.Position.Z:0}"));
            error = $"{namesakes.Count} ruins are named {entry.Name}, give a number: {string.Join("; ", each)}";
            return null;
        }

        var site = entry.Placed ?? data.Sites.FirstOrDefault(s => entry.Outpost is { Twin: true } twin && Claims.TwinOf(world, s) == twin);
        error = $"{entry.Name} is {(site is null ? "a player outpost" : $"a {site.Town.Type}")}, not an abandoned ruin";
        return site?.Town.Type == TownType.Ruins && site.InstanceId.Length > 0 ? site : null;
    }

    #region Checks

    static string? Holder(World world, PopulationData data, TownSite site) =>
        Claims.ClaimantOf(data, site.Index) is { } claimant ? data.FactionRecord(claimant).Name : null;

    /// <summary>
    /// The ruin a building belongs to; null for a building of any other town.
    /// </summary>
    public static TownSite? RuinOf(PopulationData data, string building) => data.Sites.FirstOrDefault(s =>
        s.Town.Type == TownType.Ruins && s.InstanceId.Length > 0 && s.Buildings.Any(b => b.Key == building));

    public static TownSite? UnclaimedRuinOf(PopulationData data, string building) =>
        RuinOf(data, building) is { } site && Claims.ClaimantOf(data, site.Index) is null ? site : null;

    /// <summary>
    /// Why <paramref name="faction"/> (-1: anyone) can't claim the ruin, and what an admin can do about it at the console; null when it can.
    /// <paramref name="force"/> skips the server's rules and the residents.
    /// </summary>
    static (string Why, string Admin)? Refusal(World world, PopulationData data, TownSite site, int faction, bool force)
    {
        if (Holder(world, data, site) is { } holder) return ($"{holder} already holds it", "unclaimruin gives it back first");

        int townFaction = data.FactionOfSite(site.Index);
        var held = site.Buildings.FirstOrDefault(b => Engine.IsHuman(world, world.Fixtures.OwnerNow(data, b, townFaction)));
        if (held is not null)
            return ($"{data.FactionRecord(world.Fixtures.OwnerNow(data, held, townFaction)).Name} holds the {held.Name} there", held.Key);
        if (world.Buildings.All.FirstOrDefault(s => s.Owner != faction && IsPlaced(world, s) && Within(site, s.Position)) is { } built)
            return ($"{data.FactionRecord(built.Owner).Name} has a {built.Name} there", built.Id);

        if (force) return null;
        if (Forbidden(data, site, faction) is { } rule) return (rule, "--force gives it anyway");
        if (!Loaded(world, site)) return ("no player is near it, so whether anyone lives there isn't known", "send someone, or --force");

        int residents = Residents(world, site);
        return residents > 0 ? ($"{residents} living in it, residents or passers-by. Clear them out or wait until they leave", "or --force") : null;
    }

    /// <summary>
    /// The server's rule (<see cref="Rules"/>) against <paramref name="faction"/> (-1: anyone) claiming the ruin; null for none.
    /// </summary>
    public static string? Forbidden(PopulationData data, TownSite site, int faction)
    {
        if (Loot.IsProtected(data, site, Rules.Protected)) return "its good loot is left for everyone";

        int most = Rules.MostPerClan;
        return faction >= 0 && most > 0 && Claims.HeldBy(data, faction) >= most
            ? $"{data.FactionRecord(faction).Name} has {Count(Claims.HeldBy(data, faction), "ruin")}, and {most} is the most a clan can claim here" : null;
    }

    /// <summary>
    /// Whether a player's faction placed the building itself (a town building's repair site is not one).
    /// </summary>
    static bool IsPlaced(World world, BuildSite s) => s.LevelPlacement is null && Engine.IsHuman(world, s.Owner);

    static bool Within(TownSite site, Vector3 at) =>
        Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(site.Position.X, site.Position.Z)) <= site.Town.Radius;

    /// <summary>
    /// Whether the town is in the world now, its inhabitants with it: only while a player is near.
    /// </summary>
    static bool Loaded(World world, TownSite site) => world.SystemOf<PopulationSystem>()?.StatusOf(site.Index) == SiteStatus.Loaded;

    /// <summary>
    /// The living in the town's radius that no player owns, whoever they came with: a ruin's crabs are partly a nest's, not the town's.
    /// </summary>
    static int Residents(World world, TownSite site)
    {
        var table = world.Characters;
        int living = 0;
        for (int slot = 0; slot < table.HighWater; slot++)
        {
            if (!table.IsAlive(table.IdOf(slot)) || table.Cold(slot) is not { IsPlayer: false } cold || cold.Medical is { Dead: true }) continue;

            if (Within(site, table.Previous[slot].Position)) living++;
        }

        return living;
    }

    static string Count(int n, string noun) => string.Create(CultureInfo.InvariantCulture, $"{n} {noun}{(n == 1 ? "" : "s")}");

    #endregion

    #region Commands

    static string List(World world, PopulationData data, TownSite site)
    {
        int townFaction = data.FactionOfSite(site.Index);
        var text = new StringBuilder();
        foreach (var b in site.Buildings.OrderBy(b => b.Name, StringComparer.Ordinal).ThenBy(b => b.Key, StringComparer.Ordinal))
        {
            int owner = world.Fixtures.OwnerNow(data, b, townFaction);
            string name = owner >= 0 ? data.FactionRecord(owner).Name : "nobody";
            var repair = world.Buildings.Find(b.Key);
            string state = repair?.Destroyed ?? world.Fixtures.IsDestroyed(b) ? "destroyed"
                : repair is null ? "standing"
                : repair.Complete ? "rebuilt" : string.Create(CultureInfo.InvariantCulture, $"being rebuilt ({repair.Progress:0}/{repair.Target:0})");
            text.AppendLine($"{b.Key}  {b.Name}  owner={name}  {state}");
        }

        string verdict = Refusal(world, data, site, faction: -1, force: false) is var (why, admin) ? $"can't be claimed: {why} ({admin})" : "can be claimed";
        string people = Loaded(world, site) ? $"{Residents(world, site)} living in it" : "who lives in it unknown";
        return text.Append($"{site.Town.Name}: {Count(site.Buildings.Count, "building")}, {people}, {verdict}").ToString();
    }

    static string Claim(World world, PopulationData data, TownSite site, string who, bool force)
    {
        if (Engine.FindFaction(world, data, who, out string error) is not { } faction) return $"error: {error}";
        if (Refusal(world, data, site, faction.Index, force) is var (why, admin)) return $"error: {why} ({admin})";

        Engine.OperatorStep(world, () => Give(world, data, site, faction.Index, force ? "claimruin --force at the console" : "claimruin at the console"));
        return $"{site.Town.Name} now belongs to {data.FactionRecord(faction.Index).Name}: {Count(site.Buildings.Count, "building")}";
    }

    /// <summary>
    /// A player's claim, in the tick's inputs phase: why it is refused, or null once the ruin is the faction's.
    /// </summary>
    public static string? ClaimFor(World world, PopulationData data, TownSite site, int faction, string how)
    {
        if (Refusal(world, data, site, faction, force: false) is var (why, _)) return why;

        Give(world, data, site, faction, how);
        return null;
    }

    static void Give(World world, PopulationData data, TownSite site, int faction, string how)
    {
        var fixtures = world.Fixtures;
        Claims.Set(data, site, faction, how);

        if (Claims.TwinOf(world, site) is { } old) Engine.RemoveTown(world, old);   // a dissolved clan's
        var twin = world.Buildings.AddTown(site.Position, faction, site.Town.Name);
        twin.SaveTemplate = site.Record.Id;
        twin.SaveInstance = site.InstanceId;
        twin.PlacedRadius = site.Town.Radius;   // what makes it a twin of the placed town (TownTwins.Make)

        // A town no one has come near yet registers its buildings later, as the claimant's.
        if (!fixtures.IsRegistered(site.Index)) return;

        foreach (var b in site.Buildings.ToList())
        {
            if (!fixtures.IsDestroyed(b))
            {
                Engine.Give(fixtures, world, b, faction);
            }
            else if (Engine.PropertyOf(fixtures, b.Key) is { } house)
            {
                Engine.Purchase(fixtures, world, house, faction);
            }
            else if (data.Db.Find(b.BuildingId) is not null)
            {
                object property = Engine.AddProperty(fixtures, data, site.Index, b, faction);
                Engine.Index(fixtures, b.Key);
                Engine.TakeOver(fixtures, world, property, faction);
            }
        }

        Engine.Refresh(fixtures, world);
    }

    static string Unclaim(World world, PopulationData data, TownSite site)
    {
        if (Holder(world, data, site) is not { } holder) return $"error: no clan holds {site.Town.Name}";

        var twin = Claims.TwinOf(world, site);
        // Fiefdom keeps a town it runs as "town:<key>" and one it no longer runs as "off:<key>"; without the outpost its residents would be left behind.
        if (twin is not null && twin.ModTags.TryGetValue("fiefdom", out string? tag) && tag.StartsWith("town", StringComparison.Ordinal))
            return $"error: {site.Town.Name} is a Fiefdom town (turn that off first)";

        var built = world.Buildings.All.Where(s => IsPlaced(world, s) && (s.Town == twin?.Number || Within(site, s.Position))).ToList();
        if (built.Count > 0)
            return $"error: {Count(built.Count, "player building")} still there (dismantle first): {string.Join(", ", built.Take(5).Select(s => $"{s.Name} {s.Id}"))}";

        Engine.OperatorStep(world, () => TakeBack(world, data, site, twin));

        int owner = data.FactionOfSite(site.Index);
        string name = owner >= 0 ? data.FactionRecord(owner).Name : "nobody";
        Console.WriteLine($"mod       helix.claim-ruins: {site.Town.Name} taken from {holder}, back to {name}");
        return $"{site.Town.Name} is {name}'s again: {Count(site.Buildings.Count, "building")}; what was rebuilt there is a ruin again";
    }

    static void TakeBack(World world, PopulationData data, TownSite site, PlayerTown? twin)
    {
        var fixtures = world.Fixtures;
        fixtures.RegisterSite(world, data, site.Index);   // a town no one came near since the load: else its saved owners stay
        Claims.Clear(data, site);
        if (twin is not null) Engine.RemoveTown(world, twin);

        int townFaction = data.FactionOfSite(site.Index);
        var ruins = new HashSet<string>(StringComparer.Ordinal);
        foreach (var b in site.Buildings.ToList())
        {
            if (Engine.PropertyOf(fixtures, b.Key) is { } property && Engine.RepairSite(property) is { } repair)
            {
                world.Buildings.Remove(repair);
                Engine.DropRepairSite(property);
                world.SystemOf<AiSystem>()?.Evict(world, b.Key);
                Engine.Forget(fixtures, world, b.Key);
                ruins.Add(b.Key);
            }
            else
            {
                Engine.Give(fixtures, world, b, data.LevelOwnerOf(b, townFaction));
            }
        }

        Engine.ResetState(fixtures, data, site.Index, ruins);
        foreach (var b in site.Buildings.Where(b => ruins.Contains(b.Key)).ToList()) Engine.Register(fixtures, world, data, site.Index, b);

        foreach (var faction in world.Players.Factions)
            if (faction.Home is { } home && site.Buildings.Any(b => b.Key == home)) faction.Home = null;

        Engine.Refresh(fixtures, world);
    }

    #endregion
}
