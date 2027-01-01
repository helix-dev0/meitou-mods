using System.Numerics;

namespace VehicleFramework.Vehicles;

/// <summary>
/// A part about to be moved by hand, as a mod's <see cref="VehicleFrameworkMod.WorkshopRule"/> is asked about it: the vehicle
/// (<paramref name="Definition"/> its definition's id) and where it stands, the character moving the part, the slot's id, and whether the part
/// comes out of it or goes in.
/// </summary>
public readonly record struct WorkshopAsk(World World, VehicleId Vehicle, string Definition, Vector3 Position, CharacterId Actor, string Slot, bool TakesOut);
