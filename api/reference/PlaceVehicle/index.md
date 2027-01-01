# PlaceVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Puts a vehicle at `Position` (its origin) turned by `Rotation`, moving at `Velocity` (still by default; a mod's teleport; the agent's tip test): its body is set there as it is, without a look at the ground, and the physics takes it from there.

## Constructor

```csharp
PlaceVehicle(VehicleId Vehicle, Vector3 Position, Quaternion Rotation)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Position

```csharp
Vector3 Position { get; init; }
```

### Rotation

```csharp
Quaternion Rotation { get; init; }
```

### Velocity

```csharp
Vector3 Velocity { get; init; }
```

The body's velocity as it is put there (units per second; none: still).
