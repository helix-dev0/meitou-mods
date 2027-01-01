# WeaponAiming

Static class in `VehicleFramework.Vehicles`

The geometry of a carriage ([`CarriageDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/CarriageDefinition/)): its joints' frames for a turn and a tilt, and the step that brings them toward a point within its limits. All in the station's space; nothing of the world.

## Methods

### Station

```csharp
static Matrix4x4 Station(WeaponStationDefinition station)
```

The station's frame in its definer's space: turned to its yaw at its place.

### First

```csharp
static Matrix4x4 First(CarriageDefinition carriage, float yaw, float pitch)
```

The frame of what moves with the carriage's first joint only, in the station's space at `yaw` and `pitch`: its origin at the pivot, turned.

### Riding

```csharp
static Matrix4x4 Riding(CarriageDefinition carriage, float yaw, float pitch)
```

The frame what rides the carriage lies in (its weapons, its second joint's parts), in the station's space at `yaw` and `pitch` (up positive): its origin at the elbow and +z the way it points.

### Turned

```csharp
static Matrix4x4 Turned(CarriageDefinition carriage, float yaw, float pitch)
```

The frame of the carriage's turning parts ([`CarriageDefinition.Turning`](https://helix-dev0.github.io/meitou-mods/api/reference/CarriageDefinition/)) at `yaw` and `pitch`: its first joint.

### Turned

```csharp
static Matrix4x4 Turned(CarriageDefinition carriage, float yaw)
```

A turret's turning frame at `yaw` (`Turned` with the tilt at level).

### Tilted

```csharp
static Matrix4x4 Tilted(CarriageDefinition carriage, float yaw, float pitch)
```

The frame of the carriage's tilting parts ([`CarriageDefinition.Tilting`](https://helix-dev0.github.io/meitou-mods/api/reference/CarriageDefinition/)) at `yaw` and `pitch`: its second joint (what rides it).

### Placed

```csharp
static Matrix4x4 Placed(WeaponPlace place, in Matrix4x4 frame)
```

A weapon's frame on its place, given the frame the place lies in.

### Weapon

```csharp
static Matrix4x4 Weapon(WeaponStation station, int index, float[] angles, in Matrix4x4 frame)
```

The frame weapon `index` of `station` lies in, with the station's `angles` (turn and tilt, radians) and its `frame`: on the station's carriage, on its own, or fixed.

### Turn

```csharp
static float Turn(CarriageDefinition carriage, Vector3 aim, ref float yaw, ref float pitch, float step)
```

Turns and tilts the carriage toward `aim` (a point of the station's space) by at most `step` radians each, never past its limits and never through its dead zone (one that turns all round goes the short way). Returns how far it still points off the aim (degrees): large for an aim its limits keep it from.

### Want

```csharp
static (float, float) Want(CarriageDefinition carriage, Vector3 aim)
```

Where the carriage comes to rest aiming at `aim`: the turn and the tilt `Turn` settles on, within its limits.

### Bears

```csharp
static bool Bears(CarriageDefinition carriage, Vector3 aim, float tolerance)
```

Whether the carriage can bear on `aim`: settled on it within its limits (`Want`), it points no more than `tolerance` degrees off it.

### Lofted

```csharp
static Vector3 Lofted(CarriageDefinition? carriage, Vector3 aim, float elevation)
```

The point a lofted carriage aims for to shoot at `aim` (both in the station's space; [`WeaponFacts.Elevation`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponFacts/)): on the aim's bearing from its pivot (the station's point without a carriage), `elevation` radians up from the station's level, so far that where its joints stand does not change the angle. The turn, the tilt and whether it bears then go by that point as by any other.

### Rest

```csharp
static void Rest(CarriageDefinition carriage, ref float yaw, ref float pitch, float step)
```

Brings the carriage back toward its rest (straight ahead, level) by at most `step` radians each.

### Off

```csharp
static float Off(CarriageDefinition carriage, Vector3 aim, float yaw, float pitch)
```

How far the carriage at `yaw` and `pitch` points off `aim` (degrees).
