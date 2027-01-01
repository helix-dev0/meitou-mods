# DeckLevel

Record in `VehicleFramework.Vehicles`

A raised part of a deck ([`DeckDefinition.Levels`](https://helix-dev0.github.io/meitou-mods/api/reference/DeckDefinition/)): a rectangle of the vehicle's x and z whose floor rises evenly from its back edge (`Aft`, at its least z) to its front edge (`Fore`; equal: flat). A slope up to a raised deck is a level too. The vehicle's body under it is solid up to its floor.

## Constructor

```csharp
DeckLevel(Vector2 Min, Vector2 Max, float Aft, float Fore)
```

- `Min`: Its least x and z (units).
- `Max`: Its greatest x and z (units).
- `Aft`: The floor's height at its back edge (the vehicle's space).
- `Fore`: The floor's height at its front edge.

## Properties

### Min

```csharp
Vector2 Min { get; init; }
```

Its least x and z (units).

### Max

```csharp
Vector2 Max { get; init; }
```

Its greatest x and z (units).

### Aft

```csharp
float Aft { get; init; }
```

The floor's height at its back edge (the vehicle's space).

### Fore

```csharp
float Fore { get; init; }
```

The floor's height at its front edge.

### Slope

```csharp
float Slope { get; }
```

The floor's slope along z (radians; positive rises forward).

## Methods

### HeightAt

```csharp
float HeightAt(float z)
```

The floor's height at `z` (clamped to the rectangle).

### Contains

```csharp
bool Contains(Vector2 xz)
```

Whether the point (x, z) lies in its rectangle.
