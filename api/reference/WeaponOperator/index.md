# WeaponOperator

Record struct in `VehicleFramework.Vehicles`

Who works a weapon station ([`WeaponStationDefinition.Operator`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStationDefinition/)): the rider of one of its definer's seats, or whoever drives. A weapon always fires in a character's name (its skill, its XP, its crimes): a station nobody works does nothing.

## Properties

### SeatIndex

```csharp
int SeatIndex { get; }
```

The seat, counted among the seats of whatever defines the station (the vehicle's own, or the component's); -1: the driver.

### IsDriver

```csharp
bool IsDriver { get; }
```

## Fields

### Driver

```csharp
static readonly WeaponOperator Driver
```

Whoever drives the vehicle now (`Driver`).

## Methods

### Seat

```csharp
static WeaponOperator Seat(int index)
```

The rider of seat `index` of the station's definer.
