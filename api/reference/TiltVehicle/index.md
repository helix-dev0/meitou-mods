# TiltVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`

A test (the agent's `order launch`): `Vehicle` driven forward at `Speed` m/s while it pitches nose down evenly to `Degrees` over `Seconds`, then let go (`VehicleTilt`).

## Constructor

```csharp
TiltVehicle(VehicleId Vehicle, float Degrees, float Seconds, float Speed)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Degrees

```csharp
float Degrees { get; init; }
```

### Seconds

```csharp
float Seconds { get; init; }
```

### Speed

```csharp
float Speed { get; init; }
```

### Yaw

```csharp
float? Yaw { get; init; }
```

The heading it is turned to first (radians about up from +z toward +x; null: its own).
