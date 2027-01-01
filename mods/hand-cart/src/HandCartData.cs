using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace HandCart;

/// <summary>
/// How a hand cart is got, as records added in the data phase: the item, the research and weapon smith recipe that make it,
/// and the shops that sell it. A base-game record that is missing, or no longer what it was, is logged and left alone.
/// </summary>
internal static class HandCartData
{
    // This mod's own records. Saves name them, so they never change.
    public const string ItemId = "1-HandCart.mod";
    public const string ResearchId = "2-HandCart.mod";

    public const int Price = 1000, IronPlates = 4, Books = 1, ResearchLevel = 1, ResearchTime = 4;

    const string IronPlate = "42159-gamedata.base";
    const string Book = "16855-nodes_otto1.mod";
    const string BasicWeaponSmithing = "52323-rebirth.mod";

    /// <summary>The weapon smith's three levels: all three, so upgrading the smithy keeps the recipe.</summary>
    static readonly string[] Smiths = ["2035-gamedata.base", "2103-gamedata.base", "2104-gamedata.base"];

    /// <summary>BUILDING_FUNCTIONALITY <c>function</c> of a crafting bench.</summary>
    const int Crafting = 10;

    /// <summary>
    /// The shop lists that sell it and its weight in each, against the list's other goods: adventure shops, travel and boot
    /// shops, general trade shops and animal sellers. A restock draws it only sometimes.
    /// </summary>
    static readonly (string List, int Weight)[] Shops =
    [
        ("50386-rebirth.mod", 14),
        ("1028-gamedata.base", 20),
        ("1386-gamedata.base", 6),
        ("63751-rebirth.mod", 10),
    ];

    public static void Edit(ModDataContext context)
    {
        var item = Item(context);
        if (Found(context, IronPlate, FcsRecordType.Item))
        {
            item.References["ingredients"] = [new FcsReference(IronPlate, IronPlates * 100, 0, 0)];
            Research(context);
            // v0: how many the bench's output holds.
            foreach (var smith in Smiths)
                if (Found(context, smith, FcsRecordType.BuildingFunctionality))
                {
                    if (context.Data.Find(smith)!.GetInt("function") == Crafting)
                        context.Edit(smith).References["item crafts"] = [new FcsReference(ItemId, 1, 0, 0)];
                    else context.Log($"{smith} is no crafting bench any more: no hand cart recipe there.");
                }
        }
        // Without its material the cart would cost nothing to make, so it is not craftable at all.

        foreach (var (list, weight) in Shops)
            if (Found(context, list, FcsRecordType.VendorList))
                context.Edit(list).References["items"] = [new FcsReference(ItemId, weight, 0, 0)];
    }

    static bool Found(ModDataContext context, string id, FcsRecordType type)
    {
        if (context.Data.Find(id) is { } record && record.Type == type) return true;
        context.Log($"{id} ({type}) is not in the game data: left out.");
        return false;
    }

    static FcsRecord Item(ModDataContext context)
    {
        var item = context.Add(ItemId, FcsRecordType.Item, "Hand cart");
        // 8 by 6 of a person's 8 by 10 main grid: nobody carries two there.
        item.Ints["inventory footprint width"] = 8;
        item.Ints["inventory footprint height"] = 6;
        item.Ints["inventory sound"] = 1;
        item.Ints["item function"] = 0;
        item.Ints["persistent"] = 0;
        item.Ints["production time"] = 8;
        item.Ints["slot"] = 7;
        item.Ints["stackable"] = 1;
        item.Ints["value"] = Price;
        item.Floats["charges"] = 1;
        item.Floats["quality"] = 1;
        item.Floats["profitability"] = 0.5f;
        item.Floats["weight kg"] = 25;
        item.Bools["trade item"] = true;
        item.Bools["has collision"] = true;
        item.Bools["artifact"] = false;
        item.Bools["food crop"] = false;
        item.Strings["description"] = "A two-wheeled hand cart, knocked down for carrying. Right-click it to set it down in front of you. "
            + "One person pulls it; it takes a heavy load and one injured friend.";
        item.Filenames["mesh"] = "handcart_item.mesh";
        item.Filenames["physics file"] = @".\data\items\meshes\Item_Generic.xml";
        // The icon is the cart standing on its wheels, drawn by art/icon.py: the game's own drawing of the item's mesh (the cart knocked
        // down) came out speckled and dim. A mod's icons folder is in the game's Icons resource group, where a record's icon is looked for.
        item.Bools["auto icon image"] = false;
        item.Filenames["icon"] = "handcart_icon.png";
        return item;
    }

    static void Research(ModDataContext context)
    {
        var research = context.Add(ResearchId, FcsRecordType.Research, "Hand Cart");
        research.Ints["level"] = ResearchLevel;
        research.Ints["time"] = ResearchTime;
        research.Ints["money"] = 0;
        research.Ints["repeats"] = 0;
        research.Floats["production mult"] = 1;
        research.Floats["repeat mult"] = 1;
        research.Bools["blueprint only"] = false;
        research.Bools["is level upgrade"] = false;
        research.Strings["category"] = "Smithing";
        research.Strings["description"] = "Iron plate, two wheels and a pair of shafts: a cart one person can pull, made at a weapon smith.";
        // A bench lists an item only once finished research enables it.
        research.References["enable item"] = [new FcsReference(ItemId, 0, 0, 0)];
        if (Found(context, Book, FcsRecordType.Item)) research.References["cost"] = [new FcsReference(Book, Books, 0, 0)];
        if (Found(context, BasicWeaponSmithing, FcsRecordType.Research))
            research.References["requirements"] = [new FcsReference(BasicWeaponSmithing, 0, 0, 0)];
    }
}
