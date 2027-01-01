# MountedWeapon

Record in `VehicleFramework.Vehicles`

A weapon on a station ([`WeaponStation.Weapons`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStation/)): what it is, its place there, and the vehicle's slot it is installed in (empty: built in).

## Constructor

```csharp
MountedWeapon(WeaponDefinition Weapon, WeaponPlace Place, int Index, string Slot = "")
```

## Properties

### Weapon

```csharp
WeaponDefinition Weapon { get; init; }
```

### Place

```csharp
WeaponPlace Place { get; init; }
```

### Index

```csharp
int Index { get; init; }
```

### Slot

```csharp
string Slot { get; init; }
```
