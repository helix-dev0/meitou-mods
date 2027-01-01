# SlotDefinition

Record in `VehicleFramework.Vehicles`

A place on a vehicle that takes one component: its `Kind` and its size in inventory cells are the whole rule of what fits (the component's must be the same; `Refuses` adds a rule of the mod's own). A vehicle works only with every `Required` slot filled. A new vehicle has each slot's `Stock` component.

## Constructor

```csharp
SlotDefinition(string Id)
```

- `Id`: Its id among the vehicle's slots: a save names it, and it is the name of its section in the vehicle's components inventory.

## Properties

### Id

```csharp
string Id { get; init; }
```

Its id among the vehicle's slots: a save names it, and it is the name of its section in the vehicle's components inventory.

### Name

```csharp
string Name { get; init; }
```

The name the interface shows (English, translated through [`VehicleDefinition.Translate`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/); empty: the id).

### Kind

```csharp
string Kind { get; init; }
```

The kind of component it takes ([`ComponentDefinition.Kind`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)).

### Width

```csharp
int Width { get; init; }
```

Its size in inventory cells: the footprint of the components it takes.

### Height

```csharp
int Height { get; init; }
```

### Smaller

```csharp
IReadOnlyList<(int, int)> Smaller { get; init; }
```

The smaller footprints it also takes (none: only its own), each within its size: a bigger slot that takes the smaller kits of its kind too.

### Required

```csharp
bool Required { get; init; }
```

Whether the vehicle is inoperable without a component here ([`VehicleDefinition.Operable`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)).

### Stock

```csharp
ComponentDefinition? Stock { get; init; }
```

The component a new vehicle has here (null: the slot starts empty).

### Mount

```csharp
Vector3 Mount { get; init; }
```

Where its component sits in the vehicle's space and how it is turned there: its mesh's origin, the origin of its seats and parts, and where a blast throws it from.

### Rotation

```csharp
Quaternion Rotation { get; init; }
```

### Draws

```csharp
bool Draws { get; init; }
```

Whether the component's mesh is drawn at the mount (false: `Fit` shows it its own way: as the wheels, as a turning rotor).

### Point

```csharp
Vector2? Point { get; init; }
```

The slot's install point: where its part is on the vehicle's picture ([`VehicleDefinition.Picture`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)), 0 to 1 across from the picture's left and down from its top ([`VehicleDefinition.OnPicture`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) gives it for a point of the vehicle). The vehicle window centres the slot's box on it unless `Box` says where the box stands. Null with no `Box`: the box is set out in a row under the picture.

### Box

```csharp
Vector2? Box { get; init; }
```

Where the middle of the slot's box stands in the vehicle window, measured as `Point` is, so it may lie beside the picture (under 0 or over 1); null: on the install point. A box that does not cover its install point gets a leader line from it. The window moves a box only to keep the boxes apart and inside it: a box is 48 layout pixels high and at least 140 wide (wider for a long slot name), and they stay 6 apart.

### Refuses

```csharp
Func<ComponentDefinition, string?>? Refuses { get; init; }
```

The mod's own rule on top of kind and size (null: none): why this slot does not take the component (English, shown through the vehicle's translations), or null when it does.

### Adapt

```csharp
Func<ComponentDefinition, ComponentDefinition>? Adapt { get; init; }
```

The component as this vehicle has it (null: as it is): a shared component knows nothing of the vehicles it fits, so the slot gives it what it looks like here ([`ComponentDefinition.Parts`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)) and where its seats are, each with its name and its weapons' stations ([`ComponentDefinition.Seats`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), [`ComponentDefinition.Weapons`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)). The vehicle is made with what this returns; the component itself stays what is installed.

### AdaptBeside

```csharp
Func<ComponentDefinition, IReadOnlyDictionary<string, ComponentDefinition>, ComponentDefinition>? AdaptBeside { get; init; }
```

The component as this vehicle has it beside the rest of what is installed (null: as `Adapt` leaves it), given those by slot id as installed: for a part whose shape here depends on another's (an arm held out as far as the legs fitted ask). After `Adapt`, with the same reach.

### Fit

```csharp
Func<VehicleDefinition, ComponentDefinition, VehicleDefinition>? Fit { get; init; }
```

What a component here changes of this vehicle only (null: nothing), after the component's own [`ComponentDefinition.Apply`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/): the wheel meshes a set of tyres gives this chassis, the box its rotor sweeps.

### Empty

```csharp
Func<VehicleDefinition, VehicleDefinition>? Empty { get; init; }
```

What the vehicle is like while the slot is empty (null: as the mod defined it): `NoWheels` for the tyres' and the suspension's.

### Host

```csharp
string? Host { get; init; }
```

The vehicle's slot whose component brings this one ([`ComponentDefinition.Slots`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), `Fitted`); null: one of the vehicle's own.

## Methods

### FittedId

```csharp
static string FittedId(string host, string slot)
```

The id in the vehicle of `slot` of the component in its slot `host`.

### Fitted

```csharp
SlotDefinition Fitted(SlotDefinition slot)
```

`slot`, one of the own slots of the component installed here, as a slot of the vehicle: its id `FittedId`, at this slot's mount, its box laid out beside this one's (no place of its own on the picture), not drawn.

### NoWheels

```csharp
static VehicleDefinition NoWheels(VehicleDefinition d)
```

For `Empty`: the vehicle without its wheels (nor what needs them: a drivetrain, a balance, skid steering). It rests on its body.

### Fits

```csharp
bool Fits(ComponentDefinition component)
```

Whether `component` is of this slot's kind and of its size or one of its `Smaller` ones.

### Takes

```csharp
bool Takes(ComponentDefinition component)
```

Whether the slot takes `component`: it fits, and the mod's own rule (`Refuses`) lets it.
