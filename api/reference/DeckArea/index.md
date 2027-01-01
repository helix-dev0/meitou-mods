# DeckArea

Record in `VehicleFramework.Vehicles`

A rectangle of a vehicle's space in x and z ([`DeckDefinition.Pockets`](https://helix-dev0.github.io/meitou-mods/api/reference/DeckDefinition/)).

## Constructor

```csharp
DeckArea(Vector2 Min, Vector2 Max)
```

- `Min`: Its least x and z (units).
- `Max`: Its greatest x and z (units).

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

## Methods

### Holds

```csharp
bool Holds(Vector2 at)
```

Whether the point (x, z) lies in it.
