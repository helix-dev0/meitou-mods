# BodyBox

Record in `VehicleFramework.Vehicles`

A solid box of the body besides its main one ([`VehicleDefinition.Size`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): a cabin, a bulkhead. Its centre and full size in the vehicle's space (units).

## Constructor

```csharp
BodyBox(Vector3 Centre, Vector3 Size)
```

## Properties

### Centre

```csharp
Vector3 Centre { get; init; }
```

### Size

```csharp
Vector3 Size { get; init; }
```

### Carries

```csharp
bool Carries { get; init; }
```

Whether fallen characters' bodies meet it: false for a box that is no solid thing to lie on, as the square round a rotor's blades (a thrown rider landed on it and froze there, in the air beside the wreck).
