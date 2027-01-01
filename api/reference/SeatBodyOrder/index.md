# SeatBodyOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

A character carrying another (a person or an animal, awake or not) walks to the vehicle and puts it in `SeatIndex`: the first of the characters (the selection when none named) that carries one the seat takes. The carrier stays out.

## Constructor

```csharp
SeatBodyOrder(IReadOnlyList<CharacterId> Characters, VehicleId Vehicle, int SeatIndex)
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
