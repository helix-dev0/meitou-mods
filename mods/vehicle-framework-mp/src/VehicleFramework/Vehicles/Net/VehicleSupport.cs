using Meitou.Simulation;

namespace VehicleFramework.Vehicles;

/// <summary>
/// Which vehicles work in multiplayer yet: what runs over the ground on wheels or tracks, hovers over it (<see cref="VehicleDefinition.Hover"/>),
/// or is pushed or pulled by hand or drawn by an animal (<see cref="VehicleDefinition.Draught"/>), with no legs, hull, wings, deck or ramps, and no
/// weapon but the game's turrets. A server makes no other, sends none to its players and lets nobody use one a save brought. It is asked of a
/// vehicle as it is fitted, so a part that would make it one of those is refused (<see cref="VehicleFitting.Refusal"/>).
/// </summary>
static class VehicleSupport
{
    internal static bool OnServer(VehicleDefinition d) =>
        d is { Medium: VehicleMedium.Ground, Walker: null, Hull: null, Flight: null, Deck: null, Ramps.Count: 0 }
        && (d.Power.Source is PowerSource.Manual or PowerSource.Engine)
        && d.Stations.All(s => s.Weapons.All(w => Turret(w.Weapon)));

    /// <summary>
    /// Whether a weapon is one of the game's turrets: the engine aims, fires and sends its shots itself.
    /// </summary>
    internal static bool Turret(WeaponDefinition w) => w is { Building: not null, Behaviour: TurretWeapon };

    /// <summary>
    /// Why this world runs no vehicle of <paramref name="d"/>, as a player is told (null: it does; every one outside a server).
    /// </summary>
    internal static string? Refusal(World world, VehicleDefinition d) =>
        world.Settings.Server is null || OnServer(d) ? null : Texts.Tr("{1} doesn't work in multiplayer yet.", d.Text(d.Name));
}
