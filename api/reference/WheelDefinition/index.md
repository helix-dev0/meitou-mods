# WheelDefinition

Record in `VehicleFramework.Vehicles`

One wheel: a ray from its mount straight down the body holds the body up through a spring and a damper, and its tyre grips the ground it stands on.

## Constructor

```csharp
WheelDefinition(Vector3 Mount, float Radius)
```

## Properties

### Mount

```csharp
Vector3 Mount { get; init; }
```

### Radius

```csharp
float Radius { get; init; }
```

### Travel

```csharp
float Travel { get; init; }
```

How far the wheel's centre may drop below its mount (units).

### Rest

```csharp
float Rest { get; init; }
```

How far into its travel the spring is pressed at rest, as a share of it: the wheel droops the rest's share below that to follow a dip and is pressed the remainder above it (the spring's free length is set to give that, whatever its stiffness).

### Frequency

```csharp
float Frequency { get; init; }
```

The spring's natural frequency in hertz with the body's mass shared over the wheels (stiffer is higher; a car's is about 1.5).

### Damping

```csharp
float Damping { get; init; }
```

The damper's share of critical damping (0.3..0.5 for a car).

### Width

```csharp
float? Width { get; init; }
```

The tyre's width on its axle (units): the wheel's shape and how wide a track it leaves. Null: 0.7 of its radius.

### TreadWidth

```csharp
float TreadWidth { get; }
```

The tyre's width with the default for none given.

### Share

```csharp
float Share { get; init; }
```

How much of the vehicle's weight the wheel carries beside the others (each wheel's share is its own over their sum; all 1: the same each): what its spring, its brake and its tyre's hold are made for, and a driven one's part of the drive. A wheel that stands far from the centre of mass (a sidecar's) carries less, and with an even share its spring would lift its corner.

### Steers

```csharp
bool Steers { get; init; }
```

Whether the wheel turns with the steering.

### Driven

```csharp
bool Driven { get; init; }
```

Whether the drive power reaches this wheel.

### Grip

```csharp
float Grip { get; init; }
```

The tyre's grip factor on top of the ground's (1: an ordinary tyre).

### Mesh

```csharp
string? Mesh { get; init; }
```

The wheel's mesh (its axle along the mesh's x, centred on its bounds), or null for none drawn.

### MeshSize

```csharp
Vector2? MeshSize { get; init; }
```

The radius (X) and the width along its axle (Y) the `Mesh` was modelled at (units): it is then drawn scaled to the wheel's `Radius` and `TreadWidth`, so one mesh serves wheels of any size. Null: drawn as modelled. A `Track` unit (not a long belt) is scaled with it as a whole: its wheels, belt and links as modelled for that size.

### Mirrored

```csharp
bool Mirrored { get; init; }
```

Whether the mesh is mirrored across its x (a wheel on the left side of a mesh made for the right).

### Track

```csharp
TrackDefinition? Track { get; init; }
```

A track unit drawn in the wheel's place (null: a wheel): `Mesh` is then its frame, which steers and follows the suspension but does not roll. Drawn only: on the ground it is still a wheel of `Radius`, the height of its hub over its belt's sole.
