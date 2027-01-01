# VehicleTemplate

Record in `VehicleFramework.Vehicles`

A named set of components a vehicle is fitted with all at once ([`VehicleDefinition.Templates`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): the dev tools spawn a vehicle with one (`vehicle-spawn <vehicle>:<template>`) or refit one to it (`vehicle-template`). It is the whole fit: a slot it doesn't name is left empty. Every vehicle also has `Stock` (its slots' stock components) and, with slots, `Bare` (none), which a mod doesn't define.

## Constructor

```csharp
VehicleTemplate(string Name)
```

- `Name`: Its name, unique to the vehicle (case aside): letters, digits, dashes and underscores. The console lists it as written.

## Properties

### Name

```csharp
string Name { get; init; }
```

Its name, unique to the vehicle (case aside): letters, digits, dashes and underscores. The console lists it as written.

### Components

```csharp
IReadOnlyDictionary<string, ComponentDefinition> Components { get; init; }
```

The component in each slot, by slot id: the vehicle's own slots, and the slots of the components it names ([`SlotDefinition.FittedId`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/): an engine's upgrades, a kit's turrets). Each must be one the slot takes beside the rest.

### Cargo

```csharp
IReadOnlyDictionary<string, int> Cargo { get; init; }
```

What a vehicle spawned with it carries, how many by item record id: ammunition in its ammo store (where it has one), anything else in its storage. A refit of a vehicle that exists leaves both alone, and what finds no room is not made.

## Fields

### Bare

```csharp
const string Bare = "bare"
```

The built-in templates' names.

### Stock

```csharp
const string Stock = "stock"
```

The built-in templates' names.
