# RecoverVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Recover on a flipped vehicle without a deck: it is put down upright on the nearest level spot round it. With `At` any vehicle is moved there instead, flipped or not, deck or not (a mod's recovery of a stuck or lost vehicle).

## Constructor

```csharp
RecoverVehicle(VehicleId Vehicle)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### At

```csharp
Vector3? At { get; init; }
```

Where it is put (X, Z; null: round where it lies, flipped vehicles only): a ground vehicle on the nearest level spot round it, a water vehicle on the nearest water deep enough for it.
