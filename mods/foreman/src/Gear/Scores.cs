using CoreMathSharp;
using Foreman.Core;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.Gameplay.Combat;
using Meitou.Simulation.Combat;

namespace Foreman.Gear;

/// <summary>What of a wearer's skills decides how good a weapon is for them.</summary>
readonly record struct Wearer(float Strength, float Dexterity, float Crossbows,
    float Katanas, float Sabres, float Hackers, float HeavyWeapons, float Blunt, float Polearms)
{
    public float Skill(StatsEnumerated skill) => skill switch
    {
        StatsEnumerated.Katanas => Katanas,
        StatsEnumerated.Sabres => Sabres,
        StatsEnumerated.Hackers => Hackers,
        StatsEnumerated.HeavyWeapons => HeavyWeapons,
        StatsEnumerated.Blunt => Blunt,
        StatsEnumerated.Polearms => Polearms,
        _ => 0,
    };
}

/// <summary>
/// How good a piece is for a focus, from the game's own armour and damage formulas (Scores.cs of Meitou Auto Equip by Sivert Gullberg Hansen). Pure: game
/// data and plain numbers in, a number out; null for a record that is no such piece.
/// </summary>
sealed class Scores(CombatDatabase combat, float strengthDiffMax, float strengthDiff1X, float minStrengthXp)
{
    // How much each thing counts. The factors (dodge, speed...) multiply across the pieces someone wears, so their logarithms add up.
    readonly record struct Weights(float Protect, float Damage, float Swing, float Attack, float Defence, float Dodge, float Dexterity, float Run,
        float Unarmed = 0, float Aim = 0, float Stealth = 0);

    static Weights Of(Focus focus) => focus switch
    {
        Focus.Protection => new(3f, 0.4f, 0.4f, 0.5f, 1f, 0.1f, 0.2f, 0.2f),
        Focus.Damage => new(1.1f, 1.5f, 1.3f, 1.5f, 0.8f, 0.1f, 1f, 0.4f),
        Focus.Fists => new(0.7f, 1.2f, 1.2f, 1.5f, 0.5f, 1.5f, 1f, 0.5f, Unarmed: 1.5f),
        Focus.Crossbow => new(0.9f, 0, 0, 0, 0.3f, 0.2f, 0.8f, 0.5f, Aim: 2f),
        Focus.Stealth => new(0.3f, 0.3f, 0.3f, 0.3f, 0.3f, 0.6f, 0.5f, 0.8f, Stealth: 2f),
        _ => new(0.4f, 0.1f, 0.1f, 0.1f, 0.1f, 0.2f, 0.8f, 3f),
    };

    readonly Dictionary<(string, int), ArmourPiece?> _pieces = [];
    string[]? _parts;

    // The body parts armour is made for; the rare ones belong to animals and other odd bodies.
    string[] Parts => _parts ??= [.. combat.Armours.SelectMany(a => a.Coverage).GroupBy(c => c.PartStringId)
        .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Take(7).Select(g => g.Key)];

    /// <summary>The level the game shows as a grade: pieces are compared by it, or people would change between things that look the same.</summary>
    public static int Grade(int level) => level < 18 ? 5 : level < 38 ? 20 : level < 58 ? 40 : level < 78 ? 60 : level < 93 ? 80 : 95;

    ArmourPiece? Piece(string record, int level)
    {
        if (_pieces.TryGetValue((record, level), out var piece)) return piece;
        piece = combat.Armour(record) is { } a ? ArmourPiece.Create(a, ArmourPiece.QualityOf(a, level), ArmourPiece.Graded(a, level)) : null;
        return _pieces[(record, level)] = piece;
    }

