# RefuelVehicleOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

Refuel on a vehicle whose tanks lack fuel they take (`VehicleRefuels`): each character (the selection when none named) not seated refuels it, its own tanks first and then its fuel cargo, from what it carries, the vehicle's own storage, another standing vehicle's or a standing vehicle's tanks that give fuel.

## Constructor

```csharp
RefuelVehicleOrder(IReadOnlyList<CharacterId> Characters, VehicleId Vehicle)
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
