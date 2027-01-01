# AnchorPlace

Record in `VehicleFramework.Vehicles`

Where one of a hull's anchors is ([`AnchorGear.Places`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorGear/)): `Hawse` is where its chain leaves the hull, in the vehicle's space (units): the line's point on the body (`Local`), and where the anchor hangs from as it is let go.

## Constructor

```csharp
AnchorPlace(Vector3 Hawse)
```

## Properties

### Hawse

```csharp
Vector3 Hawse { get; init; }
```

### Stowed

```csharp
Vector3? Stowed { get; init; }
```

Where the stowed anchor's shackle is, in the vehicle's space (null: at the hawse). One stowed in a hawse pipe lies back from the hawse along its +y: let go, it first runs out along its -y until its shackle is at the hawse; hauled, it ends going back in.

### StowedRotation

```csharp
Quaternion StowedRotation { get; init; }
```

The stowed anchor's turn: the mesh's axes to the vehicle's.
