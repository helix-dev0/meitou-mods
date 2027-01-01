# BoardOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

The right click on a vehicle: each character (the selection when none named) walks to it and takes a free seat in the seats' order; the first takes `SeatIndex` when it is free. A character already in the vehicle moves to `SeatIndex` at once.

## Constructor

```csharp
BoardOrder(IReadOnlyList<CharacterId> Characters, VehicleId Vehicle)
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

### SeatIndex

```csharp
int SeatIndex { get; init; }
```

The seat the first character takes (-1: the first free one). Not `Seat`: a command's `Seat` is the player's seat that gave it.
