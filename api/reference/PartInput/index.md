# PartInput

Enum in `VehicleFramework.Vehicles`

What moves a [`VehiclePart`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePart/).

## Values

| Value | Meaning |
|---|---|
| `Steer = 0` | The steering, -1 (full lock left) to 1 (full lock right). |
| `Throttle = 1` | The throttle, 0 to 1. |
| `Brake = 2` | The brake, 0 to 1. |
| `Ramp = 3` | The ramp, 0 (stowed) to 1 (down). |
| `Travel = 4` | The way travelled along the vehicle's length (units, growing ahead and falling astern, without end): what a propeller or a track's wheel turns by. |
| `Engine = 5` | The engine's turning (crank turns, growing without end while it runs, at the speed the engine is heard at): a fan, a flywheel. |
| `Screw = 6` | A hull's screw's shaft (turns, growing ahead and falling astern, without end): screw [`PartMotion.Screw`](https://helix-dev0.github.io/meitou-mods/api/reference/PartMotion/) turning as it works ([`VehicleSnapshot.Screws`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)), at [`PartMotion.Rpm`](https://helix-dev0.github.io/meitou-mods/api/reference/PartMotion/) full ahead and no slower than its idle while in gear; standing with the engine stopped or out of gear, and running up and down rather than at once. |
| `Rudder = 7` | A hull's rudder (radians, a turn about the vehicle's up: positive takes its trailing edge toward -x): the angle it is at ([`VehicleSnapshot.Rudder`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)), an outboard motor's or a long-tail's swing too. |
