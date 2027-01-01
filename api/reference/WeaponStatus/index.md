# WeaponStatus

Enum in `VehicleFramework.Vehicles`

Whether a weapon could fire now, else the first thing that keeps it from it ([`WeaponView.Status`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponView/)).

## Values

| Value | Meaning |
|---|---|
| `Ready = 0` |  |
| `Reloading = 1` | It has ammunition and is being loaded, or is not ready for another reason of its own. |
| `Disarmed = 2` |  |
| `NoOperator = 3` |  |
| `OperatorDown = 4` | Somebody sits at its place who can't act (down, or an animal). |
| `NoPower = 5` |  |
| `NoAmmo = 6` |  |
