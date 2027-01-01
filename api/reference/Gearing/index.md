# Gearing

Record in `VehicleFramework.Vehicles`

A ground vehicle's gearing (a gearbox's): no simulated gears, only what they make of the drive. `TopSpeed` caps the vehicle's top speed (the engine at its fastest in top gear); under `PullSpeed` the drive no longer grows as power over speed (first gear's: the lower, the harder it pulls from rest and up a slope); `Gears` are heard only.

## Properties

### TopSpeed

```csharp
float TopSpeed { get; init; }
```

Its redline in top gear (units per second): a rev limiter that cuts the drive past it, whatever the power (gravity may still carry the vehicle past it), and the cap on the vehicle's figure.

### PullSpeed

```csharp
float PullSpeed { get; init; }
```

The speed under which the drive's pull no longer grows (units per second): its pull from rest is the power over it.

### Gears

```csharp
int Gears { get; init; }
```

How many gears its engine is heard shifting through.
