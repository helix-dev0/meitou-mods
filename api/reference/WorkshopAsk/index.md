# WorkshopAsk

Record struct in `VehicleFramework.Vehicles`

A part about to be moved by hand, as a mod's [`VehicleFrameworkMod.WorkshopRule`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleFrameworkMod/) is asked about it: the vehicle (`Definition` its definition's id) and where it stands, the character moving the part, the slot's id, and whether the part comes out of it or goes in.

## Constructor

```csharp
WorkshopAsk(World World, VehicleId Vehicle, string Definition, Vector3 Position, CharacterId Actor, string Slot, bool TakesOut)
```

## Properties

### World

```csharp
World World { get; init; }
```

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Definition

```csharp
string Definition { get; init; }
```

### Position

```csharp
Vector3 Position { get; init; }
```

### Actor

```csharp
CharacterId Actor { get; init; }
```

### Slot

```csharp
string Slot { get; init; }
```

### TakesOut

```csharp
bool TakesOut { get; init; }
```
