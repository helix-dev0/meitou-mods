# InventoryDefinition

Record in `VehicleFramework.Vehicles`

A vehicle's own item storage: a grid of `Width` by `Height` cells, or `Count` such grids, each opened on its own; without `Stacks` every item takes a cell of its own.

## Constructor

```csharp
InventoryDefinition(int Width, int Height)
```

- `Width`: The grid's width (cells).
- `Height`: The grid's height (cells).

## Properties

### Width

```csharp
int Width { get; init; }
```

The grid's width (cells).

### Height

```csharp
int Height { get; init; }
```

The grid's height (cells).

### Stacks

```csharp
bool Stacks { get; init; }
```

Whether items stack in it as in a storage box (false: one item a cell).

### Count

```csharp
int Count { get; init; }
```

How many separate grids of `Width` by `Height` it has (1 to `MostGrids`): a big storage split into grids that each fit on a screen. Each is its own container ([`VehicleInventories.Key`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleInventories/)).

### Only

```csharp
IReadOnlyList<string>? Only { get; init; }
```

The only items it takes, by record id (null or empty: any item): a tank of fuel cans, a rack for one kind of goods. The framework puts nothing else into it (a refit, a save loaded), and anything else the player drags in is put out beside the vehicle at once (`Sync`): the engine asks a mod nothing about its container's main grid, so the drop can't be refused.

### StackMult

```csharp
float StackMult { get; init; }
```

How much more a cell holds (1 or more): an item's own stack times it where `Stacks`, else exactly this many of any item (rounded down). The engine's storage bonus (`StackBonusMult`).

## Fields

### MostGrids

```csharp
const int MostGrids = 8
```

The most grids one storage has.

## Methods

### Takes

```csharp
bool Takes(string record)
```

Whether it takes `record`'s items (`Only`).
