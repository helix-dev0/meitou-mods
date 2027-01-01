using System.Numerics;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// The Garage (<see cref="BeepsGarageData"/> makes its record): where a clan's cars and bikes are set down and fitted.
/// </summary>
static class Garage
{
    public const string RecordId = "beepsgarage-garage";

    /// <summary>How far outside its walls still counts, and how far from its middle where the world holds no room for it (units).</summary>
    const float Margin = 120, Reach = 300;

    /// <summary>
    /// The vehicles whose parts are changed only at a garage: the cars, the motorcycle and the speeder. Carts and wagons are fitted anywhere.
    /// </summary>
    static readonly string[] Cars = [Vehicles.RatId, Vehicles.BonesId, Vehicles.PumaId, Vehicles.HaloId, Vehicles.SpeederId];

    /// <summary>
    /// The framework's <see cref="VehicleFramework.VehicleFrameworkMod.WorkshopRule"/> for ours: why a part may not be moved, or null. A car's
    /// parts move only while the car stands at a garage of the clan of whoever moves them.
    /// </summary>
    public static string? Refusal(in WorkshopAsk ask, Func<string, string> tr)
    {
        if (!Cars.Contains(ask.Definition)) return null;

        var world = ask.World;
        return world.Characters.TryResolveNext(ask.Actor, out int slot) && world.Characters.Cold(slot) is { } cold
            && At(world, ask.Position, cold.Faction) is not null ? null : tr("Cars are fitted at a garage.");
    }

    /// <summary>
    /// The first finished garage of the faction at <paramref name="faction"/> that <paramref name="at"/> is in or beside, else null. Only reads.
    /// </summary>
    public static BuildSite? At(World world, Vector3 at, int faction)
    {
        foreach (var site in world.Buildings.All)
        {
            if (site.Record != RecordId || site is not { Complete: true, Destroyed: false, Stowed: false, Hibernated: false }
                || site.Owner != faction) continue;

            // The building's ground is the floor, so it is no "real interior": its room is asked for by name.
            bool near = world.Sight.HasRoom(site.Id)
                ? world.Sight.InRoomOf(site.Id, at, Margin)
                : Vector2.Distance(new(at.X, at.Z), new(site.Position.X, site.Position.Z)) <= Reach;
            if (near) return site;
        }

        return null;
    }
}

/// <summary>
/// What stands in or beside a finished garage of the clan that has it mends by itself, as somebody hurt does in a bed: a broken car too, a wreck
/// not. Nothing to save: what is mended is the vehicle's own health.
/// </summary>
sealed class GarageCare(ModContext context, WorldSettings settings) : ITickSystem
{
    const int LookTicks = 60;

    /// <summary>The longest stretch one look mends for (game hours): the first after a load, or after the clock was moved, is no stretch.</summary>
    const double LongestLook = 1;

    double _last = double.NaN;
    bool _failed;

    /// <summary>The share of a vehicle's health mended in <paramref name="hours"/>, a whole one taking <paramref name="full"/>; 0: never.</summary>
    public static float Share(double hours, float full) => full > 0 && hours is > 0 and <= LongestLook ? (float)(hours / full) : 0;

    /// <summary>
    /// The fire of a broken vehicle is out while it stands there: it takes health faster than the garage gives it back.
    /// </summary>
    public void Damaging(World world, VehicleSystem vehicles, VehicleId vehicle, ref PendingDamage damage)
    {
        if (damage.Cause == DamageCause.Burn && settings.GarageRepairHours > 0 && vehicles.View(world, vehicle) is { } v
            && Stands(world, vehicles, vehicle, v.Position)) damage.Amount = 0;
    }

    /// <summary>Whether a vehicle stands at a garage of the clan that has it: who holds it stolen, else its owner.</summary>
    static bool Stands(World world, VehicleSystem vehicles, VehicleId id, Vector3 at)
    {
        int clan = vehicles.HolderOf(world, id);
        if (clan < 0) clan = vehicles.OwnerOf(world, id);
        // Nobody owns a vehicle in single player: all are the player's.
        if (clan < 0 && world.Settings.Server is null) clan = world.Player.Faction;
        return clan >= 0 && Garage.At(world, at, clan) is not null;
    }

    public void SlowWorld(World world)
    {
        if (world.Tick % LookTicks != 0 || world.SystemOf<VehicleSystem>() is not { } vehicles) return;

        double hours = world.GameHours - _last;
        _last = world.GameHours;
        float share = Share(hours, settings.GarageRepairHours);
        if (share == 0) return;

        try
        {
            foreach (var (id, v) in People.Vehicles(world, vehicles).OrderBy(p => p.Key))
            {
                if (v.Health >= 1 || v.Destroyed) continue;

                if (Stands(world, vehicles, v.Id, v.Position)) vehicles.Repair(world, v.Id, share);
            }
        }
        catch (Exception e)
        {
            if (!_failed) context.LogError($"the garages mend nothing now: {e}");
            _failed = true;
        }
    }
}
