# VehicleViews

Record in `VehicleFramework.Vehicles`

The vehicles as the snapshot has them (`Extras`, published by [`VehicleSystem`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)).

## Constructor

```csharp
VehicleViews(IReadOnlyList<VehicleSnapshot> All)
```

- `All`: Every vehicle, in the order they came.

## Properties

### All

```csharp
IReadOnlyList<VehicleSnapshot> All { get; init; }
```

Every vehicle, in the order they came.

### Role

```csharp
VehicleRole Role { get; init; }
```

### Cheats

```csharp
IReadOnlySet<VehicleCheat> Cheats { get; init; }
```

The cheats switched on ([`VehicleCheat`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleCheat/)).

### NoticeRead

```csharp
int NoticeRead { get; init; }
```

The number of the last notice the player has read in this game (0: none).

### CharacterSpeeds

```csharp
bool CharacterSpeeds { get; init; }
```

Whether the vehicles go by their drivers' speed modes and not by their own limits ([`SetSpeedControl`](https://helix-dev0.github.io/meitou-mods/api/reference/SetSpeedControl/)).

### ClockSpeed

```csharp
float ClockSpeed { get; init; }
```

The game's speed as the simulation was told it ([`SetClockSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/SetClockSpeed/)).

### Shells

```csharp
IReadOnlyList<ShellView> Shells { get; init; }
```

The shells in flight, and those that burst within the last second (`VehicleShells`).

### Bursts

```csharp
IReadOnlyList<BurstView> Bursts { get; init; }
```
