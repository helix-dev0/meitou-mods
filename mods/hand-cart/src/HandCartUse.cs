using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Movement;
using VehicleFramework.Vehicles;

namespace HandCart;

/// <summary>
/// Setting a hand cart down: a right-click on the item in a player character's inventory. The engine runs it in the serial
/// step of whoever runs the world (the server, for a joined player).
/// </summary>
internal static class HandCartUse
{
    /// <summary>Always true: the click is used, so a refused cart stays where it was.</summary>
    public static bool SetDown(ItemUse use)
    {
        var world = use.World;
        if (!world.Characters.TryResolveNext(use.User, out int slot)) return true;
        var vehicles = world.SystemOf<VehicleSystem>();
        if (world.Characters.Cold(slot) is not { } cold || vehicles is null) return true;

        ref readonly var hot = ref world.Characters.Next[slot];
        if (State(cold, hot) is { } state)
        {
            world.PostAbout(cold, state);
            return true;
        }

        var from = hot.Position;
        float yaw = hot.Yaw;
        Vector3 spot = default;
        var blocked = world.Sight.InsideRealInterior(from + Vector3.UnitY)
            ? CartPlacement.Blocked.Indoors
            : CartPlacement.Find(world.Walkability, from, yaw, Standing(world, vehicles), world.Sight.InsideRealInterior, out spot);
        if (blocked != CartPlacement.Blocked.None)
        {
            world.PostAbout(cold, blocked switch
            {
                CartPlacement.Blocked.Water => $"{cold.Name} cannot set down a hand cart in water.",
                CartPlacement.Blocked.Indoors => $"{cold.Name} cannot set down a hand cart indoors.",
                _ => $"There is no room for a hand cart in front of {cold.Name}.",
            });
            return true;
        }

        var id = vehicles.Spawn(world, HandCartMod.Id, spot, yaw);
        if (id.IsNone)
        {
            world.PostAbout(cold, $"{cold.Name} cannot set down a hand cart here.");
            return true;
        }

        // The item goes only for a cart that is really there; if it cannot be taken, the cart goes back, so there is never both.
        if (!use.Inventory.RemoveOne(use.Item))
        {
            vehicles.Remove(world, id);
            return true;
        }

        // On a server the cart belongs to the clan of whoever set it down.
        vehicles.SetOwner(world, id, cold.Faction);
        return true;
    }

    /// <summary>Why this character cannot set a cart down as they are, or null.</summary>
    static string? State(CharacterCold cold, in CharacterHot hot)
    {
        if (!cold.CarriedBy.IsNone) return $"{cold.Name} is being carried and cannot set down a hand cart.";
        if (!hot.Alive || CharacterFacts.Down(cold) || cold.Medical is { Crawling: true })
            return $"{cold.Name} is in no state to set down a hand cart.";
        if (cold.IsImprisoned) return $"{cold.Name} is locked up and cannot set down a hand cart.";
        if (cold.Riding is not null || cold.Deck is not null) return $"{cold.Name} must get off the vehicle first.";
        if (cold.InSomething != Meitou.Simulation.Locks.HeldState.None || Seated(hot, cold))
            return $"{cold.Name} must get up first.";
        if (cold.WaterState != 0) return $"{cold.Name} cannot set down a hand cart in water.";
        return null;
    }

    /// <summary>The movement system's rule for a character sitting or resting where they are.</summary>
    static bool Seated(in CharacterHot hot, CharacterCold cold) => ((MoveFlags)hot.Flags & MoveFlags.HasPath) == 0
        && (hot.Task == (byte)CharacterTask.Rest
            || hot.Task == (byte)CharacterTask.Operate && cold.Running is { Implicit: true, Row: TaskType.SitAround } run
            && run.Runs(CharacterTask.Operate));

    static List<CartPlacement.Plan> Standing(World world, VehicleSystem vehicles)
    {
        var plans = new List<CartPlacement.Plan>();
        if (vehicles.Publish(world) is not VehicleViews views) return plans;
        foreach (var v in views.All)
        {
            var half = v.Definition.Size / 2;
            plans.Add(v.Definition.Id == HandCartMod.Id
                ? new(v.Position, v.Rotation, CartPlacement.HalfWide, CartPlacement.Back, CartPlacement.Front)
                : new(v.Position, v.Rotation, half.X, -half.Z, half.Z));
        }

        return plans;
    }
}
