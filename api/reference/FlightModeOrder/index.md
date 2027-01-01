# FlightModeOrder

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Sets what an air vehicle does where it is sent: its menu's mode row. Taken while paused too.

## Constructor

```csharp
FlightModeOrder(VehicleId Vehicle, FlightMode Mode)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Mode

```csharp
FlightMode Mode { get; init; }
```
