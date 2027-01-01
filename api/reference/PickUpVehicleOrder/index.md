# PickUpVehicleOrder

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Pick up: `Character` walks to the vehicle and packs it back into its item ([`VehicleDefinition.PackedItem`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)), which goes into its inventory. Only a vehicle that is undamaged, empty and with nobody at it; the player is told why otherwise, also when that has changed by the time the character got there (`VehiclePacking`).

## Constructor

```csharp
PickUpVehicleOrder(CharacterId Character, VehicleId Vehicle)
```

## Properties

### Character

```csharp
CharacterId Character { get; init; }
```

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```
