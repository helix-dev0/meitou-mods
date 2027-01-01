# RampView

Record struct in `VehicleFramework.Vehicles`

One of a vehicle's ramps as the display reads it: how far it is lowered (0 raised, 1 lowered), whether it is going down or down, and its fit to the ground ([`VehicleSnapshot.RampFit`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)).

## Constructor

```csharp
RampView(float Lowered, bool Down, float Fit)
```

## Properties

### Lowered

```csharp
float Lowered { get; init; }
```

### Down

```csharp
bool Down { get; init; }
```

### Fit

```csharp
float Fit { get; init; }
```

### Open

```csharp
bool Open { get; }
```

Whether it is fully down and staying down.
