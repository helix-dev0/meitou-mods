using Meitou.Simulation;

namespace Foreman.Core;

/// <summary>The columns of the grid, in the order they are shown. Saved and sent as numbers: only ever add at the end.</summary>
public enum Category : byte { Medic, Build, Farm, Cook, Mine, Refine, Research, Smith, Craft, Haul, Train, CleanUp, Guard }

/// <summary>A cell of the grid: 1 (most important) to 4, or 0 for off.</summary>
public static class Priority
{
    public const byte Off = 0, First = 1, Last = 4;
    public static readonly int Columns = Enum.GetValues<Category>().Length;
    public static bool Valid(int value) => value is >= Off and <= Last;
    /// <summary>What a click does: 1, 2, 3, 4, off, and round again; <paramref name="back"/> the other way.</summary>
    public static byte Step(byte now, bool back) => (byte)((now + (back ? Last : 1)) % (Last + 1));
}

/// <summary>Who a station takes, from the people whose turn it is (from Work Manager's StationRule).</summary>
public enum StationRule : byte { Best, Anyone, AtLeast, Below, Lowest, Off }

/// <summary>A clan's choice for one station. <paramref name="Workers"/> 0: as many as it holds.</summary>
public readonly record struct StationSetting(StationRule Rule, int Threshold, int Workers)
{
    public const int MostThreshold = 1000, MostWorkers = 20;
    public static readonly StationSetting Default = new(StationRule.Best, 0, 0);
    public bool Valid => Enum.IsDefined(Rule) && Threshold is >= 0 and <= MostThreshold && Workers is >= 0 and <= MostWorkers;
}

/// <summary>Whether someone may leave the walls for their work, by themselves; a player's own orders are not touched.</summary>
public enum WallRule : byte
{
    /// <summary>From a save of before 0.3.0: settled by the first plan (<see cref="IWork.Step"/>), so nobody loses the work they had out there.</summary>
    Unset,
    Stay,
    Leave,
}

/// <summary>What of a squad Optimize keeps up by itself.</summary>
[Flags]
public enum AutoParts : byte { None = 0, Work = 1, Gear = 2 }

/// <summary>The clan-wide switches behind the cog.</summary>
[Flags]
public enum BaseSettings : byte
{
    None = 0,
    /// <summary>Everyone free helps with a ripe farm.</summary>
    HarvestCrews = 1,
    /// <summary>Empty machines are topped up from storage.</summary>
    TopUp = 2,
    /// <summary>People get other stations below their own, for when theirs has nothing to do.</summary>
    Backups = 4,
    /// <summary>Outfits are kept up without being asked. Off: only Equip now.</summary>
    KeepUpGear = 8,
    /// <summary>Of before 0.3.0, when leaving the walls was for the whole clan: only read from old saves, to settle <see cref="WallRule.Unset"/>, and
    /// then taken away. No command sets it.</summary>
    OutsideWalls = 16,
    /// <summary>Poor gear off the dead goes into the Item Furnace instead of a storage.</summary>
    MeltScrap = 32,
    /// <summary>What a clan starts with.</summary>
    All = HarvestCrews | TopUp | Backups | KeepUpGear,
    Known = All | MeltScrap,
}

/// <summary>What an outfit has a say in. Backpacks, belts and hip spares are never touched. Saved as numbers: only ever add at the end.</summary>
public enum GearSlot : byte { Head, Body, Shirt, Legs, Boots, Weapon, Crossbow, Bolts }

public enum SlotMode : byte
{
    /// <summary>Whatever they wear there stays.</summary>
    Leave,
    /// <summary>The best piece in storage by the rule's focus.</summary>
    Best,
    /// <summary>That item, the best one there is of it.</summary>
    Item,
}

/// <summary>What "best" weighs (from Auto Equip's Focus).</summary>
public enum Focus : byte { Protection, Damage, Fists, Crossbow, Stealth, Speed }

/// <summary>One slot of an outfit. <paramref name="Item"/> is a record id, for <see cref="SlotMode.Item"/> only.</summary>
public readonly record struct SlotRule(SlotMode Mode, Focus Focus, string Item)
{
    public const int MostItem = 200;
    public static readonly SlotRule Leave = new(SlotMode.Leave, Focus.Protection, "");
    public bool Valid => Enum.IsDefined(Mode) && Enum.IsDefined(Focus) && Item is { Length: <= MostItem } && (Mode == SlotMode.Item) == (Item.Length > 0);
}

/// <summary>Which of Optimize's own outfits one is (<c>Gear/AutoOutfits.cs</c>). Saved as numbers: only ever add at the end.</summary>
public enum AutoKind : byte { None, Crossbow, Melee, Fists, Protection }

/// <summary>A named outfit of a clan, with one rule per <see cref="GearSlot"/>. Never changed in place.</summary>
public sealed record Outfit(int Id, string Name, IReadOnlyList<SlotRule> Slots)
{
    /// <summary>As an id: no outfit; and, for a person, whatever their squad has.</summary>
    public const int None = 0, AsSquad = -1;
    public const int MostName = 40, Most = 50;
    public static readonly int SlotCount = Enum.GetValues<GearSlot>().Length;
    public SlotRule this[GearSlot slot] => Slots[(int)slot];
    /// <summary>Set on an outfit Optimize made, and kept through every change: that is how it is found again whatever it is called.</summary>
    public AutoKind Kind { get; init; }
    public bool Valid => Name is { Length: > 0 and <= MostName } && Slots.Count == SlotCount && Slots.All(s => s.Valid) && Enum.IsDefined(Kind);
}
