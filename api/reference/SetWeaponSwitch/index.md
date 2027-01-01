# SetWeaponSwitch

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Sets one of the player's switches of a vehicle's weapon ([`WeaponSwitch`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponSwitch/)): the vehicle window's Weapons tab, the console's `vehicle fire`. Taken while paused too.

## Constructor

```csharp
SetWeaponSwitch(VehicleId Vehicle, string Station, int Weapon, WeaponSwitch Switch, bool On)
```

- `Vehicle`: The vehicle.
- `Station`: The id of the station it stands on ([`WeaponStation.Id`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStation/)).
- `Weapon`: Its number among the station's weapons ([`WeaponStation.Weapons`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStation/)).
- `Switch`: The switch.
- `On`: What it is set to.

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

The vehicle.

### Station

```csharp
string Station { get; init; }
```

The id of the station it stands on ([`WeaponStation.Id`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStation/)).

### Weapon

```csharp
int Weapon { get; init; }
```

Its number among the station's weapons ([`WeaponStation.Weapons`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStation/)).

### Switch

```csharp
WeaponSwitch Switch { get; init; }
```

The switch.

### On

```csharp
bool On { get; init; }
```

What it is set to.
