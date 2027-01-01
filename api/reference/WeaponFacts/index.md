# WeaponFacts

Record struct in `VehicleFramework.Vehicles`

What a weapon tells of itself each tick before its station aims ([`IVehicleWeapon.Facts`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/)).

## Constructor

```csharp
WeaponFacts(float Range, float ShotSpeed)
```

- `Range`: How far it reaches (units): its station takes no target further off, and the combat AI keeps its distance by it.
- `ShotSpeed`: How fast its shot flies (units a second): the station leads its target by it.

## Properties

### Range

```csharp
float Range { get; init; }
```

How far it reaches (units): its station takes no target further off, and the combat AI keeps its distance by it.

### ShotSpeed

```csharp
float ShotSpeed { get; init; }
```

How fast its shot flies (units a second): the station leads its target by it.

### Ready

```csharp
bool Ready { get; init; }
```

Whether it could shoot now if it bore (loaded, with ammunition): one that is not is no reason to take a target or to stay in a fight.

### TurnRate

```csharp
float? TurnRate { get; init; }
```

How fast it lets its carriage turn (radians a second; null: the carriage's own).

### Tolerance

```csharp
float Tolerance { get; init; }
```

How far off its aim it may be and still bear (degrees).

### Elevation

```csharp
float? Elevation { get; init; }
```

How it is aimed (radians up from the station's level; null: along the line to the target): lofted, its station turns to the target's bearing and holds this elevation, and bears by that ([`WeaponAiming.Lofted`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponAiming/)), as a launcher of shells that fly an arc does. The carriage's [`CarriageDefinition.Up`](https://helix-dev0.github.io/meitou-mods/api/reference/CarriageDefinition/) must reach it, or it never bears.

### MinRange

```csharp
float MinRange { get; init; }
```

The nearest it shoots at (units, level from its station): a nearer target is not borne on.
