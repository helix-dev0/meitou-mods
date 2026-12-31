using Foreman.Core;

namespace Foreman.Gear;

/// <summary>What someone has in a slot now. <paramref name="Locked"/>: it cannot come off.</summary>
readonly record struct Has(string Record, int Grade, float Score, bool Locked);

/// <summary>Someone to dress: their outfit's rules and what they have, both by <see cref="GearSlot"/>.</summary>
sealed record Wanter(IReadOnlyList<SlotRule> Rules, Has?[] Worn);

/// <summary>A piece that can be had.</summary>
readonly record struct Candidate(GearSlot Slot, string Record, int Grade);

/// <summary>
/// Shares the pieces out. Pure: plain inputs, no world. Each piece goes to one person, each person gets at most one piece per slot, and only one that is
/// clearly better than what they have, or the same item in a better grade. Nobody's gear gets worse, so nothing goes back and forth.
/// </summary>
static class Chooser
{
    /// <summary>How much better another item has to score (Auto Equip's "worth").</summary>
    public const float Margin = 0.06f;
    /// <summary>For the head: most hats differ by less than <see cref="Margin"/>.</summary>
    public const float HeadMargin = 0.02f;

    /// <summary>An empty slot is worth this: any piece of armour that helps, any weapon at all.</summary>
    public static float Nothing(GearSlot slot) => slot switch
    {
        GearSlot.Weapon or GearSlot.Crossbow => -2,
        GearSlot.Bolts => -1000,
        _ => 0,
    };

    /// <param name="score">
    /// How good a piece (by index) is for a wanter (by index) under the focus of their slot's rule; null when they cannot wear or use it.
    /// </param>
    /// <returns>Who gets what, the pieces asked for by name first, then the biggest gains.</returns>
    public static List<(int Wanter, int Piece)> Choose(IReadOnlyList<Wanter> wanters, IReadOnlyList<Candidate> pieces, IReadOnlyList<GearSlot> slots,
        Func<int, int, float?> score)
    {
        var offers = new List<(int Tier, float Gain, int Wanter, int Piece)>();
        for (int w = 0; w < wanters.Count; w++)
        {
            foreach (var slot in slots)
            {
                var rule = wanters[w].Rules[(int)slot];
                var has = wanters[w].Worn[(int)slot];
                if (rule.Mode == SlotMode.Leave || has is { Locked: true }) continue;

                for (int p = 0; p < pieces.Count; p++)
                {
                    var piece = pieces[p];
                    if (piece.Slot != slot) continue;

                    if (rule.Mode == SlotMode.Item)
                    {
                        // The named item: any of it when they wear something else, else only a better one.
                        if (piece.Record != rule.Item || has is { } same && same.Record == rule.Item && piece.Grade <= same.Grade) continue;
                        if (score(w, p) is null) continue;

                        offers.Add((0, has?.Record == rule.Item ? piece.Grade - has.Value.Grade : 100 + piece.Grade, w, p));
                    }
                    // Anything that helps at all goes into an empty slot (boots and hats score little); replacing needs a clear gain.
                    else if (score(w, p) is { } value && value - (has?.Score ?? Nothing(slot)) is var gain
                        && (has is not { } old ? gain > 0 : old.Record == piece.Record && piece.Grade > old.Grade ? gain > 0
                            : gain >= (slot == GearSlot.Head ? HeadMargin : Margin)))
                    {
                        offers.Add((1, gain, w, p));
                    }
                }
            }
        }
        offers.Sort(static (a, b) => a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier) : a.Gain != b.Gain ? b.Gain.CompareTo(a.Gain)
            : a.Wanter != b.Wanter ? a.Wanter.CompareTo(b.Wanter) : a.Piece.CompareTo(b.Piece));

        var chosen = new List<(int, int)>();
        var filled = new HashSet<(int, GearSlot)>();
        var taken = new HashSet<int>();
        foreach (var (_, _, w, p) in offers)
        {
            if (taken.Contains(p) || !filled.Add((w, pieces[p].Slot))) continue;
            taken.Add(p);
            chosen.Add((w, p));
        }
        return chosen;
    }
}
