# VehicleTheft

Enum in `VehicleFramework.Vehicles`

What another faction can do with a vehicle of a server's ([`VehicleSnapshot.Theft`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)): nothing is set of one nobody owns.

## Values

| Value | Meaning |
|---|---|
| `None = 0` |  |
| `Unguarded = 1` | Nobody of its faction looks after it and it stands in no outpost that keeps it safe. |
| `Locked = 2` | A stranger must break in before it is theirs. |
| `Stolen = 4` | It is held by another than its owner. |
| `Guarded = 8` | Somebody of its faction is aboard or near. |
| `Safe = 16` | Its faction's players are away and it stands in their outpost. |
| `TheftOff = 32` | The server lets nobody steal: only the owner of a stolen one takes it back. |
