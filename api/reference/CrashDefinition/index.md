# CrashDefinition

Record in `VehicleFramework.Vehicles`

How a vehicle takes its own crashes: the body's average acceleration over 0.1 s that gravity does not explain, in g (the vertical part weighed down), past `MinG` costs it a share of its health, the square of the excess velocity change over `BreakSpeed` (whatever its mass: a heavy vehicle is built to match), once per impact at its peak, and past `RiderMinG` may hurt and knock down those it carries, more often and harder toward `RiderFullG`. A wall at 25 km/h is about 7 g, at 80 km/h about 23 g.

## Properties

### MinG

```csharp
float MinG { get; init; }
```

The jolt (g, averaged over 0.1 s) the body takes without harm: braking, cornering, bumps and a 2 m drop stay under it.

### VerticalShare

```csharp
float VerticalShare { get; init; }
```

How much of the jolt along the body's up counts (the frame, the tyres and the suspension are built for vertical loads: drops and bumps hurt less than a wall at the same speed).

### BreakSpeed

```csharp
float BreakSpeed { get; init; }
```

The excess velocity change (m/s, past `MinG`'s over the window) that breaks it outright: an impact costs (excess / this)² of the damage that breaks it ([`VehicleDefinition.BrokenAt`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) of its health).

### RiderMinG

```csharp
float RiderMinG { get; init; }
```

The jolt (g) from which its riders and deck passengers may be hurt and those standing knocked down.

### RiderFullG

```csharp
float RiderFullG { get; init; }
```

The jolt (g) at which every rider is hurt and every one standing knocked down.

### RiderBlunt

```csharp
float RiderBlunt { get; init; }
```

The blunt damage a rider takes at `RiderFullG`, spread over two body parts (scaled down toward `RiderMinG`, times a roll of 0.5 to 1.5).

### ThrownSeconds

```csharp
float ThrownSeconds { get; init; }
```

How long a rider thrown out of an open seat ([`SeatDefinition.Secured`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatDefinition/)) is down (s): its ragdoll tumbles on, then it gets up.
