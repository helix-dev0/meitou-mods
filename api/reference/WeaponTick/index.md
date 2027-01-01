# WeaponTick

Class in `VehicleFramework.Vehicles`

One weapon of a worked station in one tick ([`IVehicleWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/)): where it points, what its station aims at, its own numbers and what it may do. Reused: keep nothing of it past the call.

## Properties

### Station

```csharp
StationTick Station { get; }
```

### World

```csharp
World World { get; }
```

### Weapon

```csharp
MountedWeapon Weapon { get; }
```

What it is, and its place on the station.

### Index

```csharp
int Index { get; }
```

Its number among its station's weapons (from 0), and how many those are.

### Count

```csharp
int Count { get; }
```

### Turret

```csharp
TurretGun? Turret { get; }
```

The game's turret it is ([`WeaponDefinition.Building`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)), as the game's data has it; null for any other weapon.

### Seconds

```csharp
float Seconds { get; }
```

The seconds this tick lasts.

### Operator

```csharp
int Operator { get; }
```

The operator's slot in the character table.

### Target

```csharp
int Target { get; }
```

The slot of the character its station aims at (-1: none, or one this weapon may not shoot at: it does not fire at will and is not ordered onto it), the point it aims for, and whether this weapon bears on it: its station within the weapon's tolerance of the aim and the target within the weapon's own range ([`WeaponFacts`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponFacts/)). Not yet known in [`IVehicleWeapon.Facts`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/).

### Aim

```csharp
Vector3? Aim { get; }
```

### Bears

```csharp
bool Bears { get; }
```

### CanBear

```csharp
bool CanBear { get; }
```

Whether it could bear on its station's target once its carriage is round ([`StationTick.CanBear`](https://helix-dev0.github.io/meitou-mods/api/reference/StationTick/)): in its arc and reach, whatever the carriage points at now. A gun that spins up gets ready on it while the carriage turns.

### Muzzle

```csharp
Vector3 Muzzle { get; }
```

Where its shots leave and the way they go (unit length), in the world.

### Forward

```csharp
Vector3 Forward { get; }
```

### Memory

```csharp
Span<float> Memory { get; }
```

Its own numbers ([`WeaponDefinition.Memory`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/) of them, all 0 when it is installed): saved and hashed.

### Shots

```csharp
int Shots { get; }
```

The shots it has fired (`Fired`).

## Methods

### ToWorld

```csharp
Vector3 ToWorld(Vector3 local)
```

A point of the weapon's own space (its origin its place, +z along the barrel) in the world, as it stands now.

### Skill

```csharp
float Skill(StatsEnumerated stat)
```

The operator's level in `stat` as it is now (its injuries and gear counted).

### Roll

```csharp
float Roll(int which)
```

A number from 0 to 1 of this weapon's own, the same for the same shot count and `which` in every run.

### LineClear

```csharp
bool LineClear()
```

Whether a shot from the muzzle at the station's aim may go, by the game's fire decision (no friend first on the line, no building before the target).

### Shoot

```csharp
bool Shoot(float speed, float range, float damage, string mesh, float degrees, int? gameSound = null)
```

Fires a bolt of the game's from the muzzle the way the weapon points, turned off it by `degrees` in a direction of its own roll: the operator's shot, as a turret's harpoon is (its Turrets level, its crimes, the target's alert), flown and landed by the game. `mesh` is shown in flight (empty: nothing); `gameSound` is one of the game's turret shot sounds to play (null: the weapon's own, [`WeaponDefinition.Sound`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)). Counts as a shot (`Fired`). False when nothing was fired (no target).

### Shoot

```csharp
bool Shoot(float speed, float range, float damage, string mesh, float degrees, int? gameSound, float? tracerLength)
```

`Shoot` with the length of the shot's tracer in units (`tracerLength`, [`GunDefinition.TracerLength`](https://helix-dev0.github.io/meitou-mods/api/reference/GunDefinition/); null: the engine's).

### Launch

```csharp
bool Launch(ShellDefinition shell, Vector3 point, Vector3? from = null)
```

Launches `shell` (one of its weapon's [`WeaponDefinition.Shells`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)) from `from` (null: the muzzle) to land at `point`, in the operator's name: it leaves at the shell's elevation on the point's bearing at the speed that brings it there ([`ShellDefinition.Elevation`](https://helix-dev0.github.io/meitou-mods/api/reference/ShellDefinition/)), flies under the shell's gravity and bursts where it meets the ground (`VehicleShells`). Counts as a shot (`Fired`); takes no ammunition. False when nothing was launched (a shell its weapon does not name, a point it cannot reach at that elevation).

### Launch

```csharp
bool Launch(ShellDefinition shell, Vector3 point, Vector3? from, LaunchError error)
```

`Launch`, the shell leaving off its solution by `error` (its own dispersion, [`LaunchError`](https://helix-dev0.github.io/meitou-mods/api/reference/LaunchError/)).

### Fired

```csharp
void Fired()
```

A shot was fired: its sound and its flash are shown ([`WeaponDefinition.Sound`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/), [`WeaponDefinition.Flash`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)), and the rolls move on.

### ReloadXp

```csharp
void ReloadXp()
```

The operator's XP for `Seconds` of reloading, as a turret's gunner earns it.

### Ammo

```csharp
int Ammo()
```

How many shots of its own ammunition ([`WeaponDefinition.Ammo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)) there are for it, as the game counts a crossbow's bolts (an item's charges, a plain item one): in the vehicle's ammo store and, where its operator's seat has it load by hand ([`SeatDefinition.LoadsWeapons`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatDefinition/)), on its operator. With [`VehicleCheat.FreeAmmo`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleCheat/) always plenty.

### Ammo

```csharp
int Ammo(string item)
```

How many shots of the item `item` (its record's id) there are for it, as `Ammo`.

### TakeAmmo

```csharp
bool TakeAmmo()
```

Takes one shot of its own ammunition as the game takes a bolt (a charge, the item gone with its last): where its operator loads by hand, first from what that one carries, the first kind in its list it has; then from the vehicle's ammo store, a started item first, else a fresh one of the first kind it holds ([`VehicleAmmo.Next`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleAmmo/)). False when there is none. With [`VehicleCheat.FreeAmmo`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleCheat/) nothing is taken, and it is true.

### TakeAmmo

```csharp
bool TakeAmmo(string item)
```

Takes one shot of `item`, as `TakeAmmo`.
