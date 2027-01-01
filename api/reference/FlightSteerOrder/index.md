# FlightSteerOrder

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Direct 3D steering for an air vehicle (a mod's keyboard or stick flight): horizontal X and Z (world, -1..1 of its top speed) and vertical Y (-1..1 of its climb or descent rate). While orders arrive (send every frame: the hold is `SteerGap` of game time) the player flies with no terrain-clearance protection (decided by the user); when orders stop or a zero vector arrives, the stock pilot resumes its mode's behaviour ([`FlightMode.Hover`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightMode/) hovers at cruise height, [`FlightMode.Land`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightMode/) looks for a landing spot). A parked aircraft takes off only on an upward steer (`Steer.Y > 0`). Ignored unless crewed, operable, fuelled, and not in [`FlightPhase.Emergency`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightPhase/), [`FlightPhase.Falling`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightPhase/) or [`FlightPhase.Adrift`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightPhase/).

## Constructor

```csharp
FlightSteerOrder(VehicleId Vehicle, Vector3 Steer)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Steer

```csharp
Vector3 Steer { get; init; }
```

### Yaw

```csharp
float? Yaw { get; init; }
```

Optional heading to turn its nose toward (radians about up from +z toward +x; null: turn toward the horizontal steer while moving, else keep its heading). Ignored for an airship while moving horizontally (an airship makes no way sideways).
