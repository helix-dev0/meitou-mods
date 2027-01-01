# DeckDefinition

Record in `VehicleFramework.Vehicles`

The deck characters stand and walk on: a rectangle of the vehicle's space at `Height`, fenced round but for the ramps' gaps, with raised parts of its own (`Levels`). Body boxes standing on it (a cabin) are kept clear.

## Constructor

```csharp
DeckDefinition(Vector2 Min, Vector2 Max, float Height)
```

- `Min`: The rectangle's least x and z (units).
- `Max`: The rectangle's greatest x and z (units).
- `Height`: The deck's height in the vehicle's space (where feet go).

## Properties

### Min

```csharp
Vector2 Min { get; init; }
```

The rectangle's least x and z (units).

### Max

```csharp
Vector2 Max { get; init; }
```

The rectangle's greatest x and z (units).

### Height

```csharp
float Height { get; init; }
```

The deck's height in the vehicle's space (where feet go).

### TiltLimit

```csharp
float TiltLimit { get; init; }
```

The tilt (radians from upright) past which everyone on the closed deck is knocked out and thrown.

### KnockOutSeconds

```csharp
float KnockOutSeconds { get; init; }
```

How long those the tilt throws stay knocked out at least (seconds).

### Pockets

```csharp
IReadOnlyList<DeckArea> Pockets { get; init; }
```

Pockets out of the deck's sides at its height: rectangles of x and z (Min, Max) each touching the rectangle's left (its Max.X its Min.X) or right side (its Min.X its Max.X); the side's fence opens onto each, and each is fenced round.

### Levels

```csharp
IReadOnlyList<DeckLevel> Levels { get; init; }
```

The deck's raised parts and the slopes up to them (empty: one flat deck at `Height`). Each replaces the floor under it (a later one the earlier ones); together with the rectangle and the pockets they are the deck. A vehicle ordered onto a raised part drives up the slope when it fits there (`VehicleDeckRoutes`).

### Step

```csharp
float Step { get; init; }
```

The largest step between neighbouring floors walked and driven over without a rail (units).

## Methods

### Holds

```csharp
bool Holds(Vector3 local, float reach = 6)
```

Whether the point `local` of the vehicle's space stands on the deck: within its rectangle or one of its pockets and within `reach` of its height.

### FloorAt

```csharp
float? FloorAt(Vector2 xz)
```

The floor's height at the point (x, z) of the vehicle's space: the last level holding it, else `Height` in the rectangle or a pocket; null off the deck.

### SideOf

```csharp
int SideOf(DeckArea pocket)
```

Whether `pocket` touches the rectangle's side: -1 its left, 1 its right, 0 neither.
