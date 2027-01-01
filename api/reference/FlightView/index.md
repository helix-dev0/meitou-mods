# FlightView

Record in `VehicleFramework.Vehicles`

An air vehicle's flight as published: its mode, its phase, its rotor's speed (0 to 1), the share of its most lift it gives and its height over what lies under it (units).

## Constructor

```csharp
FlightView(FlightMode Mode, FlightPhase Phase, float Rotor, float Lift, float Above)
```

## Properties

### Mode

```csharp
FlightMode Mode { get; init; }
```

### Phase

```csharp
FlightPhase Phase { get; init; }
```

### Rotor

```csharp
float Rotor { get; init; }
```

### Lift

```csharp
float Lift { get; init; }
```

### Above

```csharp
float Above { get; init; }
```

### CruiseHeight

```csharp
float CruiseHeight { get; init; }
```

The height over the ground it is set to fly at (units; [`SetFlightHeight`](https://helix-dev0.github.io/meitou-mods/api/reference/SetFlightHeight/)).

### Thrust

```csharp
float Thrust { get; init; }
```

An airship's propellers, each -1 to 1 of its most: the push along its nose (negative: back) and the turn of its nose.

### Turn

```csharp
float Turn { get; init; }
```
