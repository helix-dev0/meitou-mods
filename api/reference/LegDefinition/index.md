# LegDefinition

Record in `VehicleFramework.Vehicles`

One leg of a walker: a thigh from its hip to its knee, a shin from there to its ankle and a foot under it.

## Constructor

```csharp
LegDefinition(Vector3 Hip)
```

- `Hip`: Where it hangs from the body (vehicle space).

## Properties

### Hip

```csharp
Vector3 Hip { get; init; }
```

Where it hangs from the body (vehicle space).

### Thigh

```csharp
float Thigh { get; init; }
```

The thigh's and the shin's lengths (units).

### Shin

```csharp
float Shin { get; init; }
```

### Ankle

```csharp
float Ankle { get; init; }
```

How high the ankle stands over the sole (units).

### Sole

```csharp
Vector2 Sole { get; init; }
```

The sole's width (X) and length (Y) (units): what the foot stands on.

### SoleAhead

```csharp
float SoleAhead { get; init; }
```

How far the sole's middle is ahead of the ankle (units).

### Group

```csharp
int Group { get; init; }
```

Which legs step together (0, 1, ...): a biped's legs are 0 and 1, four legs trot in two diagonal pairs and crawl in four groups. Leave room between the feet of legs in line in different groups: they shorten each other's steps.

### Knee

```csharp
KneeBend Knee { get; init; }
```

Which way its knee bends.

### Splay

```csharp
Vector2 Splay { get; init; }
```

Where its foot stands from under its hip (vehicle space: X across, Y ahead; units): none for a leg that stands under its body, out to its side and ahead or behind for one that stands splayed round it, as a spider's.

### Toes

```csharp
float Toes { get; init; }
```

Which way its toes point from the body's heading (radians, to the body's right over 0): a splayed leg's foot points out.

### ThighMesh

```csharp
string? ThighMesh { get; init; }
```

The meshes of the thigh (origin at the hip), the shin (origin at the knee), both hanging down their local -y with their front toward +z, and the foot (origin at the ankle, standing on its sole with its toes toward +z). Null: not drawn. The bones' fronts are drawn toward the body's front whether the knee bends forward or backward, and toward the knee's side (up and out) of a leg whose knee bends outward.

### ShinMesh

```csharp
string? ShinMesh { get; init; }
```

### FootMesh

```csharp
string? FootMesh { get; init; }
```
