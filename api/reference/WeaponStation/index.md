# WeaponStation

Record in `VehicleFramework.Vehicles`

A station as a vehicle has it ([`VehicleDefinition.Stations`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): its definition in the vehicle's space, its id among the vehicle's stations, its operator's seat among the vehicle's and the weapons that stand on it now.

## Constructor

```csharp
WeaponStation(string Id, WeaponStationDefinition Definition, int Seat, IReadOnlyList<MountedWeapon> Weapons)
```

- `Id`: Its id in the vehicle: its definition's, after its component's slot and a '/' for a component's.
- `Definition`: The station, placed in the vehicle's space.
- `Seat`: Its operator's seat among the vehicle's seats; -1: the driver.
- `Weapons`: The weapons on it, in its places' order (an empty place has none).

## Properties

### Id

```csharp
string Id { get; init; }
```

Its id in the vehicle: its definition's, after its component's slot and a '/' for a component's.

### Definition

```csharp
WeaponStationDefinition Definition { get; init; }
```

The station, placed in the vehicle's space.

### Seat

```csharp
int Seat { get; init; }
```

Its operator's seat among the vehicle's seats; -1: the driver.

### Weapons

```csharp
IReadOnlyList<MountedWeapon> Weapons { get; init; }
```

The weapons on it, in its places' order (an empty place has none).

### Carriage

```csharp
CarriageDefinition? Carriage { get; }
```

The carriage that aims it: its own, else its one weapon's (null: it does not turn, or it is one of the game's turrets).

### Building

```csharp
string? Building { get; }
```

The game's turret it is (a plain mount with such a weapon), else null.

### Draw

```csharp
float Draw { get; }
```

The electricity it asks for while it is worked with every weapon armed.
