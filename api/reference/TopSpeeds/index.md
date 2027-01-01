# TopSpeeds

Static class in `VehicleFramework.Vehicles`

The one place a vehicle's speeds come from: its top speed (`Of`, the definition's [`VehicleDefinition.TopSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), which [`VehicleDefinition.WithInstalled`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) sets from here), what it makes in ideal conditions and no limit of the physics; what it makes now with the power and mass it has (`Attainable`); and the real limit of its drive (`DriveLimit`). An engine's is worked out of its power: on wheels against the rolling of the laden weight and what resists its way (`Along`), on water against the hull's drag, under a rotor from what hovering leaves, under gas from the propeller's push against the drag. The laden weight is the definition's [`VehicleDefinition.DesignMass`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/): its design load and its tanks full. Everything is in the world's units (10 to a metre) but the powers, in watts.

## Fields

### Least

```csharp
const float Least = 1
```

The least an engine's top speed is (units per second): one worked out lower is none, and the vehicle does not move as fitted ([`VehicleDefinition.Powerless`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)).

## Methods

### Of

```csharp
static float Of(VehicleDefinition d)
```

The top speed of `d` as it is fitted (units per second). Worked out for an engine's: a hull's and an airship's always (their physics is that balance), a wheeled vehicle's and a rotor craft's when the definition gives its [`VehicleDefinition.Resistance`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/). Any other's is the definition's own (muscle power, a chassis without the figure). A ground vehicle's is no more than its gearing's ([`Gearing.TopSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/)), and none when its pull does not take its [`VehicleDefinition.LeastClimb`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/). One under `Least` is 0.

### Astern

```csharp
static float Astern(VehicleDefinition d)
```

The top speed of `d` going backwards (units per second). A hull's is where its screw's push there, [`WaterHull.Astern`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/) of its push ahead, meets the same resistance; a paddled hull's its pace times the cube root of that share. On wheels or legs it is where the drive gives no more that way: a walker's [`WalkerDefinition.BackShare`](https://helix-dev0.github.io/meitou-mods/api/reference/WalkerDefinition/) of its top speed, any other's [`VehicleDefinition.BackShare`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) of it (null: `ReverseShare`, and no less than drivers back it at by themselves, `BackingSpeed`; just that on two wheels in line, which have no reverse gear: its rider walks it back). An air vehicle's is its [`VehicleDefinition.TopSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/).

### Limits

```csharp
static GroundLimits? Limits(VehicleDefinition d)
```

What the top speed of a ground vehicle with an engine and a [`VehicleDefinition.Resistance`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) is made of (the one `Of` takes), or null for any other or one that makes no way as fitted.

### PullSpeed

```csharp
static float PullSpeed(VehicleDefinition d)
```

A ground vehicle's speed under which its drive no longer grows as power over speed (units per second): its gearing's, else [`Gearing.PullSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/)'s default.

### Climbs

```csharp
static bool Climbs(float degrees, float rolling, float watts, float pullSpeed, float mass)
```

Whether a pull from rest of `watts` over `pullSpeed` takes `mass` kilograms up a slope of `degrees` rolling the share `rolling` of its weight (0 degrees: always).

### Ground

```csharp
static float Ground(float rolling, float resistance, float watts, float mass)
```

On wheels: the speed at which rolling `mass` kilograms (the share `rolling` of the weight, whatever the speed) and `resistance` (times the square of the speed) together take `watts`.

### Hull

```csharp
static float Hull(VehicleDefinition d, float watts, float share = 1, float? mass = null)
```

On water: where the push of `d`'s screw on `watts` ([`HullScrew.Thrust`](https://helix-dev0.github.io/meitou-mods/api/reference/HullScrew/), `share` of it) meets the hull's resistance (`Resistance`) on calm water, weighing `mass` kilograms (null: its design mass).

### HullResistance

```csharp
static float HullResistance(VehicleDefinition d, float speed)
```

The water's resistance to hull `d` going `speed` units a second on calm water with its design mass (a force in the world's units, `Resistance`): what its screw's push meets at its top speed.

### Rotor

```csharp
static float Rotor(FlightDefinition flight, float resistance, float watts, float mass)
```

Under a rotor: what `watts` leave over hovering with `mass` kilograms, turned into way against `resistance`, and no faster than leaning at its [`FlightDefinition.MaxTilt`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightDefinition/) holds that resistance with its lift (its weight's). A heavier one is slower by its power, and one that does not take off with it ([`FlightDefinition.TakesOff`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightDefinition/)) makes no way at all.

### Gas

```csharp
static float Gas(FlightDefinition flight, float drag, float watts)
```

Under gas: where the propeller's push on `watts` ([`FlightDefinition.Push`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightDefinition/): a standing propeller's, and no more than its power gives at the speed) meets the body's `drag`.
