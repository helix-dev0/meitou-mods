# SteeredCourse

Record struct in `VehicleFramework.Vehicles`

The course of a vehicle under direct control, as its driver takes the point it is steered at (flat unit vectors in the world, X and Z): the way it `SetsOff` (its nose's, its stern's when it backs, sideways when it slides) and the way it `EndsUp` going, toward the point. The same where it does not turn.

## Constructor

```csharp
SteeredCourse(Vector2 SetsOff, Vector2 EndsUp)
```

## Properties

### SetsOff

```csharp
Vector2 SetsOff { get; init; }
```

### EndsUp

```csharp
Vector2 EndsUp { get; init; }
```

### Power

```csharp
float Power { get; init; }
```

How hard it is driven, as a share (0 to 1) of what it makes the way it goes.
