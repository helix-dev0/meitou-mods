# VehicleDeckNav

Static class in `VehicleFramework.Vehicles`

A parked deck in the navmesh: a vehicle with a deck and ramps, one of them fully lowered, is a building anyone walks onto, its shape the boxes of `Shape`: the body box, its levels' slabs and the lowered ramps' plates walkable; the fence round the deck (but for those ramps' gaps), the levels' rails and the plates' sides, the other body boxes, the wheels and a skirt from the body down into the ground (nobody walks under it) obstacles.

## Methods

### Key

```csharp
static string Key(VehicleId vehicle)
```

### Open

```csharp
static bool Open(VehicleSnapshot v)
```

Whether `v` is parked with its deck open: it has a deck and a ramp, and a ramp is fully lowered and staying down. Not a wreck while it moves (thrown by its blast, sinking) or with its deck under the water.

### Shape

```csharp
static NavRuntimeShape? Shape(VehicleSnapshot v)
```

The navmesh shape of `v`'s open deck where it stands now, or null when the deck is not open (`Open`): the deck's gaps closed but for the ramps fully down, whose plates are walkable.
