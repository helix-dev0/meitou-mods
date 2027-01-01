# BurstView

Record in `VehicleFramework.Vehicles`

A shell's burst as the display gets it ([`VehicleViews.Bursts`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleViews/), for a second after it): the shell's number, what it was, where and the tick.

## Constructor

```csharp
BurstView(int Id, ShellDefinition Definition, Vector3 Point, long Tick)
```

## Properties

### Id

```csharp
int Id { get; init; }
```

### Definition

```csharp
ShellDefinition Definition { get; init; }
```

### Point

```csharp
Vector3 Point { get; init; }
```

### Tick

```csharp
long Tick { get; init; }
```

### Water

```csharp
bool Water { get; init; }
```

Whether it burst on the water (at the waves' surface as the simulation read it, or the level where it read none).
