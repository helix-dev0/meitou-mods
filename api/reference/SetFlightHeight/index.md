# SetFlightHeight

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Sets the height an air vehicle flies at over the ground (`CruiseHeight`), `Metres` kept within [`FlightHeights.Steps`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightHeights/); one in the air goes to it at once. Taken while paused too.

## Constructor

```csharp
SetFlightHeight(VehicleId Vehicle, float Metres)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Metres

```csharp
float Metres { get; init; }
```
