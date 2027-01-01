# VehicleMotion

Record struct in `VehicleFramework.Vehicles`

What of a vehicle changes every tick it moves: its pose, speed and wheels, its engine, horn and turrets.

## Constructor

```csharp
VehicleMotion(VehicleId Id, Vector3 Position, Quaternion Rotation, float Speed, WheelView[] Wheels)
```

## Properties

### Id

```csharp
VehicleId Id { get; init; }
```

### Position

```csharp
Vector3 Position { get; init; }
```

### Rotation

```csharp
Quaternion Rotation { get; init; }
```

### Speed

```csharp
float Speed { get; init; }
```

### Wheels

```csharp
WheelView[] Wheels { get; init; }
```

### EngineOn

```csharp
bool EngineOn { get; init; }
```

Whether its engine runs or is starting (false for one drawn by hand), the seconds since that start, and its driver's throttle.

### EngineAge

```csharp
float EngineAge { get; init; }
```

### Throttle

```csharp
float Throttle { get; init; }
```

### HornTick

```csharp
long HornTick { get; init; }
```

The tick its horn last sounded (negative: never).

### Angles

```csharp
float[][] Angles { get; init; }
```

Each weapon station's angles ([`StationView.Angles`](https://helix-dev0.github.io/meitou-mods/api/reference/StationView/)).

### Course

```csharp
SteeredCourse? Course { get; init; }
```

Its course under direct control ([`VehicleSnapshot.Course`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)).
