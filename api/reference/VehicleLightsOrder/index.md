# VehicleLightsOrder

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Switches a vehicle's lights off, or back to auto: its Lights row. Taken while paused too.

## Constructor

```csharp
VehicleLightsOrder(VehicleId Vehicle, bool Off)
```

- `Vehicle`: The vehicle.
- `Off`: Off; false: auto.

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

The vehicle.

### Off

```csharp
bool Off { get; init; }
```

Off; false: auto.
