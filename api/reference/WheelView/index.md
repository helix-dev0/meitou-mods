# WheelView

Record struct in `VehicleFramework.Vehicles`

A wheel as drawn: its steering turn (radians, positive toward the vehicle's +x), its roll about its axle (radians) and how far its centre sits below its mount (units).

## Constructor

```csharp
WheelView(float Steer, float Spin, float Drop)
```

## Properties

### Steer

```csharp
float Steer { get; init; }
```

### Spin

```csharp
float Spin { get; init; }
```

### Drop

```csharp
float Drop { get; init; }
```

### Grounded

```csharp
bool Grounded { get; init; }
```

### Spinning

```csharp
bool Spinning { get; init; }
```

Whether its drive asks for more than its grip holds (it spins: the host kicks dust under it).

### Ground

```csharp
GroundType Ground { get; init; }
```

The ground type it stands on (a vehicle's deck is Metal; meaningless while it is not `Grounded`).

### Forces

```csharp
WheelForces Forces { get; init; }
```

Its tyre's forces at its last step (diagnostics; default while it hangs free).
