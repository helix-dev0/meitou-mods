# StationTick

Class in `VehicleFramework.Vehicles`

A worked station in one tick, as its targeting and its weapons see it: the world, who works it and where it stands. Reused: keep nothing of it past the call.

## Properties

### World

```csharp
World World { get; }
```

### VehicleId

```csharp
VehicleId VehicleId { get; }
```

The vehicle ([`VehicleSystem.View`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/) gives its state) and the station on it.

### Station

```csharp
WeaponStation Station { get; }
```

### Slot

```csharp
int Slot { get; }
```

The operator: its slot in the character table and its id.

### Operator

```csharp
CharacterId Operator { get; }
```

### Position

```csharp
Vector3 Position { get; }
```

Where the station stands in the world and the way it faces at rest (radians).

### Yaw

```csharp
float Yaw { get; }
```

### Frame

```csharp
Matrix4x4 Frame { get; }
```

The station's frame in the world, tilted as the vehicle is.

### Range

```csharp
float Range { get; }
```

How far its armed weapons reach (the furthest of them).

### AtWill

```csharp
bool AtWill { get; }
```

Whether a weapon of it fires at will ([`WeaponSwitch.AtWill`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponSwitch/); its operator takes targets of its own only then), and the target the player ordered it onto (-1: none).

### Ordered

```csharp
int Ordered { get; }
```

### Current

```csharp
CharacterId Current { get; }
```

The target it had last tick (none: none).

## Methods

### Reaches

```csharp
bool Reaches(int target, float? range = null)
```

Whether the character in slot `target` is within `range` of the operator by the game's range rule (its height over the target counted); within the station's range when none is given.

### CanBear

```csharp
bool CanBear(int target)
```

Whether the station could bear on the character in slot `target` now: one of its weapons may shoot at it by the player's switches ([`WeaponSwitch`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponSwitch/)) and reaches it (`Reaches`, that weapon's range) and its carriage, settled on where that weapon would aim, points within that weapon's tolerance of it inside its limits (one of the game's turrets turns all round; a weapon that does not turn must already point at it). The question a target choice asks of a candidate; it does not turn the station.

### CanBear

```csharp
bool CanBear(int target, int index)
```

Whether weapon `index` of the station could bear on the character in slot `target` now (as `CanBear` for one weapon): its switches allow it, it reaches it and not too near, its carriage settled on its aim points within its tolerance, and the weapon would take it ([`IVehicleWeapon.Takes`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/)).

### Beyond

```csharp
bool Beyond(int target, float least)
```

Whether the character in slot `target` stands at least `least` units from the station, measured level.

### Landing

```csharp
Vector3 Landing(ShellDefinition shell, Vector3 from, Vector3 point)
```

Where `shell` launched from `from` at `point` bursts: the point, or the first building in its way (a roof over it), as the shells themselves have it.

### Crowd

```csharp
(int, int) Crowd(Vector3 point, float reach, float friendReach)
```

Who stands round `point`: the live hostiles not down within `reach` (whom the operator takes for enemies, as the game's turret choice does: `CharacterFacts.RegardsEnemy`) that no building shelters from a burst there (as a shell's burst has it: `Burst`), and the operator's own side within `friendReach`, sheltered or not: its faction and the factions allied to it, whoever rides or stands on this vehicle, and the vehicle itself (its footprint). The question a weapon that hurts all round a point asks before it shoots there.

### Crowd

```csharp
(int, int) Crowd(Vector3 point, Vector3 burst, float reach, float friendReach, int enough)
```

`Crowd` with the shelter looked at from `burst` (where a burst aimed at the point goes off: on a roof over it), the hostiles counted up to `enough` and the look over at the first friend when that is given: what a yes-or-no question needs, with no more shelter tests than that.
