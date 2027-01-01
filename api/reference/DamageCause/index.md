# DamageCause

Enum in `VehicleFramework.Vehicles`

What takes health from a vehicle ([`PendingDamage.Cause`](https://helix-dev0.github.io/meitou-mods/api/reference/PendingDamage/)).

## Values

| Value | Meaning |
|---|---|
| `Other = 0` | Nothing named. |
| `Bash = 1` | A besieger's swing at the body (`VehicleSieges`). |
| `Strike = 2` | The vehicle's share of a besieger's blow over the side on an open seat's rider. |
| `Collateral = 3` | The vehicle's share of an engine hit (a bolt, a blow) on a seated rider. |
| `Crash = 4` | A crash of its body (`VehicleCrashes`). |
| `Burn = 5` | A broken vehicle burning. |
| `Flood = 6` | Water over its wheels or body. |
| `Blast = 7` | Another vehicle's blast (`VehicleBlasts`). |
| `Press = 8` | A walker's foot standing on it (`WalkerLegs`). |
| `Command = 9` | A damage command ([`DamageVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/DamageVehicle/): a mod's, a test's or the console's). |
