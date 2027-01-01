# WheelForces

Record struct in `VehicleFramework.Vehicles`

A wheel's tyre at its last step, for the `vehicle wheels` diagnostics (world units: forces in kg units/s², speeds in units/s): the load on it, the most its grip holds, the drive its engine share asked, the push it gave along and across the wheel, and the ground's speed under it along and across.

## Constructor

```csharp
WheelForces(float Load, float Limit, float Drive, float Along, float Across, float Forward, float Sideways)
```

## Properties

### Load

```csharp
float Load { get; init; }
```

### Limit

```csharp
float Limit { get; init; }
```

### Drive

```csharp
float Drive { get; init; }
```

### Along

```csharp
float Along { get; init; }
```

### Across

```csharp
float Across { get; init; }
```

### Forward

```csharp
float Forward { get; init; }
```

### Sideways

```csharp
float Sideways { get; init; }
```
