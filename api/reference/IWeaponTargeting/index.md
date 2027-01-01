# IWeaponTargeting

Interface in `VehicleFramework.Vehicles`

A station's choice of target ([`WeaponStationDefinition.Targeting`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStationDefinition/)). Simulation code, as [`IVehicleWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/).

## Methods

### Choose

```csharp
int Choose(StationTick tick)
```

The character's slot the station aims at now; -1: none. Not asked while no weapon of the station fires at will: it then aims only at the target it is ordered onto.
