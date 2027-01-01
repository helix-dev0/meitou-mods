# SetSpeedLimit

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Sets how fast a vehicle is taken by the player's move orders ([`SpeedLimit`](https://helix-dev0.github.io/meitou-mods/api/reference/SpeedLimit/); not under direct control, nor by the combat AI). Vehicles sent together go by the slowest of them, its limit counted. Taken while paused too.

## Constructor

```csharp
SetSpeedLimit(VehicleId Vehicle, SpeedLimit Limit)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Limit

```csharp
SpeedLimit Limit { get; init; }
```
