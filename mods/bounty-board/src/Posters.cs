namespace BountyBoard;

/// <summary>
/// One person a poster names, as the poster puts it: the name it uses, the reward it prints, where it says they are and who it says pays (null:
/// it does not say). <paramref name="Key"/> is the character record, or the poster's own id when the data has no such character.
/// <paramref name="Trophy"/>: the poster's sum is for what they drop, not a bounty on them, so it stays the reward once they are seen, and this
/// stands under "Paid by".
/// </summary>
sealed record Wanted(string Key, string Name, int Reward, string? Where, string? PaidBy = null, string? Trophy = null);

/// <summary>
/// Who each wanted poster names and what it says about them, copied by hand from the poster texts (it quotes the
/// source of each).
/// </summary>
static class Posters
{
    public static readonly IReadOnlyDictionary<string, Wanted[]> All = new Dictionary<string, Wanted[]>(StringComparer.Ordinal)
    {
        ["49487-Dialogue.mod"] = [new("49487-Dialogue.mod", "'Four-Teeth' Milton", 10000, "the swamps")],
        ["63883-Dialogue.mod"] = [new("63884-Dialogue.mod", "Shade", 20000, "a raptor hole in the swamps")],
        ["64701-Dialogue.mod"] = [new("56727-Dialogue.mod", "Flying Bull", 25000, null)],
        ["98228-Dialogue.mod"] = [new("96407-Dialogue.mod", "Giant King Gurgler", 60000, "south of Catun's shore", Trophy: "sell his head")],
        ["44921-rebirth.mod"] = [new("2849-gamedata.base", "Dust King", 30000, "somewhere in the Border Zone")],
        ["51391-rebirth.mod"] = [new("51333-rebirth.mod", "Bugmaster", 100000, "the crater of Arach")],
        ["51393-rebirth.mod"] = [new("50350-rebirth.mod", "Moll", 30000, null, "Lord Phoenix")],
        ["64914-rebirth.mod"] =
        [
            new("50519-rebirth.mod", "Cannibal Grand Wizard", 40000, null),
            new("64911-rebirth.mod", "Unknown sub-leader", 30000, "Darkfinger"),
        ],
        ["96354-__Southern hive.mod"] = [new("51676-Dialogue.mod", "Sand Ninja Oni", 10000, "around the Great Desert")],
        ["56685-Dialogue.mod"] = [new("8233-Dialogue.mod", "Ells", 1000, null)],
        ["56682-Dialogue.mod"] = [new("7994-D-Dialogue.mod", "Big Bo", 30000, null)],
        ["56732-Dialogue.mod"] = [new("56731-Dialogue.mod", "White Eyebrow", 10000, "the Northern Swamplands")],
        ["56733-Dialogue.mod"] = [new("56734-Dialogue.mod", "Old Grey", 30000, null)],
        ["56735-Dialogue.mod"] = [new("56890-Dialogue.mod", "Jaegar The Mad", 30000, null)],
        ["56736-Dialogue.mod"] = [new("59030-Dialogue.mod", "Tinfist", 50000, null)],
        ["56786-Dialogue.mod"] = [new("56889-Dialogue.mod", "The Red Bandit", 10000, "the swamps")],
        ["56787-Dialogue.mod"] =
        [
            new("56887-Dialogue.mod", "Buzan", 20000, "the swamplands"),
            new("56888-Dialogue.mod", "Dimak", 20000, "the swamplands"),
        ],
        ["56788-Dialogue.mod"] = [new("56824-Dialogue.mod", "The Preacher", 15000, "the desert region")],
        ["56789-Dialogue.mod"] = [new("56789-Dialogue.mod", "Butcher Of Black Scratch", 10000, null)],
        ["56790-Dialogue.mod"] = [new("56825-Dialogue.mod", "The Canyonlands Killer", 10000, "the Eastern trade route")],
        ["56791-Dialogue.mod"] = [new("56870-Dialogue.mod", "Blue Eyes", 10000, null)],
        ["56792-Dialogue.mod"] = [new("56892-Dialogue.mod", "Razor", 10000, null)],
        ["64699-Dialogue.mod"] = [new("56730-Dialogue.mod", "Ghost", 10000, "camped in the Spider Plains")],
        ["65005-Dialogue.mod"] = [new("65004-Dialogue.mod", "Simion", 20000, "the desert")],
        ["65254-Dialogue.mod"] = [new("62981-Dialogue.mod", "Savant the Skin Eater", 50000, "the Forbidden Zone, south of the Great Desert")],
        ["95810-Dialogue.mod"] = [new("95756-__december17.mod", "Valamon", 50000, "the Forbidden Zone")],
        ["98165-Dialogue.mod"] = [new("98164-Dialogue.mod", "Tora The Gutless", 10000, "the Stenn sands")],
        ["98227-Dialogue.mod"] = [new("98227-__March 18.mod", "Gutterhead", 10000, "south of the desert, beyond the Eye")],
        ["98632-Dialogue.mod"] = [new("96263-rebirth.mod", "Gorrillo", 60000, "somewhere in the Forbidden Zone")],
        ["98646-Dialogue.mod"] =
        [
            new("96409-rebirth.mod", "Screamer", 20000, "various cities across the land"),
            new("96407-rebirth.mod", "Ponk", 20000, "various cities across the land"),
        ],
    };

    /// <summary>The poster's words on one board entry; null for an entry this table does not hold.</summary>
    public static Wanted? Of(string poster, string key) =>
        All.TryGetValue(poster, out var named) ? Array.Find(named, w => w.Key == key) : null;
}
