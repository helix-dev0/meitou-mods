# TrackWheel

Record in `VehicleFramework.Vehicles`

One of the wheels a track's belt runs round: its centre in the unit's side view (X forward, Y up from the hub) and its radius.

## Constructor

```csharp
TrackWheel(Vector2 Centre, float Radius)
```

## Properties

### Centre

```csharp
Vector2 Centre { get; init; }
```

### Radius

```csharp
float Radius { get; init; }
```

### Mesh

```csharp
string? Mesh { get; init; }
```

Its mesh (its axle along the mesh's x, its origin on it), turned with the belt; null: none drawn (a part of the frame).

### Rides

```csharp
int? Rides { get; init; }
```

The vehicle's wheel (its index) whose hub this one sits on, following its suspension, `Centre` then set off from that hub; null: fixed in the unit. A belt with such a wheel is a long one ([`TrackDefinition.Long`](https://helix-dev0.github.io/meitou-mods/api/reference/TrackDefinition/)).
