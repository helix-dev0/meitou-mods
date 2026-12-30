using Foreman.Core;
using Meitou.Data.Gameplay.Bodies;

namespace Foreman.Gear;

/// <summary>
/// The outfits Optimize gives those who have none: which kind suits someone's skills, and what each kind says. Pure: plain values in and out. They are
/// ordinary outfits once made; a player changes them as any other.
/// </summary>
static class AutoOutfits
{
    /// <summary>Below this in every fighting skill someone does not fight.</summary>
    public const float Fighter = 10;
    /// <summary>How far another skill has to be ahead before someone changes kind.</summary>
    public const float Margin = 5;

    static readonly StatsEnumerated[] Weapons =
    [
        StatsEnumerated.Katanas, StatsEnumerated.Sabres, StatsEnumerated.Hackers, StatsEnumerated.HeavyWeapons, StatsEnumerated.Blunt,
        StatsEnumerated.Polearms,
    ];

    /// <param name="skills">By stat number.</param>
    /// <param name="has">
    /// The kind of the automatic outfit they wear. It stays while its skill is within <see cref="Margin"/> of the best one: someone with a blade and a
    /// crossbow trains both, and would change clothes every time one passed the other.
    /// </param>
    public static AutoKind KindFor(float[] skills, AutoKind has = AutoKind.None)
    {
        float Skill(StatsEnumerated stat) => (int)stat < skills.Length ? skills[(int)stat] : 0;
        float blade = 0;
        foreach (var stat in Weapons) blade = MathF.Max(blade, Skill(stat));
        float bow = Skill(StatsEnumerated.Crossbows), fists = Skill(StatsEnumerated.MartialArts);
        float best = MathF.Max(blade, MathF.Max(bow, fists));
        float? own = has switch { AutoKind.Melee => blade, AutoKind.Crossbow => bow, AutoKind.Fists => fists, _ => null };
        if (own > best - Margin) return has;
        // Someone who has trained their attack but no kind of weapon yet fights with a weapon.
        if (best < Fighter) return Skill(StatsEnumerated.MeleeAttack) >= Fighter ? AutoKind.Melee : AutoKind.Protection;
        return blade >= best ? AutoKind.Melee : bow >= best ? AutoKind.Crossbow : AutoKind.Fists;
    }

    public static string Name(AutoKind kind) => kind switch
    {
        AutoKind.Crossbow => "Auto crossbow",
        AutoKind.Melee => "Auto melee",
        AutoKind.Fists => "Auto fists",
        _ => "Auto protection",
    };

    public static Outfit Make(int id, AutoKind kind)
    {
        var slots = Enumerable.Repeat(SlotRule.Leave, Outfit.SlotCount).ToArray();
        void Best(GearSlot slot, Focus focus) => slots[(int)slot] = new SlotRule(SlotMode.Best, focus, "");

        var armour = kind switch { AutoKind.Crossbow => Focus.Crossbow, AutoKind.Fists => Focus.Fists, _ => Focus.Protection };
        for (var slot = GearSlot.Head; slot <= GearSlot.Boots; slot++) Best(slot, armour);
        if (kind == AutoKind.Melee) Best(GearSlot.Weapon, Focus.Damage);
        if (kind == AutoKind.Crossbow)
        {
            Best(GearSlot.Crossbow, Focus.Crossbow);
            Best(GearSlot.Bolts, Focus.Damage);
        }
        return new Outfit(id, Name(kind), slots) { Kind = kind };
    }
}
