# HullForm

Record in `VehicleFramework.Vehicles`

The shape of a hull as the water sees it (`HullShape`): by default made over the body box, its keel along the box's bottom and its sheer along its top, narrowed toward the bow and the stern and with its bottom rising to the chines; or a closed mesh of the mod's own. Its displacement need not be the vehicle's: the water is taken as dense as floats the design mass at the hull's [`WaterHull.Draft`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/), so the shape gives the hull its stability, its waterline and how it meets the water, and the draft and the mass how deep it floats.

## Properties

### Deadrise

```csharp
float Deadrise { get; init; }
```

How steeply the bottom rises from the keel to the chines (radians; 0: flat, a barge or a skiff; 0.2 to 0.4 a deep V that enters the waves softly).

### Entrance

```csharp
float Entrance { get; init; }
```

The share of the length from the bow over which the hull narrows to its stem (0: a box's blunt bow, a pontoon's; 0.3 a boat's; 0.5 a fine ship's).

### BowRise

```csharp
float BowRise { get; init; }
```

How far its bottom rises at the stem over the entrance, as a share of the body box's height (a raked bow, a skiff's or a landing craft's: 0.5 and more; a ship's forefoot 0.1): a raked bow is lifted by the water it runs into.

### Transom

```csharp
float Transom { get; init; }
```

The width of its transom as a share of its beam (1: square, a skiff's or a barge's; 0.5 a ship's finer stern).

### Sheer

```csharp
IReadOnlyList<Vector2>? Sheer { get; init; }
```

The height of its deck's edge along its length (null: the body box's top all along): points of the vehicle's space, each its z and its y, in order from the stern, joined by straight lines and held level past the first and the last. What stands over the box's top (a raised forecastle, a bow's flare) is the hull's reserve of buoyancy: give it where the drawn hull has it, or a bow driven into a wave finds nothing to lift it there and goes under.

### Vertices

```csharp
IReadOnlyList<Vector3>? Vertices { get; init; }
```

A closed mesh of the mod's own in the vehicle's space in place of the made one (null: made): its corners and its triangles, three indices each, wound counter-clockwise seen from outside. Keep its triangles no smaller than they need to be (a few hundred for a ship) and no larger than the shortest waves it should feel.

### Triangles

```csharp
IReadOnlyList<int>? Triangles { get; init; }
```
