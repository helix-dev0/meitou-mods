using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;
using Meitou.Localisation;
using Meitou.Modding;
using Meitou.Simulation.Trading;

namespace Stockroom.Window;

/// <summary>
/// Names, item kinds and prices from the player's own game data, which a joined client has too. Everything is worked out on first use and kept.
/// </summary>
sealed class GameFacts(ModContext context) : IFacts
{
    readonly Dictionary<string, string> _names = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _prices = new(StringComparer.Ordinal);
    Recipes? _recipes;
    Market? _market;
    bool _priceless;

    sealed class Recipes
    {
        public HashSet<string> Grown = new(StringComparer.Ordinal), Cooked = new(StringComparer.Ordinal), Worked = new(StringComparer.Ordinal),
            Water = new(StringComparer.Ordinal), Mines = new(StringComparer.Ordinal);
    }

    string Name(string record)
    {
        if (_names.TryGetValue(record, out var name)) return name;
        return _names[record] = context.Data.Find(record)?.Name?.Trim() is { Length: > 0 } found ? ShownText.Record(record, found) : record;
    }

    public string ItemName(string item) => Name(item);
    public string BuildingName(string building) => Name(building);
    public bool IsWater(string item) => Read().Water.Contains(item);
    public bool IsMine(string building) => Read().Mines.Contains(building);

    public ItemKind Kind(string item)
    {
        var recipes = Read();
        var record = context.Data.Find(item);
        var type = record?.Type;
        return Kinds.Of(new ItemTraits(
            type is FcsRecordType.Weapon or FcsRecordType.Crossbow,
            type is FcsRecordType.Armour or FcsRecordType.Container or FcsRecordType.LimbReplacement,
            type == FcsRecordType.Item ? record!.GetInt("item function") : 0,
            recipes.Grown.Contains(item), recipes.Cooked.Contains(item), recipes.Worked.Contains(item)));
    }

    /// <summary>The game's base value of an ordinary one (Market.BaseValue); 0 when there is none to show.</summary>
    public int Price(string item)
    {
        if (_prices.TryGetValue(item, out int price)) return price;
        if (_priceless) return 0;
        try
        {
            // The seed only rolls town factors, which the base value does not read.
            _market ??= new Market(context.Population, 0);
            price = _market.Items.Create(item) is { } unit ? _market.BaseValue(unit) : 0;
        }
        catch (Exception e)
        {
            _priceless = true;
            context.LogError("prices are left out: " + e.Message);
            return 0;
        }
        return _prices[item] = price;
    }

    /// <summary>One pass over the buildings and research: who grows, cooks, makes and takes what.</summary>
    Recipes Read()
    {
        if (_recipes is not null) return _recipes;
        var found = new Recipes();
        var db = context.Data;
        var weapons = false;

        foreach (var building in db.OfType(FcsRecordType.Building))
        {
            foreach (var part in building.GetReferences("construction")) found.Worked.Add(part.TargetStringId);
            if (building.GetReferences("functionality") is not [var link, ..] || db.Find(link.TargetStringId) is not { } function) continue;

            bool farm = building.GetReferences("farm data").Count > 0;
            int does = function.GetInt("function", -1);
            var made = function.GetReferences("produces") is [var product, ..] ? db.Find(product.TargetStringId) : null;
            if (made is not null) found.Worked.Add(made.StringId);
            bool food = made is not null && Kinds.IsFood(made.GetInt("item function"));
            foreach (var input in function.GetReferences("consumes"))
            {
                found.Worked.Add(input.TargetStringId);
                if (farm || food) found.Cooked.Add(input.TargetStringId);
            }
            if (made is not null)
            {
                if (farm) found.Grown.Add(made.StringId);
                Ingredients(made, food, found);
            }

            int resource = function.GetInt("world resource mining");
            if (made is not null && (resource == MachineData.WaterResource || does == MachineData.RainCollectorFunction))
                found.Water.Add(made.StringId);
            if (does is MachineData.MineFunction or MachineData.NaturalMineFunction && resource != MachineData.WaterResource && !farm)
                found.Mines.Add(building.StringId);

            if (does != CraftBench.CraftingFunction) continue;
            weapons |= function.GetReferences("weapon crafts").Count > 0;
            foreach (string list in (ReadOnlySpan<string>)["item crafts", "armour crafts", "crossbow crafts", "backpack crafts", "robotics crafts"])
                foreach (var craft in function.GetReferences(list))
                    if (db.Find(craft.TargetStringId) is { } thing)
                        Ingredients(thing, Kinds.IsFood(thing.GetInt("item function")), found);
        }

        if (weapons)
            foreach (var weapon in db.OfType(FcsRecordType.Weapon)) Ingredients(weapon, false, found);
        foreach (var research in db.OfType(FcsRecordType.Research))
            foreach (var cost in research.GetReferences("cost")) found.Worked.Add(cost.TargetStringId);

        return _recipes = found;
    }

    static void Ingredients(GameRecord made, bool food, Recipes found)
    {
        foreach (var ingredient in made.GetReferences("ingredients"))
        {
            found.Worked.Add(ingredient.TargetStringId);
            if (food) found.Cooked.Add(ingredient.TargetStringId);
        }
    }
}
