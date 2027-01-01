using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace VehicleFramework.Vehicles;

/// <summary>
/// Whether somebody looks after a vehicle, and whether it stands in its clan's outpost: what keeps another faction from taking it
/// (<see cref="VehicleOwners.StandingOf"/>).
/// </summary>
static class VehicleGuard
{
    /// <summary>
    /// What a look for a guard goes through the grid with.
    /// </summary>
    struct Seek(CharacterTable table, int faction)
    {
        public bool Found;

        public void Look(int slot)
        {
            // The grid is the last schedule's: one suspended with its offline player since is not alive, and guards nothing.
            if (Found || !table.Next[slot].Alive || table.Cold(slot) is not { } cold || cold.Faction != faction) return;

            Found = !VehicleRiders.Animal(cold) && !CharacterFacts.Down(cold) && !cold.IsImprisoned && cold.Medical is not { Dead: true };
        }
    }

    /// <summary>
    /// Whether a living member of the faction at <paramref name="controller"/> is aboard <paramref name="v"/>, awake or not, a hitched animal
    /// too, or a person of it on its feet or in a bed is within <paramref name="radius"/> (units, over the ground). One out cold, playing dead,
    /// carried or locked up guards nothing, nor one who is out of the world with its player.
    /// </summary>
    internal static bool Guarded(World world, Vehicle v, int controller, float radius)
    {
        var table = world.Characters;
        foreach (var rider in v.Riders)
            if (!rider.IsNone && table.TryResolveNext(rider, out int slot) && table.Next[slot].Alive && table.Cold(slot) is { } aboard
                && aboard.Faction == controller && aboard.Medical is not { Dead: true })
                return true;

        var seek = new Seek(table, controller);
        world.Grid.QueryWithin(v.Position.X, v.Position.Z, radius, ref seek, static (int slot, ref Seek s) => s.Look(slot));
        return seek.Found;
    }

    /// <summary>
    /// Whether <paramref name="at"/> lies inside an outpost of the faction at <paramref name="clan"/>.
    /// </summary>
    internal static bool AtOwnOutpost(World world, Vector3 at, int clan)
    {
        foreach (var town in world.Buildings.Towns)
        {
            if (town.Owner != clan) continue;

            float x = town.Position.X - at.X, z = town.Position.Z - at.Z;
            if (x * x + z * z <= town.Radius * town.Radius) return true;
        }

        return false;
    }
}
