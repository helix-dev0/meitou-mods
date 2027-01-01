# AnchorView

Record struct in `VehicleFramework.Vehicles`

One of a hull's anchors as the display draws it ([`AnchorGear`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorGear/)), all in the world (units): its phase; where its shackle is ([`AnchorGear.Mesh`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorGear/)'s origin) and its turn (in or running out of its place: its place's on the hull; out of it: hanging, its shank down, turned about the up as the hull was when it was let go; down: lying on the bed with its shank pointing away from the hull and down into the bed, its crown half its size under it); where the chain leaves the hull ([`AnchorPlace.Hawse`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorPlace/)); the chain paid out (0 in or running out of its place, where none is drawn; falling the straight way from the hawse to the shackle; hauled the line still out; down from the hawse to the anchor and on to the leash's reach, which hangs slack between them while the hull lies within its reach); how taut the chain is (0 slack to 1 holding the hull at its reach; 1 while it is hauled); and how far it is out of its place ([`AnchorPlace.Stowed`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorPlace/): 0 stowed, 1 its shackle at the hawse and beyond).

## Constructor

```csharp
AnchorView(AnchorPhase Phase, Vector3 Position, Quaternion Rotation, Vector3 Hawse, float Chain, float Tension, float Out)
```

## Properties

### Phase

```csharp
AnchorPhase Phase { get; init; }
```

### Position

```csharp
Vector3 Position { get; init; }
```

### Rotation

```csharp
Quaternion Rotation { get; init; }
```

### Hawse

```csharp
Vector3 Hawse { get; init; }
```

### Chain

```csharp
float Chain { get; init; }
```

### Tension

```csharp
float Tension { get; init; }
```

### Out

```csharp
float Out { get; init; }
```
