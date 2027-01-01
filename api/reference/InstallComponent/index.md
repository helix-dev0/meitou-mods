# InstallComponent

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Installs a component into `Slot` of a vehicle: the item leaves `Character`'s inventory (the first of record `Item` there, in its bag too), or the ground (`GroundItem`) when no character is named, for the slot. Refused, with a message, when the slot does not take it now ([`VehicleSystem.Refusal`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)). It asks nobody to walk anywhere: reach is the caller's to check. Taken while paused too, so a save made then keeps it.

## Constructor

```csharp
InstallComponent(VehicleId Vehicle, string Slot)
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

Whose inventory the item comes from (none: from the ground).

### Item

```csharp
string Item { get; init; }
```

The component's id (its item's record), for one from an inventory.

### GroundItem

```csharp
int GroundItem { get; init; }
```

The lying item's id (`World.GroundItems`), for one from the ground.
