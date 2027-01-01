# ShellView

Record in `VehicleFramework.Vehicles`

A shell in flight as the display gets it ([`VehicleViews.Shells`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleViews/)): its number, what it is, where it is and its velocity (units a second).

## Constructor

```csharp
ShellView(int Id, ShellDefinition Definition, Vector3 Position, Vector3 Velocity)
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

### Position

```csharp
Vector3 Position { get; init; }
```

### Velocity

```csharp
Vector3 Velocity { get; init; }
```
