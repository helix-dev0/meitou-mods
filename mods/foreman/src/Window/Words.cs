using Foreman.Core;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Movement;

namespace Foreman.Window;

/// <summary>What the window calls things. The player is new to Kenshi: each thing says what it does.</summary>
static class Words
{
    public static readonly string[] Numbers = ["", "1", "2", "3", "4"];

    public static readonly string[] Columns = ["Medic", "Build", "Farm", "Cook", "Mine", "Refine", "Research", "Smith", "Craft", "Haul", "Train", "Clean up", "Guard"];

    public static readonly string[] ColumnTips =
    [
        "Medic: treats and rescues the hurt.\nTakes a first aid kit.",
        "Build: builds and repairs.",
        "Farm: grows and harvests crops.",
        "Cook: makes food at stoves and the like.",
        "Mine: digs stone and ore.",
        "Refine: turns raw materials into plates, building materials, fabric and such.",
        "Research: works the research bench.",
        "Smith: makes weapons, armour and crossbows.",
        "Craft: works the other benches.",
        "Haul: carries goods into storage.",
        "Train: practises on training dummies.",
        "Clean up: strips dead bandits at your outpost, stores their gear and burns them.\nBurning needs a Corpse Furnace.",
        "Guard: mans a turret of your outpost.\n1: at a turret all day.\n2, 3, 4: works, and is called to a turret when someone there sees enemies.\nThe lower number gets a turret first.",
    ];

    public static string Column(Category c) => Columns[(int)c];

    public static string Priority(Category column, byte value) => (column, value) switch
    {
        (Category.Guard, 0) => "empty (never mans a turret)",
        (Category.Guard, 1) => "1 (at a turret all day)",
        (Category.Guard, _) => $"{value} (works, called to a turret when enemies are near)",
        _ => Priority(value),
    };

    public static string Priority(byte value) => value switch
    {
        0 => "off (never does this)",
        1 => "priority 1 (first)",
        4 => "priority 4 (last)",
        _ => $"priority {value}",
    };

    public static ReadOnlySpan<StatsEnumerated> Skills(Category column) => column switch
    {
        Category.Medic => [StatsEnumerated.Medic],
        Category.Build => [StatsEnumerated.Engineering],
        Category.Farm => [StatsEnumerated.Farming],
        Category.Cook => [StatsEnumerated.Cooking],
        Category.Mine or Category.Refine => [StatsEnumerated.Labouring],
        Category.Research => [StatsEnumerated.Science],
        Category.Smith => [StatsEnumerated.SmithingWeapon, StatsEnumerated.SmithingArmour, StatsEnumerated.SmithingBow],
        Category.Craft => [StatsEnumerated.Engineering, StatsEnumerated.Robotics, StatsEnumerated.SmithingArmour],
        Category.Haul => [StatsEnumerated.Strength],
        _ => [],
    };

    public static string Skill(StatsEnumerated stat) => stat switch
    {
        StatsEnumerated.Medic => "Field medic skill",
        StatsEnumerated.SmithingWeapon => "Weapon smith skill",
        StatsEnumerated.SmithingArmour => "Armour smith skill",
        StatsEnumerated.SmithingBow => "Crossbow smith skill",
        StatsEnumerated.Strength => "Strength",
        _ => $"{stat} skill",
    };

    /// <summary>The words of the character panel for a task, when the game says nothing closer.</summary>
    public static string Task(CharacterTask task) => task switch
    {
        CharacterTask.GoTo => "Moving",
        CharacterTask.Follow => "Following",
        CharacterTask.Attack => "Attacking",
        CharacterTask.Treat => "Giving first aid",
        CharacterTask.Rest => "Resting",
        CharacterTask.PickUp => "Picking up",
        CharacterTask.Build => "Building",
        CharacterTask.Dismantle => "Dismantling",
        CharacterTask.DeliverMaterials => "Delivering materials",
        CharacterTask.FetchMaterials => "Collecting resource",
        CharacterTask.Operate => "Operating machine",
        CharacterTask.Haul => "Hauling",
        CharacterTask.Sleep => "Sleeping",
        CharacterTask.Talk => "Talking",
        _ => "Aimless",
    };

    /// <summary>Whether a gear or clean-up note says what holds someone up rather than what they are doing (GearKeeper, Cleaner).</summary>
    public static bool HoldsUp(string note) => note is not ("Equip now" or "Putting gear away" or "Nothing better in storage" or "Stopped" or "Given another order")
        && !note.StartsWith("Fetching ", StringComparison.Ordinal) && !note.StartsWith("Stripping ", StringComparison.Ordinal)
        && !note.StartsWith("Burning ", StringComparison.Ordinal);

    public const string NoTurret = "No free turret";

    /// <summary>What the Doing column says of someone who stands without work; empty for anyone else.</summary>
    public static string Idle(IdleWhy why) => why switch
    {
        IdleWhy.NoWork => "No work left",
        IdleWhy.PackFull => "Pack is full",
        _ => "",
    };

    /// <summary>The line beside Optimize, for <paramref name="idle"/> people without work.</summary>
    public static string Holdup(Holdup held, string item, int idle) => held.Kind switch
    {
        HoldupKind.NoRoom => $"{item} has no room",
        HoldupKind.NoInput => $"No {item} for the {held.Station}",
        HoldupKind.NoPower => $"No power at the {held.Station}",
        HoldupKind.PacksFull => "Packs are full",
        _ => idle == 1 ? "No work left for 1 person" : $"No work left for {idle} people",
    };

    /// <summary>What helps.</summary>
    public static string HoldupTip(Holdup held, string item) => held.Kind switch
    {
        HoldupKind.NoRoom => $"No storage has room for {item}.\nBuild another storage, or open a station that uses it.",
        HoldupKind.NoInput => $"There is no {item} to fetch.\nOpen a station that makes it, or put some in storage.",
        HoldupKind.NoPower => "Build more generators or batteries,\nor switch off machines you can spare.",
        HoldupKind.PacksFull => "A full machine has to be emptied first, and their packs have no room.\nEmpty their packs, or build storage for what it makes.",
        _ => "Every station they can take is taken or has nothing to do.\nBuild more, or open closed ones on the Stations page.",
    };

    public static readonly string[] Rules = ["Best skill", "Anyone", "Skill at least", "Skill below", "Lowest skill"];

    public static readonly string[] RuleTips =
    [
        "Who goes: the free person with the highest skill.",
        "Who goes: whoever is least needed elsewhere.",
        "Who goes: only people at or above the skill number, best first.",
        "Who goes: only people under the skill number, to train them up.",
        "Who goes: the free person with the lowest skill, to train them up.",
    ];

    public static readonly string[] Slots = ["Head", "Body", "Shirt", "Legs", "Boots", "Weapon", "Crossbow", "Bolts"];

    public static readonly string[] Focuses = ["Protection", "Damage", "Fist fighting", "Shooting", "Sneaking", "Running speed"];

    public static readonly string[] FocusTips =
    [
        "Best for staying alive: armour that covers and protects.",
        "Best for hitting hard.",
        "Best for fighting without a weapon.",
        "Best for crossbow shooting.",
        "Best for sneaking and knock-outs.",
        "Best for running fast.",
    ];
}
