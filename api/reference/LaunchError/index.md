# LaunchError

Record struct in `VehicleFramework.Vehicles`

How far a shell leaves off the launch that lands it on its point ([`ShellDefinition.Velocity`](https://helix-dev0.github.io/meitou-mods/api/reference/ShellDefinition/)): its speed off by `Speed` (a share), its bearing turned by `Bearing` and its elevation raised by `Elevation` (radians). None: exactly on.

## Constructor

```csharp
LaunchError(float Speed, float Bearing, float Elevation)
```

## Properties

### Speed

```csharp
float Speed { get; init; }
```

### Bearing

```csharp
float Bearing { get; init; }
```

### Elevation

```csharp
float Elevation { get; init; }
```
