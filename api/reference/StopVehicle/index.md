# StopVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Ends a vehicle's move order as a stop to its driver does (nothing without one under way, [`VehicleSnapshot.Ordered`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)); an air vehicle then does where it stops what its mode says ([`FlightModeOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightModeOrder/)). Not taken while paused: it would come before a move order given ahead of it.

## Constructor

```csharp
StopVehicle(VehicleId Vehicle)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```
