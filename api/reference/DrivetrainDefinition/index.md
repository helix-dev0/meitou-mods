# DrivetrainDefinition

Record in `VehicleFramework.Vehicles`

A ground vehicle's drive axles, drawn only: from the centreline (x 0, `Height`, the wheel's z) to each wheel's centre, following the wheel's drop (none to a wheel without a mesh or a track unit of its own); each is `Mesh` stretched between its ends. The shaft and the differentials they start from are the mod's own body meshes.

## Constructor

```csharp
DrivetrainDefinition(string Mesh)
```

- `Mesh`: A rod of radius 1 along z from 0 to 1.

## Properties

### Mesh

```csharp
string Mesh { get; init; }
```

A rod of radius 1 along z from 0 to 1.

### Height

```csharp
float? Height { get; init; }
```

The axles' inner ends' height in the vehicle's space (null: the body box's bottom).

### Radius

```csharp
float Radius { get; init; }
```

The rods' radius (units).
