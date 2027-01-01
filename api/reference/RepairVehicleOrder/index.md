# RepairVehicleOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

Repair on a damaged vehicle: each character (the selection when none named) not seated walks to the vehicle and mends it (`VehicleRepairs`).

## Constructor

```csharp
RepairVehicleOrder(IReadOnlyList<CharacterId> Characters, VehicleId Vehicle)
```

## Properties

### Characters

```csharp
IReadOnlyList<CharacterId> Characters { get; init; }
```

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```
