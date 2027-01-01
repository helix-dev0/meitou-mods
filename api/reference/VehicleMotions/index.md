# VehicleMotions

Record in `VehicleFramework.Vehicles`

The motions, the second snapshot extra a server sends beside the roster ([`VehicleViews`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleViews/)): a changed extra is sent whole, so the roster stays unsent while vehicles only move. The third are the [`VehicleGauges`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleGauges/).

## Constructor

```csharp
VehicleMotions(IReadOnlyList<VehicleMotion> All)
```

## Properties

### All

```csharp
IReadOnlyList<VehicleMotion> All { get; init; }
```

## Methods

### Join

```csharp
IReadOnlyList<VehicleSnapshot> Join(VehicleViews views)
```

The roster's vehicles, in its order, each with its motion; one that is in only one of the two is left out.
