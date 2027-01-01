# CarriageDefinition

Record in `VehicleFramework.Vehicles`

A mount that aims, as data: a turret of two joints, each within its limits and no faster than `TurnRate`: it turns about the up axis through `Pivot` and then tilts about the axis across through `Elbow`. What stands on it rides the tilting frame. A station's own (an arm that carries guns, [`WeaponStationDefinition.Carriage`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStationDefinition/)) or a weapon's (the pintle it stands on by itself, [`WeaponDefinition.Carriage`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)). Its limits are its dead zones: a target outside them is not shot at.

## Properties

### Pivot

```csharp
Vector3 Pivot { get; init; }
```

The point the first joint's axis goes through, in the station's space (units; the station's own point: zero).

### Elbow

```csharp
Vector3 Elbow { get; init; }
```

The point the second joint's axis goes through, from `Pivot` in the first joint's frame: the origin of what rides the carriage.

### Left

```csharp
float Left { get; init; }
```

How far it turns from the way the station faces, to the left (toward -x) and to the right (radians, each 0 to pi; pi both: all round).

### Right

```csharp
float Right { get; init; }
```

### Down

```csharp
float Down { get; init; }
```

How far it tilts down and up from level (radians, each 0 to half pi).

### Up

```csharp
float Up { get; init; }
```

### TurnRate

```csharp
float TurnRate { get; init; }
```

The fastest it turns and tilts (radians a second). A weapon may say its own ([`WeaponFacts.TurnRate`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponFacts/)).

### Fixed

```csharp
IReadOnlyList<VehiclePart> Fixed { get; init; }
```

What is drawn of it: fixed in the station's space, moving with its turn and moving with its tilt, each with its joint's frame (the first joint's origin the `Pivot`, the second's the `Elbow`): its turning parts at the pivot and its tilting ones, carried by them, at the elbow. A part's [`VehiclePart.Motion`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePart/) is not read here.

### Turning

```csharp
IReadOnlyList<VehiclePart> Turning { get; init; }
```

### Tilting

```csharp
IReadOnlyList<VehiclePart> Tilting { get; init; }
```
