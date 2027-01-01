# HullThrust

Static class in `VehicleFramework.Vehicles`

A hull's side (tunnel) thrusters ([`HullThrusters`](https://helix-dev0.github.io/meitou-mods/api/reference/HullThrusters/)): a screw in a tunnel across the hull at the bow and one at the stern, each on half the thrusters' power, pushing across. Each is the screw's actuator disc ([`HullScrew.Thrust`](https://helix-dev0.github.io/meitou-mods/api/reference/HullScrew/)) on the tunnel's disc, with the tunnel's losses (`Efficiency`: a tunnel thruster gives about 130 N a kW at rest, against the 330 an ideal disc of its size would), the tunnel by default as wide as its power needs (`KilowattMetres`: 1.2 m for 150 kW, as built), no wider than `DraftShare` of the draft. Its push fades as the hull gathers way (the stream past the tunnel's mouths bends its jet back along the hull and sucks on the hull behind it): half at `FadeSpeed`, about 2 knots, and a fifth at 4, after Brix's Manoeuvring Technical Manual (1993).

## Fields

### DraftShare

```csharp
const float DraftShare = 0.7
```

### Efficiency

```csharp
const float Efficiency = 0.4
```

The share of their power tunnel thrusters turn into the water's momentum (motor, gear and tunnel losses taken out).

### FadeSpeed

```csharp
const float FadeSpeed = 10
```

The hull's way (units a second) at which the thrusters' push is half its push at rest.

## Methods

### Fitted

```csharp
static bool Fitted(VehicleDefinition d)
```

Whether `d` has thrusters that push.

### Position

```csharp
static Vector3 Position(VehicleDefinition d, bool bow)
```

Where `d`'s bow thruster (`bow`) or stern thruster is in the vehicle's space.

### Diameter

```csharp
static float Diameter(VehicleDefinition d)
```

The diameter of `d`'s tunnels (units).

### Push

```csharp
static float Push(VehicleDefinition d, float speed)
```

What each of `d`'s two thrusters pushes across with at full power with the hull going `speed` units a second along its length (a force in the world's units; 0 without thrusters).

### Fade

```csharp
static float Fade(float speed)
```

The share of their push at rest thrusters keep with the hull going `speed` units a second.
