# IWeaponPose

Interface in `VehicleFramework.Vehicles`

A weapon's own way of being drawn ([`WeaponDefinition.Pose`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)): display code of the mod's, run on the host thread for every frame the weapon's station is drawn in. It only reads what it is given and decides nothing of the simulation.

## Methods

### Apply

```csharp
void Apply(ref WeaponPosing posing)
```
