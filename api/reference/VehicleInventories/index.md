# VehicleInventories

Static class in `VehicleFramework.Vehicles`

A vehicle's own item storage: the grids its definition gives ([`InventoryDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/InventoryDefinition/), one or [`InventoryDefinition.Count`](https://helix-dev0.github.io/meitou-mods/api/reference/InventoryDefinition/); without stacking every item a cell of its own, unless [`InventoryDefinition.StackMult`](https://helix-dev0.github.io/meitou-mods/api/reference/InventoryDefinition/) gives a cell more; only the items of [`InventoryDefinition.Only`](https://helix-dev0.github.io/meitou-mods/api/reference/InventoryDefinition/) where it names any), each opened as a container by its key (`Key`, resolved by `Find` as a ground bag's is: a fixture made for each ask, never registered, its contents one of the vehicle's own inventories), and made again when a component changes them, what no longer fits dropped beside the vehicle.

## Methods

### Key

```csharp
static string Key(VehicleId id)
```

The container key of vehicle `id`'s inventory (its first grid).

### Key

```csharp
static string Key(VehicleId id, int grid)
```

The container key of grid `grid` (from 0) of vehicle `id`'s inventory: the first's is `Key`.
