# LegView

Record struct in `VehicleFramework.Vehicles`

A walker's foot as drawn: its sole's middle (world), its heading, its sole's up and whether it stands on the ground.

## Constructor

```csharp
LegView(Vector3 Foot, float Yaw, Vector3 Normal, bool Planted, Vector3 Bend = default, GroundType Ground = 0)
```

## Properties

### Foot

```csharp
Vector3 Foot { get; init; }
```

### Yaw

```csharp
float Yaw { get; init; }
```

### Normal

```csharp
Vector3 Normal { get; init; }
```

### Planted

```csharp
bool Planted { get; init; }
```

### Bend

```csharp
Vector3 Bend { get; init; }
```

### Ground

```csharp
GroundType Ground { get; init; }
```

### Toes

```csharp
Vector3 Toes { get; init; }
```

The way its toes point while the walker is down (world; zero: along its heading).
