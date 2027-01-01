# SetCombatStance

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Sets what the combat AI may do with a vehicle ([`CombatStance`](https://helix-dev0.github.io/meitou-mods/api/reference/CombatStance/)), in the middle of a fight too. Taken while paused too.

## Constructor

```csharp
SetCombatStance(VehicleId Vehicle, CombatStance Stance)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Stance

```csharp
CombatStance Stance { get; init; }
```
