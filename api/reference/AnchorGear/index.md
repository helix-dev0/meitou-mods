# AnchorGear

Record in `VehicleFramework.Vehicles`

A hull's anchors ([`WaterHull.Anchors`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/), `VehicleAnchors`), all alike: let go, each runs out of its place to its hawse, falls from there to the bed under it and digs in by half its `Size`, then holds the hull on its chain as a leash of `Leash` round it, measured across the water from its hawse (`Tether`); weighed, it is hauled back up to its hawse and into its place. Its looks are drawn from `Mesh` and `Link` at its `Scale`.

## Properties

### Places

```csharp
IReadOnlyList<AnchorPlace> Places { get; init; }
```

Where each anchor is: one or more, anywhere on the hull (a stern anchor too).

### Mesh

```csharp
string Mesh { get; init; }
```

The anchor's mesh: its origin at its shackle (where the chain bears), its shank along its -y. Empty: none drawn.

### Scale

```csharp
float Scale { get; init; }
```

The scale the anchor and its chain are drawn at.

### Size

```csharp
float Size { get; init; }
```

How far the anchor reaches from its shackle to its crown, at its `Scale` (units): it digs into the bed by half of it.

### Link

```csharp
string? Link { get; init; }
```

One link of the chain's mesh (null: none drawn): its origin in its middle, its length along its z (every other link is drawn turned a quarter about it); and how far apart the links' origins lie along the chain (units at scale 1: drawn at `Scale` times it).

### LinkPitch

```csharp
float LinkPitch { get; init; }
```

### ChainLength

```csharp
float ChainLength { get; init; }
```

How deep its chain reaches from the hawse down to the bed (units): the anchor is not let go over a deeper bed.

### Leash

```csharp
float? Leash { get; init; }
```

How far its hawse goes freely across the water from over the anchor before the chain holds it (units; null: the hull's beam, its body box's width). It does not depend on the depth (decided by the user): a ship keeps its chain at the length that holds it so near.

### SinkSpeed

```csharp
float SinkSpeed { get; init; }
```

How fast a let-go anchor falls at most, in the air and through the water alike (units per second): its chain runs out over the windlass' brake, it does not fall freely.

### HaulSpeed

```csharp
float HaulSpeed { get; init; }
```

How fast it is hauled up when weighed, and runs out of its place to its hawse and back in (units per second).

### LetGoSpread

```csharp
float LetGoSpread { get; init; }
```

The most seconds apart its anchors are let go after the order (each its own random share of it, so several go at random intervals; the first goes at once).
