using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;

namespace BeepsGarage;

/// <summary>
/// Mending what a wreck gave up: a right click on a damaged or wrecked item in a player character's inventory uses up the row's
/// <see cref="PartRow.Repair"/> materials from that inventory and puts the whole item in its place, at a garage of the character's clan (the
/// wagon's things anywhere). All of it or nothing. The engine runs it in the serial step of whoever runs the world (the server, for a joined
/// player).
/// </summary>
static class Repairs
{
    public static void Register(ModContext context)
    {
        foreach (var (broken, whole) in Parts.Broken)
            context.AddItemUse(broken.Id, use => Mend(context, use, broken, whole));
    }

    /// <summary>
    /// The description of the item <paramref name="whole"/> becomes in a wreck: it is where a player reads what mending takes.
    /// </summary>
    public static string Describe(ModDataContext context, PartRow whole) =>
        $"Broken in a wreck. Right-click it {(whole.Anywhere ? "" : "at a garage of your clan ")}to repair it, with "
        + $"{List(whole.Repair, id => context.Data.Find(id)?.Name)} in your inventory.";

    static string List((string Item, int Count)[] items, Func<string, string?> name) =>
        string.Join(", ", items.Select(i => $"{i.Count}x {name(i.Item) ?? i.Item}"));

    /// <summary>Always true: the click is used, so a refused item stays where it was.</summary>
    static bool Mend(ModContext context, ItemUse use, PartRow broken, PartRow whole)
    {
        var world = use.World;
        if (!world.Characters.TryResolveNext(use.User, out int slot) || world.Characters.Cold(slot) is not { } cold
            || world.SystemOf<PopulationSystem>()?.Data is not { } data) return true;

        ref readonly var hot = ref world.Characters.Next[slot];
        string item = context.Tr(broken.Name);
        if (!hot.Alive || !cold.CarriedBy.IsNone || CharacterFacts.Down(cold) || cold.IsImprisoned)
        {
            world.PostAbout(cold, context.Tr("{1} is in no state to repair the {2}.", cold.Name, item));
            return true;
        }

        if (!whole.Anywhere && Garage.At(world, hot.Position, cold.Faction) is null)
        {
            world.PostAbout(cold, context.Tr("{1} can repair the {2} only at a finished garage of your clan.", cold.Name, item));
            return true;
        }

        var costs = whole.Repair;
        if (costs.Any(c => Carried(use.Inventory, c.Item) < c.Count))
        {
            world.PostAbout(cold, context.Tr("{1} needs {2} to repair the {3}.", cold.Name, List(costs, id => data.Db.Find(id)?.Name), item));
            return true;
        }

        if (data.Items.Create(whole.Id, 1) is not { } mended) return true;

        // Tried on a copy first, so that a full inventory loses nothing.
        var copy = use.Inventory.Copy();
        int place = use.Inventory.All().ToList().IndexOf(use.Item);
        if (place < 0) return true;
        if (!Swap(copy, copy.All().ElementAt(place), mended.Copy(), costs))
        {
            world.PostAbout(cold, context.Tr("{1} has no room for the repaired {2}.", cold.Name, context.Tr(whole.Name)));
            return true;
        }

        Swap(use.Inventory, use.Item, mended, costs);
        return true;
    }

    static int Carried(Inventory inventory, string record) => inventory.All().Where(i => i.Record == record).Sum(i => i.Quantity);

    /// <summary>
    /// Takes <paramref name="costs"/> and one of <paramref name="old"/> out of the inventory and puts <paramref name="mended"/> in; false when
    /// it finds no room.
    /// </summary>
    static bool Swap(Inventory inventory, ItemInstance old, ItemInstance mended, (string Item, int Count)[] costs)
    {
        foreach (var (record, count) in costs)
        {
            int left = count;
            foreach (var stack in inventory.All().Where(i => i.Record == record).ToArray())
                while (left > 0 && stack.Quantity > 0)
                {
                    bool last = stack.Quantity == 1;
                    if (!inventory.RemoveOne(stack)) break;
                    left--;
                    if (last) break;
                }
        }

        inventory.RemoveOne(old);
        return inventory.Add(mended);
    }
}
