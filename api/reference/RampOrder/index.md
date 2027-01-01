# RampOrder

Record in `VehicleFramework.Vehicles`, a `SimCommand`

The driver's Lower ramp / Raise ramp: the vehicle's ramp goes down (`Lower`) or up, when the rules let it (`VehicleRamps`); the player is told when they do not.

## Constructor

```csharp
RampOrder(VehicleId Vehicle, bool Lower)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Lower

```csharp
bool Lower { get; init; }
```

### Ramp

```csharp
int Ramp { get; init; }
```

Which ramp: an index into the definition's [`VehicleDefinition.Ramps`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), or `All` for every one of them.

## Fields

### All

```csharp
const int All = -1
```

`Ramp` for every ramp of the vehicle.
