# WeaponLook

Record struct in `VehicleFramework.Vehicles`

What the display shows of a weapon ([`StationView.Looks`](https://helix-dev0.github.io/meitou-mods/api/reference/StationView/), from [`IVehicleWeapon.Look`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/)): its spin (0 at rest to 1 at full speed) and the shots a second it fires now (0: it does not fire).

## Constructor

```csharp
WeaponLook(float Spin, float Rate)
```

## Properties

### Spin

```csharp
float Spin { get; init; }
```

### Rate

```csharp
float Rate { get; init; }
```

### Pose

```csharp
float Pose { get; init; }
```

A number of its own for its [`WeaponDefinition.Pose`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/) (what it means is the weapon's: how far it is put away, say).

### Loads

```csharp
int Loads { get; init; }
```

How many rounds it holds loaded, already taken from its ammunition: as it rises, its [`WeaponDefinition.Mechanism`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/) is heard loading one, and with any it is not out of ammunition though none is left to take ([`WeaponStatus.NoAmmo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStatus/)).

### Loading

```csharp
bool Loading { get; init; }
```

Whether it is being loaded and can't fire until it is ([`WeaponStatus.Reloading`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStatus/)).

### Firing

```csharp
bool Firing { get; }
```
