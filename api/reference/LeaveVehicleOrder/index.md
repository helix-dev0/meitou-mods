# LeaveVehicleOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

Exit vehicle: each character (the selection when none named) in a seat gets out beside its vehicle.

## Constructor

```csharp
LeaveVehicleOrder(IReadOnlyList<CharacterId> Characters)
```

## Properties

### Characters

```csharp
IReadOnlyList<CharacterId> Characters { get; init; }
```
