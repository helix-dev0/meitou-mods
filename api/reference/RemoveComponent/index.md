# RemoveComponent

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Takes the component out of `Slot` of a vehicle: into `Character`'s inventory when it has room, else (or with no character named) onto the ground beside the vehicle. Not from a wreck or a vehicle under way. Taken while paused too.

## Constructor

```csharp
RemoveComponent(VehicleId Vehicle, string Slot)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Slot

```csharp
string Slot { get; init; }
```

### Character

```csharp
CharacterId Character { get; init; }
```

Who gets the item (none: it is laid beside the vehicle).
