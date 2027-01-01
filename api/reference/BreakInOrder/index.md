# BreakInOrder

Record in `VehicleFramework.Vehicles`, a `SimCommand`

On a server: the first of the characters (the selection when none named) that can walks to another faction's vehicle and breaks into it, which takes it (`VehicleBreakIns`).

## Constructor

```csharp
BreakInOrder(IReadOnlyList<CharacterId> Characters, VehicleId Vehicle)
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
