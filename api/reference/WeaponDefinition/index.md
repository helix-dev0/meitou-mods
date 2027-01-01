# WeaponDefinition

Record in `VehicleFramework.Vehicles`

What makes a component a weapon ([`ComponentDefinition.Weapon`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)), or a weapon built into a station ([`WeaponPlace.Weapon`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponPlace/)): what it does (`Behaviour`), how it stands by itself and what it looks like. The framework's own: [`TurretWeapon.Of`](https://helix-dev0.github.io/meitou-mods/api/reference/TurretWeapon/) (one of the game's turrets) and [`GunWeapon.Of`](https://helix-dev0.github.io/meitou-mods/api/reference/GunWeapon/) (a gun that shoots bolts); a mod's own behaviour is an [`IVehicleWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/).

## Constructor

```csharp
WeaponDefinition(IVehicleWeapon Behaviour)
```

## Properties

### Behaviour

```csharp
IVehicleWeapon Behaviour { get; init; }
```

### Draw

```csharp
float Draw { get; init; }
```

The electricity it draws while it is worked, in the game's power units (0: none). A station gets all its armed weapons ask for or none.

### Building

```csharp
string? Building { get; init; }
```

One of the game's turrets (null: none): the BUILDING record whose `gun turret` it is. Its carriage and its look are that building's, turned as the game turns them; it stands only on a plain mount.

### Carriage

```csharp
CarriageDefinition? Carriage { get; init; }
```

The carriage it stands on by itself, on a plain mount (null with no `Building`: it does not turn there).

### Parts

```csharp
IReadOnlyList<VehiclePart> Parts { get; init; }
```

The weapon itself as it is drawn where it stands: its origin its place, +z along the barrel.

### Muzzle

```csharp
Vector3 Muzzle { get; init; }
```

Where its shots leave, in its own space.

### Memory

```csharp
int Memory { get; init; }
```

The numbers of its own it keeps between ticks ([`WeaponTick.Memory`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)): saved and hashed by the framework.

### Sound

```csharp
ShotSoundDefinition? Sound { get; init; }
```

What a shot sounds like (null: silent; one of the game's turrets has the game's own sound). A weapon with a `SpinSound` plays none of it.

### SpinSound

```csharp
SpinSoundDefinition? SpinSound { get; init; }
```

The continuous sound of a weapon that spins (a rotary gun: its motor, and its shots as one buzz while it fires), heard while it spins or fires ([`WeaponLook`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/)) instead of a sound a shot (null: none).

### Flash

```csharp
string? Flash { get; init; }
```

The particle effect a shot shows at the muzzle (a `.pu` system's name; null: none), and for how long (seconds).

### FlashSeconds

```csharp
float FlashSeconds { get; init; }
```

### FlashGap

```csharp
float FlashGap { get; init; }
```

The least time between two flashes of this weapon (real seconds; 0: one each tick it fires): a gun firing many shots a second shows a flash every so often, not a burst of particles a shot.

### Spinning

```csharp
IReadOnlyList<VehiclePart> Spinning { get; init; }
```

What of it turns about its barrel's axis with its spin ([`WeaponLook.Spin`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/); a rotary gun's barrels): drawn in its own space turned about the axis along +z through `SpinAxis`, at `SpinRate` radians a second at full spin.

### SpinAxis

```csharp
Vector3 SpinAxis { get; init; }
```

### SpinRate

```csharp
float SpinRate { get; init; }
```

### Pose

```csharp
IWeaponPose? Pose { get; init; }
```

The mod's own way of drawing it and its station's carriage, from a number its behaviour gives ([`WeaponLook.Pose`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/)): one that folds, sinks or opens (null: drawn as the station's angles have it). The first of a station's weapons that has one poses it.

### Mechanism

```csharp
MechanismSoundDefinition? Mechanism { get; init; }
```

The sounds of its mechanism (null: none): a round loaded as its [`WeaponLook.Loads`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/) rises, and a motor's hum while its [`WeaponLook.Pose`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/) moves.

### Recoil

```csharp
RecoilDefinition? Recoil { get; init; }
```

How its shots shake its station and the vehicle's body as they are drawn (null: not at all). Display only.

### Shells

```csharp
IReadOnlyList<ShellDefinition> Shells { get; init; }
```

The shells it may launch ([`WeaponTick.Launch`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)): a shell is known by its id to the save only as one of a registered weapon's.

### Ammo

```csharp
IReadOnlyList<string> Ammo { get; init; }
```

The items it uses as ammunition, by record id, in the order it takes them (none: it needs none). They come from the vehicle's ammo store ([`VehicleDefinition.AmmoGrid`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), [`WeaponTick.TakeAmmo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)), which takes these items and the game's crossbow bolts and nothing else; worked from a seat whose rider loads them ([`SeatDefinition.LoadsWeapons`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatDefinition/)), first from what that one carries.
