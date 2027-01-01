# VehicleAmmo

Static class in `VehicleFramework.Vehicles`

A vehicle's ammo store (`AmmoStore`, its size [`VehicleDefinition.AmmoGrid`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): one grid its weapons take their ammunition from, after what an operator who loads by hand carries (`Use`). It holds ammunition only (`Kinds`): what else gets in is put out beside the vehicle (`Sync`), as a storage's [`InventoryDefinition.Only`](https://helix-dev0.github.io/meitou-mods/api/reference/InventoryDefinition/) is kept. Opened as a container by its key (`Key`), as the storage's grids are; made again when the components change it, what no longer fits dropped beside the vehicle.

## Methods

### Key

```csharp
static string Key(VehicleId id)
```

The container key of vehicle `id`'s ammo store.

### Next

```csharp
static ItemInstance? Next(Inventory store, IReadOnlyList<string> kinds)
```

The item of `kinds` the next shot is taken from: a started one first (part of its charges used: a can that is open is emptied before another is opened), the earliest kind in the list and the one with the fewest charges left among them; else the first item of the earliest kind the store holds. Null: none.
