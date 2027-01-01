# VehiclePart

Record in `VehicleFramework.Vehicles`

A mesh drawn with the vehicle's body (the chassis, a seat): its file, placed in the vehicle's space at `Offset` (its own origin there) turned by `Rotation`.

## Constructor

```csharp
VehiclePart(string Mesh)
```

## Properties

### Mesh

```csharp
string Mesh { get; init; }
```

### Offset

```csharp
Vector3 Offset { get; init; }
```

Where the mesh's origin sits in the vehicle's space (units; x right, y up, z forward).

### Rotation

```csharp
Quaternion Rotation { get; init; }
```

The mesh's turn in the vehicle's space.

### Scale

```csharp
float Scale { get; init; }
```

The mesh's size factor.

### Motion

```csharp
PartMotion? Motion { get; init; }
```

How the part moves with the vehicle (null: fixed to the body): a steering wheel, a tiller, a propeller, a pedal.
