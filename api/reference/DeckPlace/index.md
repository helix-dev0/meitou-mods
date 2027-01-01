# DeckPlace

Class in `VehicleFramework.Vehicles`, a `CarrierPlace`

Where a deck passenger stands on its vehicle's deck (`Aboard`, `VehicleDecks`).

## Constructor

```csharp
DeckPlace(VehicleId vehicle, Vector3 local, float yaw)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; }
```

### Local

```csharp
Vector3 Local { get; set; }
```

Where it stands in the vehicle's space (its feet, on the deck's height).

### Goal

```csharp
Vector3? Goal { get; set; }
```

Where on the deck it walks to (the vehicle's space), or null when it stands.

### Yaw

```csharp
float Yaw { get; set; }
```

The vehicle's yaw when it was last carried, so it turns with the vehicle.

### PathGoal

```csharp
Vector2? PathGoal { get; set; }
```

The world goal of its own walk (a job's, a task's) it walks to over the deck (`VehicleDecks`), or null.

### Cage

```csharp
string? Cage { get; set; }
```

The cage on the deck it takes the one it carries to, or goes to lock, by the player's order (`VehicleDecks`), or null. Not saved, as the order's walk.

### LockWork

```csharp
float? LockWork { get; set; }
```

The seconds it has worked at locking `Cage` (null: it puts the one it carries in).

### Thrown

```csharp
bool Thrown { get; set; }
```

Whether the tilt threw it and it is held at its place until its ragdoll starts (`VehicleDecks`).

### Fling

```csharp
Vector3? Fling { get; set; }
```

The speed a crash flung it at (kept while it waits for its ragdoll; null: the deck's own speed there, as the tilt throws).

### Abed

```csharp
bool Abed { get; set; }
```

Whether it lies in a bed the vehicle carries: `Local` is where the bed has it, and it takes no step of its own.

### Covered

```csharp
int[] Covered { get; }
```

The ticks it has stood under the water (`Covered`). Not saved, as a passenger's place is not.
