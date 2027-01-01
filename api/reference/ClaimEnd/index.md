# ClaimEnd

Enum in `VehicleFramework.Vehicles`

Why a mod no longer has a vehicle ([`VehicleClaim.Ended`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleClaim/)).

## Values

| Value | Meaning |
|---|---|
| `None = 0` | It still has it. |
| `Released = 1` | The mod gave it up ([`VehicleClaim.Release`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleClaim/)). |
| `Ordered = 2` | The player told the vehicle something else: a move, a stop, to get its driver out, a flight mode, or another mod's order. A mod acting by itself leaves it alone then. |
| `Unable = 3` | It can't go on: broken, out of fuel, without a driver, at anchor, lying on its side, removed. |
| `Lapsed = 4` | The mod used it no more ([`VehicleClaim.LapseSeconds`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleClaim/)). |
