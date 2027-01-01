# RefitVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Fits a vehicle with `Components` (component id by slot id, as [`SpawnVehicle.Components`](https://helix-dev0.github.io/meitou-mods/api/reference/SpawnVehicle/)) in place of all it has: the old components are gone, the new ones new items (a regular tank full, a transport one empty). A dev tool (a template, [`VehicleTemplate`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTemplate/)). Refused, with a message, on a wreck or a vehicle under way. Taken while paused too.

## Constructor

```csharp
RefitVehicle(VehicleId Vehicle, IReadOnlyDictionary<string, string> Components)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Components

```csharp
IReadOnlyDictionary<string, string> Components { get; init; }
```
