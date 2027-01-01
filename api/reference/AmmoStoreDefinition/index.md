# AmmoStoreDefinition

Record in `VehicleFramework.Vehicles`

The room for ammunition a weapon attachment brings to its vehicle ([`ComponentDefinition.AmmoStore`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/); a chassis' own stations', [`VehicleDefinition.AmmoStore`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): `Width` by `Height` cells. A vehicle's ammo store is one grid however many bring room to it ([`VehicleDefinition.AmmoGrid`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): as wide as the widest of them, their heights added.

## Constructor

```csharp
AmmoStoreDefinition(int Width, int Height)
```

- `Width`: Its width (cells).
- `Height`: Its height (cells).

## Properties

### Width

```csharp
int Width { get; init; }
```

Its width (cells).

### Height

```csharp
int Height { get; init; }
```

Its height (cells).

### Default

```csharp
static AmmoStoreDefinition Default { get; }
```

The room of what has weapon stations and says none of its own: 4 by 4 cells.

## Fields

### MostSide

```csharp
const int MostSide = 20
```

The widest and the highest one attachment's room is (cells): a grid that fits on a screen.
