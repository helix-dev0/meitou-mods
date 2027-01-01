# PendingDamage

Struct in `VehicleFramework.Vehicles`

Damage a vehicle is about to take ([`IVehicleListener.Damaging`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleListener/)).

## Properties

### Cause

```csharp
DamageCause Cause { get; init; }
```

### By

```csharp
CharacterId By { get; init; }
```

Who does it: a besieger, one whose bolt or blow went through a rider, a shell's shooter (`None`: nobody).

### Other

```csharp
VehicleId Other { get; init; }
```

The other vehicle in it: the one it crashed with, that blew up near it or whose foot stands on it ([`VehicleId.None`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleId/): none).

### At

```csharp
Vector3? At { get; init; }
```

Where it is struck, in the vehicle's own space as its definition's points are (null: nowhere in particular, as by fire, water or a command). A crash's is where the body met what it hit fastest.

### Amount

```csharp
float Amount { get; set; }
```

The health points it takes: finite and not negative.
