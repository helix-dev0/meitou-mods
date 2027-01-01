# PowerSource

Enum in `VehicleFramework.Vehicles`

Where a vehicle's drive power comes from.

## Values

| Value | Meaning |
|---|---|
| `Engine = 0` | An engine of [`VehiclePower.Watts`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePower/), whoever drives. |
| `Manual = 1` | The driver's own work (a cart, a bicycle): [`VehiclePower.ManualWatts`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePower/) by the driver's strength, times [`VehiclePower.Efficiency`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePower/). |
