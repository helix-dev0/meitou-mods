# RampGate

Record in `VehicleFramework.Vehicles`

A ramp's gate: a wall across the ramp's whole width standing on its hinge line while the ramp is up, closing the deck's gap (a solid box the other vehicles meet); it sinks into the body before the plate moves and rises after it is stowed.

## Constructor

```csharp
RampGate(float Height)
```

- `Height`: Its height above the hinge (units).

## Properties

### Height

```csharp
float Height { get; init; }
```

Its height above the hinge (units).

### Thickness

```csharp
float Thickness { get; init; }
```

Its thickness along the ramp's way out (units).

### Sink

```csharp
float Sink { get; init; }
```

How far it sinks (units): enough for its top to clear the plate sliding out over it.

### Mesh

```csharp
string? Mesh { get; init; }
```

Its mesh, its origin at its bottom's middle, standing up along y, the ramp's width across x (turned to the ramp's side; null: none drawn).
