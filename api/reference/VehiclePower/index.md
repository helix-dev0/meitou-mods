# VehiclePower

Record in `VehicleFramework.Vehicles`

A vehicle's drive power: an engine's watts, or the driver's by strength.

## Properties

### Source

```csharp
PowerSource Source { get; init; }
```

Where the power comes from.

### Watts

```csharp
float Watts { get; init; }
```

An engine's power at the wheels, in watts.

### ManualWatts

```csharp
Vector2 ManualWatts { get; init; }
```

The power a driver of strength 0 and of strength 100 works at (watts, lerped by strength): about a sustained cyclist's 75 to 400 W.

### Efficiency

```csharp
float Efficiency { get; init; }
```

The share of a driver's work that reaches the wheels (a bicycle about 0.95, a hand cart less).

### Generates

```csharp
float Generates { get; init; }
```

The most electricity an engine's generator makes while the engine runs, in the game's power units (a generator building's `power output`; 0: none). The engines of a vehicle add up. It makes only what is drawn (`VehicleElectrics`).

### UnitWatts

```csharp
float UnitWatts { get; init; }
```

The drive power each unit of electricity made takes from the engine (watts).

## Methods

### Engine

```csharp
static VehiclePower Engine(float watts)
```

An engine of `watts`.

### Manual

```csharp
static VehiclePower Manual(float efficiency = 0.9)
```

Driven by the driver's strength, at `efficiency`.

### WattsFor

```csharp
float WattsFor(float strength)
```

The watts at the wheels for a driver of `strength` (0..100; read only for [`PowerSource.Manual`](https://helix-dev0.github.io/meitou-mods/api/reference/PowerSource/)).
