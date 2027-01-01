using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace VehicleFramework.Vehicles;

/// <summary>
/// Picking a vehicle up as the item it packs into (<see cref="VehicleDefinition.PackedItem"/>, <see cref="PickUpVehicleOrder"/>): only one that is
/// undamaged, with nobody at it and nothing in it, so that nothing is lost with it. A wreck is picked up as its
/// <see cref="VehicleDefinition.WreckItem"/>, once nothing is left to take out of it. On a server it must be the character's clan's or nobody's
/// (<see cref="VehicleOwners"/>), and not stolen. The vehicle goes and the item comes in one tick.
/// </summary>
static class VehiclePacking
{
    /// <summary>
    /// Why a vehicle of <paramref name="d"/> in that state can't be picked up, as the player is told (null: it can): the menu's rule and the
    /// simulation's. <paramref name="brief"/>: the few words a menu row has room for.
    /// </summary>
    internal static string? Refusal(VehicleDefinition d, bool damaged, bool occupied, bool loaded, bool brief = false)
    {
        string name = d.Text(d.Name);
        return damaged ? brief ? Texts.Tr("needs repair") : Texts.Tr("{1} must be repaired before it is picked up.", name)
            : occupied ? brief ? Texts.Tr("in use") : Texts.Tr("{1} can't be picked up while somebody pulls it or rides on it.", name)
            : loaded ? brief ? Texts.Tr("not empty") : Texts.Tr("{1} can't be picked up until it is empty.", name)
            : null;
    }

    /// <summary>
    /// The rule for <paramref name="v"/> as it is now: somebody in a seat or on its deck, or a vehicle or building carried on it, occupies it;
    /// an item in any of its inventories, one that waits for its seat, and one on a player's mouse that would go back into it (a part too) load it. A wreck's
    /// damage and the parts that are gone with it do not keep it.
    /// </summary>
    internal static string? Refusal(World world, VehicleSystem vehicles, Vehicle v) => world.Settings.Server is not null && v.Holder is not null
        ? StolenText()
        : Refusal(v.Definition,
        damaged: !v.Destroyed && (v.Damage > 0 || v.Broken),
        occupied: Occupied(world, vehicles, v),
        loaded: v.Inventories.Any(i => i.Items.Count > 0) || v.AmmoStore is { Items.Count: > 0 } || !v.Destroyed && v.Components is { Items.Count: > 0 }
            || v.Spilled is { Count: > 0 } || VehicleInventories.OnTheMouse(world, v).Any() || PartOnTheMouse(world, vehicles, v))
        ?? (v.Destroyed && v.Components.Items.Any(i => VehicleFitting.Damaged(v, i)) ? PartsText() : null);

    /// <summary>
    /// Whether a seat has a part of <paramref name="v"/> on the mouse: put back, it goes into its slot, and into nothing once the vehicle is gone.
    /// </summary>
    static bool PartOnTheMouse(World world, VehicleSystem vehicles, Vehicle v) => world.Players.Seats.Any(seat =>
        seat.Held?.From is { Holder: ItemHolder.Site, Site: { } site } && VehicleComponents.Of(vehicles, site) == v);

    /// <summary>
    /// Whether somebody is in a seat of <paramref name="v"/> or on its deck, or it carries a vehicle or a building.
    /// </summary>
    internal static bool Occupied(World world, VehicleSystem vehicles, Vehicle v) =>
        v.Riders.Any(rider => !rider.IsNone) || v.Cargo.Count > 0 || vehicles.All.Any(o => o.Carrier?.Vehicle == v.Id) || Stands(world, v);

    /// <summary>
    /// The item <paramref name="v"/> is picked up as now (null: it is not).
    /// </summary>
    internal static string? Item(Vehicle v) => v.Destroyed ? v.Definition.WreckItem : v.Definition.PackedItem;

    internal static string PartsText(bool brief = false) => brief ? Texts.Tr("take parts out") : Texts.Tr("Take its parts out first.");

    internal static string StolenText(bool brief = false) => brief ? Texts.Tr("stolen") : Texts.Tr("It is stolen. You can't pack it up yet.");

    static bool Stands(World world, Vehicle v)
    {
        if (v.Definition.Deck is null) return false;

        var table = world.Characters;
        for (int slot = 0; slot < table.HighWater; slot++)
            if (table.Cold(slot)?.Deck is { } place && place.Vehicle == v.Id) return true;

        return false;
    }

    /// <summary>
    /// The character in <paramref name="slot"/>, who stands at <paramref name="v"/>, picks it up, if the rule still holds and it has room; else its
    /// clan is told why.
    /// </summary>
    internal static void PickUp(World world, VehicleSystem vehicles, Vehicle v, int slot, CharacterCold cold)
    {
        var d = v.Definition;
        if (Item(v) is not { } record) return;

        if (Refusal(world, vehicles, v) is { } why)
        {
            Tell(world, cold, why);
            return;
        }

        if (vehicles.Factory?.Create(record, v.Destroyed ? d.WreckCount : 1) is not { } item)
        {
            Console.Error.WriteLine($"vehicles  '{d.Id}' can't be picked up: no item record '{record}'");
            return;
        }

        // Tried on a copy first: an inventory takes what fits of a stack and leaves the rest.
        if (cold.Inventory is not { } inventory || !inventory.Copy().Add(item.Copy()) || !inventory.Add(item))
        {
            Tell(world, cold, Texts.Tr("{1} has no room for {2}.", cold.Name, item.ShownName()));
            return;
        }

        // It goes once the step is done, in this same tick; marked so that a second walker of this step gets none.
        v.Packed = true;
        vehicles.Remove(world, v.Id);
    }

    static void Tell(World world, CharacterCold cold, string text)
    {
        if (world.Settings.Server is not null && world.Players.Of(cold.Faction) is { } clan) world.Post(clan, text);
        else world.Post(text);
    }
}
