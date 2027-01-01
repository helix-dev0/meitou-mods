# SpawnVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Puts a vehicle of the registered definition `Definition` at `Position` facing `Yaw`: a ground vehicle on the ground there, a water vehicle on the nearest water deep enough for it ([`VehicleSystem.Spawn`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)); `Driver`, when set, takes the driver's seat at once and `Passengers` the others.

## Constructor

```csharp
SpawnVehicle(string Definition, Vector3 Position, float Yaw)
```

## Properties

### Definition

```csharp
string Definition { get; init; }
```

### Position

```csharp
Vector3 Position { get; init; }
```

### Yaw

```csharp
float Yaw { get; init; }
```

### Driver

```csharp
CharacterId Driver { get; init; }
```

The character put in the driver's seat (none: the vehicle stands empty).

### Passengers

```csharp
IReadOnlyList<CharacterId> Passengers { get; init; }
```

The characters put in the other free seats at once, in order (those beyond the seats stay out).

### Components

```csharp
IReadOnlyDictionary<string, string>? Components { get; init; }
```

The components it is fitted with, component id by slot id ([`VehicleTemplate.Components`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTemplate/)'s slots; null: its slots' stock ones). A slot not named is empty, and what a slot doesn't take, or no registered component, is left out.

### Cargo

```csharp
IReadOnlyDictionary<string, int>? Cargo { get; init; }
```

What is put into its ammo store (ammunition) and its storage (anything else), how many by item record id ([`VehicleTemplate.Cargo`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTemplate/); null: nothing).
