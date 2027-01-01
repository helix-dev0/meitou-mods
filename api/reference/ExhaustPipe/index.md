# ExhaustPipe

Record in `VehicleFramework.Vehicles`

An exhaust outlet: where its pipe ends in the vehicle's space and the way it points there (any length).

## Constructor

```csharp
ExhaustPipe(Vector3 Position, Vector3 Direction)
```

- `Position`: The pipe's end (its space).
- `Direction`: The way the smoke leaves it (its space).

## Properties

### Position

```csharp
Vector3 Position { get; init; }
```

The pipe's end (its space).

### Direction

```csharp
Vector3 Direction { get; init; }
```

The way the smoke leaves it (its space).

### Scale

```csharp
float Scale { get; init; }
```

A factor on its smoke's size and speed, on top of the engine's [`ExhaustSmoke`](https://helix-dev0.github.io/meitou-mods/api/reference/ExhaustSmoke/): 1 suits a car's tailpipe (under a unit across), a ship's funnel takes several.
