# FlightPhase

Enum in `VehicleFramework.Vehicles`

Where an air vehicle is in its flight.

## Values

| Value | Meaning |
|---|---|
| `Parked = 0` | Down, its rotor not lifting. |
| `Spool = 1` | On the ground while its rotor comes up to speed. |
| `Climb = 2` | Rising straight up from where it stood. |
| `Cruise = 3` | On its way to its goal. |
| `Hover = 4` | Staying where it is in the air (also while it looks for a landing spot and moves over it). |
| `Descend = 5` | Coming down onto its landing spot. |
| `Falling = 6` | In the air without lift: broken, or nobody at its controls. |
| `Emergency = 7` | Broken in the air, its pilot still at the controls: coming down where it can stop, as softly as its failing engine lets it. |
| `Adrift = 8` | In the air on its gas with nobody at its controls ([`GasLift`](https://helix-dev0.github.io/meitou-mods/api/reference/GasLift/)): it hangs where it is, or sinks if it is broken. |
