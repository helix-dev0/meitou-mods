using System.Numerics;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Simulation.Crime;
using Meitou.Simulation.Population;

namespace BountyBoard;

/// <summary>
/// What may be said about a board entry. Until the clan has seen the target: the poster's name, reward and payer (null payer: the poster names
/// none). Once seen: the character's own name, bounty and payers, as clicking them in the game would show. A line with no poster has "" for the
/// poster and its text.
/// </summary>
sealed record Target(string Name, string Poster, string PosterText, int Reward, string? Payers, string? Hint)
{
    /// <summary>The paying factions' record ids, a line each; "" while the clan has not seen who pays.</summary>
    public string Factions { get; init; } = "";
}

/// <summary>Names, rewards and payers from the loaded game data, worked out when first asked: the same on every machine.</summary>
sealed class Targets(GameDatabase db, Func<PopulationData> population)
{
    readonly Dictionary<(string Key, string Poster, bool Seen), Target> _targets = [];

    public static string NameOf(GameDatabase db, string key)
    {
        string name = db.Find(key)?.Name ?? key;
        return name.StartsWith("WANTED:", StringComparison.OrdinalIgnoreCase) ? name[7..].Trim() : name;
    }

    public Target Of(string key, string poster, bool seen)
    {
        if (_targets.TryGetValue((key, poster, seen), out var known)) return known;

        var said = Posters.Of(poster, key);
        string text = (db.Find(poster)?.GetString("description") ?? "").Replace("\r", "");
        var record = db.Find(key);
        Target target;
        if (seen && record is { Type: FcsRecordType.Character or FcsRecordType.AnimalCharacter } && said?.Trophy is null)
        {
            int reward = record.GetInt("bounty chance") > 0 ? Math.Max(0, record.GetInt("bounty amount")) : 0;
            string factions = reward > 0 ? Booking(record) : "";
            target = new(NameOf(db, key), NameOf(db, poster), text, reward, reward > 0 ? Names(factions) : null, said?.Where) { Factions = factions };
        }
        // The poster's sum and words for them: until seen, and for good where the poster pays for a trophy (the name is their own once seen).
        else target = new(seen ? NameOf(db, key) : said?.Name ?? NameOf(db, key), NameOf(db, poster), text, said?.Reward ?? 0,
            said?.PaidBy ?? said?.Trophy, said?.Where);
        return _targets[(key, poster, seen)] = target;
    }

    /// <summary>An ordinary person's line, all of it as the clan last saw them: no poster.</summary>
    public Target Ordinary(BountyLine line) =>
        new(db.ShownName("character", line.Record, line.Name), "", "", line.Reward, Names(line.Payers), null) { Factions = line.Payers };

    /// <summary>
    /// Where to take a target and what they bring, as far as the clan knows; null when it knows of no bounty. A caged or carried-off body pays
    /// the whole sum alive and half, rounded down, dead (<c>ArrestSystem.Claim</c> and <c>PayBounty</c>), once only.
    /// </summary>
    public string? HandIn(BountyLine line, Target target)
    {
        if (Posters.Of(line.Poster, line.Key)?.Trophy is not null)
            return line.Status == BountyStatus.Dead ? "Sell his head to a trader." : "Kill him and sell his head to a trader.";
        if (!line.Seen)
        {
            string pays = line.Status switch
            {
                BountyStatus.Dead => "The body pays half.",
                BountyStatus.Captured => "If not yet paid: alive pays in full, dead pays half.",
                _ => "Alive pays in full, dead pays half.",
            };
            return target.Payers is { } poster ? $"{pays} Paid by {poster}." : pays;
        }
        if (target.Reward <= 0 || target.Factions.Length == 0) return null;

        var places = Places(target.Factions);
        string where = places.Count < 2 ? string.Concat(places) : string.Join(", ", places.Take(places.Count - 1)) + " or " + places[^1];
        // The line keeps the largest of the factions' sums, which may differ.
        string upTo = places.Count > 1 ? "up to " : "", alive = Board.Money(target.Reward), dead = Board.Money(target.Reward / 2);
        return line.Status switch
        {
            BountyStatus.Dead => $"Hand in the body to {where}. It pays {upTo}{dead}.",
            BountyStatus.Captured => $"If not yet paid: hand in to {where}. Alive pays {upTo}{alive}, dead {upTo}{dead}.",
            _ => $"Hand in to {where}. Alive pays {upTo}{alive}, dead {upTo}{dead}.",
        };
    }

    /// <summary>
    /// Who takes a faction's captives in the base game: United Cities police stations, the Holy Nation's High Inquisitors, the Shek's bounty
    /// desk; any other payer by its towns.
    /// </summary>
    List<string> Places(string factions)
    {
        var data = population();
        var places = new List<string>();
        foreach (string id in factions.Split('\n'))
        {
            int faction = data.FactionIndex(id);
            if (faction < 0) continue;
            string name = data.ShownFactionName(faction);
            if (name.StartsWith("The ", StringComparison.Ordinal)) name = name[4..];
            string place = id switch
            {
                SpawnBounties.DefaultEmpire => $"a {name} police station",
                "2607-gamedata.base" => "a police station",
                "1083-gamedata.base" => $"a {name} High Inquisitor",
                "11624-Dialogue (10).mod" => $"the {name} bounty desk",
                _ => $"the law in a {name} town",
            };
            if (!places.Contains(place)) places.Add(place);
        }
        return places;
    }

    /// <summary>A line's payers (faction record ids, a line each) by the names the game shows.</summary>
    public string Names(string payers)
    {
        var data = population();
        var names = new List<string>();
        foreach (string id in payers.Split('\n'))
        {
            int faction = data.FactionIndex(id);
            if (faction >= 0 && data.ShownFactionName(faction) is var name && !names.Contains(name)) names.Add(name);
        }
        return string.Join(", ", names);
    }

    /// <summary>
    /// The record ids of the factions that book the bounty, a line each, as the game books a spawn bounty (<c>SpawnBounties.Roll</c>).
    /// </summary>
    string Booking(GameRecord record)
    {
        var data = population();
        var listed = record.GetReferences("bounty factions").Select(r => r.TargetStringId).ToList();
        if (listed.Count == 0) listed.Add(SpawnBounties.DefaultEmpire);

        var ids = new List<string>();
        foreach (string id in listed)
        {
            int faction = data.FactionIndex(id);
            if (faction < 0) continue;
            int booked = CrimeFactions.BookingKey(data.Relations, faction);
            if (data.Relations.FactionOf(booked >= 0 ? booked : faction)?.Id is { } key && !ids.Contains(key)) ids.Add(key);
        }
        return string.Join('\n', ids);
    }

    /// <summary>The town nearest a world point, for "last seen near"; null in a world without towns.</summary>
    public string? TownNear(Vector2 at)
    {
        TownSite? best = null;
        float near = float.MaxValue;
        foreach (var site in population().Sites)
        {
            if (site.Record.Type is TownType.Nest or TownType.NestMarker or TownType.Null || site.Record.Name.Length == 0) continue;
            float d = Vector2.DistanceSquared(at, new(site.Position.X, site.Position.Z));
            if (d < near) (best, near) = (site, d);
        }
        return best?.Record.ShownName();
    }
}
