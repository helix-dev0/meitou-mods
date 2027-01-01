# AnchorOrder

Record in `VehicleFramework.Vehicles`, a `SimCommand`

The driver's Drop anchor / Weigh anchor: a hull's anchors are let go (`Drop`) or hauled up, when the rules let them (`VehicleAnchors`); the player is told when they do not. Nothing for a vehicle without anchors.

## Constructor

```csharp
AnchorOrder(VehicleId Vehicle, bool Drop)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Drop

```csharp
bool Drop { get; init; }
```
