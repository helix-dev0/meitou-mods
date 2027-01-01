# EngineerJobOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

The game's Engineer job given to each of the player's characters named (the selection when none named), as Shift with a build or a repair order gives it (the vehicle menu's Repair chosen with Shift held): the job repairs vehicles too (`VehicleRepairs`).

## Constructor

```csharp
EngineerJobOrder(IReadOnlyList<CharacterId> Characters)
```

## Properties

### Characters

```csharp
IReadOnlyList<CharacterId> Characters { get; init; }
```
