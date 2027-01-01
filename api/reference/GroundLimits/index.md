# GroundLimits

Record in `VehicleFramework.Vehicles`

What a ground vehicle's top speed is made of ([`TopSpeeds.Limits`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/)): speeds in units per second.

## Constructor

```csharp
GroundLimits(float Power, float? Gearbox, float Drag)
```

- `Power`: What its power alone gives against its rolling and its resistance, laden with its design load and full tanks.
- `Gearbox`: Its gearing's top speed ([`Gearing.TopSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/)) or a walker's pace ([`WalkerDefinition.Pace`](https://helix-dev0.github.io/meitou-mods/api/reference/WalkerDefinition/)), the lower, or null without either.
- `Drag`: Its [`VehicleDefinition.Resistance`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) as fitted over the bare chassis' (1: as the chassis has it).

## Properties

### Power

```csharp
float Power { get; init; }
```

What its power alone gives against its rolling and its resistance, laden with its design load and full tanks.

### Gearbox

```csharp
float? Gearbox { get; init; }
```

Its gearing's top speed ([`Gearing.TopSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/)) or a walker's pace ([`WalkerDefinition.Pace`](https://helix-dev0.github.io/meitou-mods/api/reference/WalkerDefinition/)), the lower, or null without either.

### Drag

```csharp
float Drag { get; init; }
```

Its [`VehicleDefinition.Resistance`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) as fitted over the bare chassis' (1: as the chassis has it).

### ByGearbox

```csharp
bool ByGearbox { get; }
```

Whether the gearing, not the power, sets the top speed.

### Speed

```csharp
float Speed { get; }
```

The top speed: the lower of the two.
