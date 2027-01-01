# ScrewDefinition

Record in `VehicleFramework.Vehicles`

A hull's screw beside its main one ([`WaterHull.MoreScrews`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/)): where it is in the vehicle's space and its diameter (units), and the speed it is pitched for (units per second; null: one matched to any speed, [`WaterHull.ScrewPitch`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/)).

## Constructor

```csharp
ScrewDefinition(Vector3 Position, float Diameter)
```

## Properties

### Position

```csharp
Vector3 Position { get; init; }
```

### Diameter

```csharp
float Diameter { get; init; }
```

### Pitch

```csharp
float? Pitch { get; init; }
```
