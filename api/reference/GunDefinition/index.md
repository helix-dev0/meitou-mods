# GunDefinition

Record in `VehicleFramework.Vehicles`

A gun that shoots the game's bolts ([`GunWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/GunWeapon/)), as data: one shot every `Interval` while its station bears and the line is clear, each a shot of one of `Ammo` where it needs any; several on one station fire in turn, spread over the interval. An interval shorter than a tick fires as many shots a tick as it makes up, each a bolt, a roll and a round of its own. One that spins (`SpinUp`, a rotary gun) fires only at full spin.

## Properties

### Range

```csharp
float Range { get; init; }
```

How far it reaches (units) and how fast its shot flies (units a second).

### ShotSpeed

```csharp
float ShotSpeed { get; init; }
```

### Interval

```csharp
float Interval { get; init; }
```

The seconds between two shots.

### DamageMin

```csharp
float DamageMin { get; init; }
```

A shot's pierce damage, between the two by its roll: what the game's bolt carries (worn armour takes its flat pierce defence off it, up to 90 for the best plate a piece, and it bleeds twice as a cut does).

### DamageMax

```csharp
float DamageMax { get; init; }
```

### Spread

```csharp
float Spread { get; init; }
```

How far a shot goes off the barrel at most (degrees): the gun's own `Spread`, whoever works it, and on top of it the operator's unsteadiness (`Unsteady`), `Deviation` at no Turrets skill and none at 100. The shots fill that cone evenly (uniform in its disc).

### Deviation

```csharp
float Deviation { get; init; }
```

### Tolerance

```csharp
float Tolerance { get; init; }
```

How far off its aim its station may be and still shoot (degrees).

### TurnRate

```csharp
float? TurnRate { get; init; }
```

How fast it lets its carriage turn (radians a second; null: the carriage's own).

### Mesh

```csharp
string Mesh { get; init; }
```

The mesh a shot shows in flight (empty: none).

### TracerLength

```csharp
float? TracerLength { get; init; }
```

How long a shot's tracer is in flight (units; the engine's tracers option), a short streak for a bullet; null: the engine's, 0.2 s of its flight. Display only.

### Ammo

```csharp
IReadOnlyList<string> Ammo { get; init; }
```

The items it can use, a shot each (their records' ids, in the order it takes them; none: it needs none): its weapon's [`WeaponDefinition.Ammo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/) ([`WeaponTick.TakeAmmo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)).

### SpinUp

```csharp
float SpinUp { get; init; }
```

The seconds it takes to spin up from rest to full spin and to run down from full spin to rest (0 both: it does not spin, today's gun). It spins up while its station has a target it can bear on ([`WeaponTick.CanBear`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/): in its arc and reach, so it spins up while its carriage still turns, and not for a target in its dead zone), it is loaded and the station is worked; it runs down otherwise, also with nobody at it. It fires only at full spin.

### SpinDown

```csharp
float SpinDown { get; init; }
```

### Spins

```csharp
bool Spins { get; }
```

Whether it spins (`SpinUp`, `SpinDown`).

## Methods

### Unsteady

```csharp
float Unsteady(float turrets)
```

The operator's unsteadiness at `turrets` (its Turrets level, 0 to 100; degrees): `Deviation` times (1 - level / 100) squared, so a novice is about as wild as the game's crossbow rule makes it and the last levels still count, and none at 100.

### Off

```csharp
float Off(float turrets, float roll)
```

How far off its barrel a shot goes (degrees) with `roll` (0 to 1): the cone of `Spread` and the operator's `Unsteady` at `turrets`, filled evenly over its disc (the square root of the roll).
