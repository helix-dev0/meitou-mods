# WeaponView

Record struct in `VehicleFramework.Vehicles`

A weapon of a station as the display gets it: the player's switches, whether it could fire now or what keeps it from it, and its ammunition in shots, all kinds it takes together: in the vehicle's ammo store (shared by every weapon that takes them) and, where its operator's seat has it load by hand ([`SeatDefinition.LoadsWeapons`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatDefinition/)), what its operator carries (-1: it needs none, or its operator loads nothing).

## Constructor

```csharp
WeaponView(bool Armed, bool AtWill, WeaponStatus Status, int Stored, int Carried)
```

## Properties

### Armed

```csharp
bool Armed { get; init; }
```

### AtWill

```csharp
bool AtWill { get; init; }
```

### Status

```csharp
WeaponStatus Status { get; init; }
```

### Stored

```csharp
int Stored { get; init; }
```

### Carried

```csharp
int Carried { get; init; }
```
