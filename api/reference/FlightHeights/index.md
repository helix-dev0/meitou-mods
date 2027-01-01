# FlightHeights

Static class in `VehicleFramework.Vehicles`

The heights over the ground an air vehicle may be set to fly at ([`SetFlightHeight`](https://helix-dev0.github.io/meitou-mods/api/reference/SetFlightHeight/), `CruiseHeight`); until it is set, it flies at its definition's ([`FlightDefinition.CruiseHeight`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightDefinition/)).

## Properties

### Steps

```csharp
static IReadOnlyList<float> Steps { get; }
```

The heights the player is offered, in metres, the lowest first.
