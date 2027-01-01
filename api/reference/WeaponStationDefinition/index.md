# WeaponStationDefinition

Record in `VehicleFramework.Vehicles`

Something that aims, on a vehicle or on a component ([`VehicleDefinition.Stations`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), [`ComponentDefinition.Weapons`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)): one operator, one target, one aim. With a `Carriage` of its own it carries its weapons rigidly and aims them together (an arm); without, it is a plain mount for one weapon, which stands on its own carriage (a turret's pedestal). The framework finds its operator, its power and its target (`Targeting`), turns it and asks each weapon whether it fires; what a weapon is and does is the weapon's ([`WeaponDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)).

## Constructor

```csharp
WeaponStationDefinition(string Id, Vector3 Position, float Yaw)
```

- `Id`: Its id among its definer's stations: a save names it.
- `Position`: Where it stands, in the definer's space (a component's: its mount's).
- `Yaw`: The way it faces at rest (radians from forward toward +x).

## Properties

### Id

```csharp
string Id { get; init; }
```

Its id among its definer's stations: a save names it.

### Position

```csharp
Vector3 Position { get; init; }
```

Where it stands, in the definer's space (a component's: its mount's).

### Yaw

```csharp
float Yaw { get; init; }
```

The way it faces at rest (radians from forward toward +x).

### Name

```csharp
string Name { get; init; }
```

The name the interface shows (English, translated through [`VehicleDefinition.Translate`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/); empty: its operator's seat's).

### Operator

```csharp
WeaponOperator Operator { get; init; }
```

Who works it.

### Carriage

```csharp
CarriageDefinition? Carriage { get; init; }
```

The carriage its weapons ride (null: a mount for one weapon on that weapon's own carriage).

### Places

```csharp
IReadOnlyList<WeaponPlace> Places { get; init; }
```

Where its weapons go. Without a `Carriage`: one.

### Targeting

```csharp
IWeaponTargeting? Targeting { get; init; }
```

The mod's own choice of target (null: the game's turret's, [`WeaponTargeting.Game`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTargeting/)), asked while one of its weapons fires at will ([`WeaponSwitch.AtWill`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponSwitch/)).

## Methods

### Mount

```csharp
static WeaponStationDefinition Mount(string id, string slot, Vector3 position, float yaw, WeaponOperator operator)
```

A mount at `position` facing `yaw` for the weapon installed in `slot`, worked by `operator`.
