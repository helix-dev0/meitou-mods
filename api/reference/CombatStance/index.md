# CombatStance

Enum in `VehicleFramework.Vehicles`

What the player lets the combat AI do with a vehicle (`CombatStance`, [`SetCombatStance`](https://helix-dev0.github.io/meitou-mods/api/reference/SetCombatStance/)). What the player orders and its gunners' weapons are none of its: both go on under any.

## Values

| Value | Meaning |
|---|---|
| `Auto = 0` | It fights or keeps out of the way, by its own choice (`CombatChoice`). |
| `Evade = 1` | It keeps out of the way however well it is armed. |
| `Off = 2` | It never drives the vehicle: attacked, the vehicle stays as it is. |
