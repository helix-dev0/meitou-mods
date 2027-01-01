# VehicleMedium

Enum in `VehicleFramework.Vehicles`

Where a vehicle moves: on the ground, on water or through the air.

## Values

| Value | Meaning |
|---|---|
| `Ground = 0` | On wheels over the ground and the buildings' floors. |
| `Water = 1` | Afloat on its [`VehicleDefinition.Hull`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), never on land. |
| `Air = 2` | Through the air on its [`VehicleDefinition.Flight`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)'s rotor, standing on its wheels when it is down. |