    public float? Armour(Focus focus, string record, int level)
    {
        if (Piece(record, Grade(level)) is not { } p) return null;
        var w = Of(focus);
        var a = p.Data;
        float covered = 0;
        foreach (string part in Parts) covered += a.CoverageOf(part) * 0.01f * (part == ArmourData.ChestPartId ? 1.5f : 1);
        float protect = covered / (Parts.Length + 0.5f) * (0.5f * p.CutDefence + 0.35f * p.BluntDefence + 0.15f * MathF.Min(p.PierceDefence * 0.01f, 1));
        return w.Protect * protect * 2
            + w.Damage * Ln(a.DamageOutputMult) + w.Swing * Ln(p.CombatSpeed) + w.Dodge * Ln(a.DodgeMult) + w.Dexterity * Ln(a.DexterityMult) + w.Run * Ln(p.Athletics)
            + 0.01f * (w.Attack * a.CombatAttackBonus + w.Defence * a.CombatDefenceBonus + w.Unarmed * a.UnarmedBonus)
            + w.Aim * (Ln(a.RangedSkillMult) + 0.005f * a.PerceptionBonus) + w.Stealth * (Ln(p.Stealth) + 0.7f * Ln(a.AssassinationMult));
    }

    static float Ln(float factor) => StrictMathF.Log(Math.Clamp(factor, 0.05f, 5));

    /// <summary>A melee weapon; fists and records that are none give null.</summary>
    public float? Weapon(Focus focus, in Wearer who, string record, string company, string material, int level)
    {
        if (combat.Weapon(record) is not { IsUnarmed: false } data) return null;
        var weapon = WeaponInstance.Create(Grade(level) * 0.01f, data, combat.Manufacturer(company), combat.WeaponMaterial(material), combat.Constants);
        float damage = DamageFormulas.Packet(who.Skill(weapon.Skill), who.Dexterity, who.Strength, weapon, TargetKind.Human, null, 1, combat.Constants).Sum;
        return Ln(damage * Handling(who, weapon) / 50) + 0.01f * (weapon.Stats.AttackMod + (focus == Focus.Protection ? 1.5f : 1) * weapon.Stats.DefenceMod)
            + 0.01f * who.Skill(weapon.Skill);      // the kind they've trained with
    }

    // How fast they swing it: a weapon that weighs more than their strength can take is slow.
    float Handling(in Wearer who, WeaponInstance weapon)
    {
        float over = MathF.Max(0, weapon.Stats.CombatWeight - who.Strength);
        float most = strengthDiffMax > 0 ? strengthDiffMax : 1;
        float raw = minStrengthXp + Math.Clamp(over / MathF.Max(0.01f, strengthDiff1X), 0, most);
        return 1 - 0.5f * Math.Clamp(raw / most, 0, 1);
    }

    public float? Crossbow(in Wearer who, string record, int level)
    {
        if (combat.Crossbow(record) is not { } x) return null;
        var stats = CrossbowInstance.Create(Grade(level) * 0.01f, x, combat.Constants, 1).Stats;
        float reload = RangedFormulas.ReloadTime(RangedFormulas.SkillBlend(who.Crossbows, who.Dexterity), stats.ReloadMin, stats.ReloadMax);
        return Ln((stats.PierceMin + stats.PierceMax) / 2f * Math.Max(1, x.NumShots) / (reload + 1.5f) / 10) + 0.0001f * stats.Range - 0.05f * stats.AccuracyDeviation;
    }

    /// <summary>A one-handed or two-handed blade, stick or the like: what the weapon slot takes.</summary>
    public bool IsWeapon(string record) => combat.Weapon(record) is { IsUnarmed: false };

    public bool NeedsBolts(string bow) => combat.Crossbow(bow) is { InfiniteAmmo: false };

    /// <summary>How much that crossbow likes these bolts (0 most); -1 when it cannot shoot them.</summary>
    public int AmmoRank(string bow, string ammo)
    {
        if (combat.Crossbow(bow) is not { } x) return -1;
        for (int k = 0; k < x.AmmoCount; k++)
            if (x.AmmoAt(k) == ammo) return k;
        return -1;
    }
}
