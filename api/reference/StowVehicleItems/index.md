# StowVehicleItems

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Puts `Count` items of `Record` into a vehicle as a hand does: ammunition into its ammo store where it has one, anything else into its storage, whatever the storage takes (the console's `vehicle stow`, a test tool).

## Constructor

```csharp
StowVehicleItems(VehicleId Vehicle, string Record, int Count)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Record

```csharp
string Record { get; init; }
```

### Count

```csharp
int Count { get; init; }
```
