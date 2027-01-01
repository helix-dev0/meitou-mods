# HullThrusters

Record in `VehicleFramework.Vehicles`

A hull's side (tunnel) thrusters ([`WaterHull.Thrusters`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/)): one at the bow and one at the stern, pushing across, driven by `Watts` together (a motor of their own: not taken off the drive; they work while the engine runs). Their push is the screw's actuator-disc rule on the tunnel's disc with the tunnel's losses, strong at rest and fading as the hull gathers way (half at about 2 knots, little past 4), as a tunnel thruster's does.

## Constructor

```csharp
HullThrusters(float Watts)
```

## Properties

### Watts

```csharp
float Watts { get; init; }
```

### Bow

```csharp
Vector3? Bow { get; init; }
```

Where the bow thruster is (null: on the middle line 0.4 of the length ahead of the middle, half the draft under the water).

### Stern

```csharp
Vector3? Stern { get; init; }
```

Where the stern thruster is (null: as the bow's, astern).

### Diameter

```csharp
float? Diameter { get; init; }
```

The tunnels' diameter (units; null: as wide as their power needs, no more than [`HullThrust.DraftShare`](https://helix-dev0.github.io/meitou-mods/api/reference/HullThrust/) of the draft).
