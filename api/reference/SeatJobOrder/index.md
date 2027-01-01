# SeatJobOrder

Record in `VehicleFramework.Vehicles`, a `OrderCommand`

A seat given as a job (a seat of the seat picker chosen with Shift held): the first of the characters (the selection when none named) that is the player's holds `SeatIndex` of the vehicle as a job of its list, as any job. With `Each` for the seat every one of them gets a seat of its own (Board chosen with Shift held): the one it has as a job, sits in or walks to, else the next nobody uses or has as a job; those beyond the seats get none.

## Constructor

```csharp
SeatJobOrder(IReadOnlyList<CharacterId> Characters, VehicleId Vehicle, int SeatIndex)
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

## Fields

### Each

```csharp
const int Each = -1
```

`SeatIndex` for a seat to each of the characters.
