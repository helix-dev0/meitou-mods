# HullScrew

Static class in `VehicleFramework.Vehicles`

A hull's screw as an actuator disc (momentum theory): the power it is given, less its blades' and shaft's losses (`Efficiency`), drives water through its disc, and the push that makes is bounded by the disc's size. At rest it pushes with its bollard pull, `(2ρA)^⅓ (ηP)^⅔`, and no harder than its disc holds before it cavitates (`Cavitation`); as the water comes in faster the push falls toward the power over the speed. A small disc on a big engine wastes most of its power churning the water. A screw of a fixed pitch ([`WaterHull.ScrewPitch`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/)) loses its push toward the speed it is pitched for, where it has none: (1 - (V / pitch)³) of it, little until near that speed. Paddles are taken as a screw too.

## Fields

### Efficiency

```csharp
const float Efficiency = 0.75
```

The share of its power a well matched screw turns into the water's momentum: its blades' drag and the shaft's losses taken out (the losses of the disc itself come on top of it).

### Cavitation

```csharp
const float Cavitation = 100000
```

The pressure over its disc a screw holds at rest before it cavitates (Pa: about the air's on the water); the water flowing in adds its own dynamic pressure, so a screw bites harder at speed.

### DraftShare

```csharp
const float DraftShare = 0.7
```

A screw's default diameter as a share of its hull's draft, and the least (units): an outboard's on a skiff.

### LeastDiameter

```csharp
const float LeastDiameter = 2.5
```

A screw's default diameter as a share of its hull's draft, and the least (units): an outboard's on a skiff.

## Methods

### Diameter

```csharp
static float Diameter(VehicleDefinition d)
```

The diameter of `d`'s screw (units).

### Position

```csharp
static Vector3 Position(VehicleDefinition d)
```

Where `d`'s main screw is in the vehicle's space.

### Count

```csharp
static int Count(VehicleDefinition d)
```

How many screws `d` has: its main one and its [`WaterHull.MoreScrews`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/).

### Of

```csharp
static (Vector3, float, float) Of(VehicleDefinition d, int i)
```

Screw `i` of `d` (0: the main one): where it is, its diameter (units) and the speed it is pitched for (units a second; infinite: matched to any).

### Thrust

```csharp
static float Thrust(VehicleDefinition d, float watts, float inflow)
```

What all of `d`'s screws push with together on `watts` (shared equally among them) with the water coming into them at `inflow` (units per second, along the way they push; none or less: from rest), a force in the world's units.

### Thrust

```csharp
static float Thrust(VehicleDefinition d, int i, float watts, float inflow)
```

What screw `i` of `d` pushes with on its share of `watts` at `inflow`.

### Thrust

```csharp
static float Thrust(float diameter, float watts, float inflow, float share = 0.75, float pitch = Infinity)
```

What a screw of `diameter` units pushes with on `watts` at `inflow`, `share` of the power reaching the water, pitched for `pitch` units a second (see `Thrust`).

### Wash

```csharp
static float Wash(VehicleDefinition d, float thrust, float inflow)
```

The speed of the screw's wash behind it (units per second) while it pushes with `thrust` (world units) at `inflow`: the far wake's, what a rudder behind it is swept by.

### Wash

```csharp
static float Wash(float diameter, float thrust, float inflow)
```

The wash of a screw of `diameter` units (see `Wash`).
