# GunWeapon

Class in `VehicleFramework.Vehicles`, a `IVehicleWeapon`

The framework's gun ([`GunDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/GunDefinition/)): a weapon a mod makes of numbers. Its ammunition is its weapon's ([`WeaponDefinition.Ammo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/), the gun's own unless a mod sets it with `with`). For one that does more (a burst, a charge, a projectile of its own) a mod writes its own [`IVehicleWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/).

## Constructor

```csharp
GunWeapon(GunDefinition gun)
```

## Properties

### Gun

```csharp
GunDefinition Gun { get; }
```

## Methods

### Of

```csharp
static WeaponDefinition Of(GunDefinition gun)
```

The weapon of `gun`: give it its look, its carriage and its sound with `with`.

### Facts

```csharp
WeaponFacts Facts(WeaponTick tick)
```

### Work

```csharp
void Work(WeaponTick tick)
```

### Unworked

```csharp
void Unworked(Span<float> memory, float seconds)
```

### Look

```csharp
WeaponLook Look(ReadOnlySpan<float> memory)
```
