# BoardCrewsOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

Everybody who has a seat of `Vehicles` as a job ([`SeatJobOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatJobOrder/)) goes to it, whether their Jobs switch is on or off; one in another vehicle stays there. The player is told which of the vehicles can't be boarded.

## Constructor

```csharp
BoardCrewsOrder(IReadOnlyList<VehicleId> Vehicles)
```

## Properties

### Vehicles

```csharp
IReadOnlyList<VehicleId> Vehicles { get; init; }
```
