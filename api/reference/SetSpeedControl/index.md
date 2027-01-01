# SetSpeedControl

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Sets whose speed settings the world's vehicles go by: their own limits ([`SetSpeedLimit`](https://helix-dev0.github.io/meitou-mods/api/reference/SetSpeedLimit/)), those one order sent going together (false, the default), or their drivers' speed modes, only the ones in group speed going together (true: for an interface with no way to set the vehicles' own). Taken while paused too.

## Constructor

```csharp
SetSpeedControl(bool Characters)
```

## Properties

### Characters

```csharp
bool Characters { get; init; }
```
