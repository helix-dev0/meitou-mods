namespace Stockroom.Window;

/// <summary>The item tabs under "All", in their order.</summary>
enum ItemKind { Materials, FoodFarm, Medical, Weapons, Armour, Other }

/// <summary>What the game's data says about an item, as far as its tab goes.</summary>
/// <param name="Function">The record's <c>item function</c>, 0 for none.</param>
/// <param name="FarmGrown">A farm grows it.</param>
/// <param name="FoodInput">A farm or a machine that makes food takes it.</param>
/// <param name="Worked">A machine or a building makes or takes it.</param>
readonly record struct ItemTraits(bool Weapon, bool Armour, int Function, bool FarmGrown, bool FoodInput, bool Worked);

/// <summary>
/// The item tabs: weapons and armour by record type; first aid, splints and repair kits are Medical; food, and
/// anything a farm grows or a food machine uses, is Food &amp; farm; anything else a machine or building works with is Materials; the rest is Other.
/// </summary>
static class Kinds
{
    public const int FirstAidKit = 1, SplintKit = 2, Food = 3, RepairKit = 12, RawFood = 15;

    public static readonly string[] Names = ["Materials", "Food & farm", "Medical", "Weapons", "Armour", "Other"];

    public static bool IsFood(int function) => function is Food or RawFood;

    public static ItemKind Of(in ItemTraits t)
    {
        if (t.Weapon) return ItemKind.Weapons;
        if (t.Armour) return ItemKind.Armour;
        if (t.Function is FirstAidKit or SplintKit or RepairKit) return ItemKind.Medical;
        if (IsFood(t.Function) || t.FarmGrown || t.FoodInput) return ItemKind.FoodFarm;
        return t.Worked ? ItemKind.Materials : ItemKind.Other;
    }
}

/// <summary>What the lists need to know of the game: names in the player's language and a few facts from its data.</summary>
interface IFacts
{
    string ItemName(string item);
    ItemKind Kind(string item);
    string BuildingName(string building);
    /// <summary>Water has no lines in the chain.</summary>
    bool IsWater(string item);
    /// <summary>A rock or a mine: nobody "mines" at anything else.</summary>
    bool IsMine(string building);
}
