# SetVehicleFuel

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Sets a vehicle's fuel to `Litres`: with `Slot` that fuel slot's tank's, no more than it holds, else its regular tanks' in their order, the chassis' own first (the console's `vehicle fuel`, a test tool; `Fill`).

## Constructor

```csharp
SetVehicleFuel(VehicleId Vehicle, float Litres)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Litres

```csharp
float Litres { get; init; }
```

### Slot

```csharp
string? Slot { get; init; }
```
