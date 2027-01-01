# ShoveVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`

A blow to a vehicle (a mod's blast or ram, the agent's shove test): its body's velocity changes by `Velocity` (world, units per second) at once, and the physics takes it from there. A walker staggers by it or falls.

## Constructor

```csharp
ShoveVehicle(VehicleId Vehicle, Vector3 Velocity)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Velocity

```csharp
Vector3 Velocity { get; init; }
```

### At

```csharp
Vector3? At { get; init; }
```

Where the blow lands (world; null: through the body's centre of mass). Off the centre it also turns the body, as a blast under one side tips a car over; the same impulse as without it.
