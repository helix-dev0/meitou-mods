# RefuelJobOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

The Refuelling job given to each of the player's characters named (the selection when none named; the vehicle menu's Refuel chosen with Shift held): it refuels every standing vehicle in its range that takes fuel (`VehicleRefuels`).

## Constructor

```csharp
RefuelJobOrder(IReadOnlyList<CharacterId> Characters)
```

## Properties

### Characters

```csharp
IReadOnlyList<CharacterId> Characters { get; init; }
```
