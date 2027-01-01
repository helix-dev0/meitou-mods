# ComponentDefinition

Record in `VehicleFramework.Vehicles`

A component: a real item of the game (an ITEM record of the id `Id`, made from this definition by [`VehicleComponents.AddRecords`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleComponents/) in its mod's data phase) that is installed into a vehicle's [`SlotDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/) of its `Kind` and footprint: an engine, a set of tyres, a body for a bay. It fits every vehicle that has such a slot. What it does to the vehicle is data where that is common (its weight is added to the mass, an engine's `Watts` to the power, its seats after the vehicle's own) and `Apply` where it is not; what only one chassis knows of it (which wheel meshes these tyres give it) is its slot's ([`SlotDefinition.Fit`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/)).

## Constructor

```csharp
ComponentDefinition(string Id)
```

- `Id`: The item record's string id, with the mod's own prefix: the component is known by it everywhere (a save, a slot's contents).

## Properties

### Id

```csharp
string Id { get; init; }
```

The item record's string id, with the mod's own prefix: the component is known by it everywhere (a save, a slot's contents).

### Name

```csharp
string Name { get; init; }
```

The item's name (English, translated through `Translate`), and its description.

### Description

```csharp
string Description { get; init; }
```

### Kind

```csharp
string Kind { get; init; }
```

What it is: a word of the mod's (`engine`, `tyres`). A slot takes the components of its own kind.

### Width

```csharp
int Width { get; init; }
```

Its footprint in inventory cells, which is also the size of the slot it fits (exactly).

### Height

```csharp
int Height { get; init; }
```

### Weight

```csharp
float Weight { get; init; }
```

Its weight in kilograms: the item's, and what it adds to the vehicle's mass while it is installed.

### Value

```csharp
int Value { get; init; }
```

The item's value (the game's money).

### Mesh

```csharp
string? Mesh { get; init; }
```

Its own mesh: the item's on the ground and in its icon, what a blast throws, and what is drawn at its slot's mount (its origin there) unless `Parts` or the slot say otherwise. Null: nothing shows.

### Parts

```csharp
IReadOnlyList<VehiclePart>? Parts { get; init; }
```

What is drawn on the vehicle in place of `Mesh` (null: that mesh at the mount), in the mount's space.

### Icon

```csharp
ComponentIcon? Icon { get; init; }
```

How the icon's camera looks at the mesh when the game draws the icon (null: [`ComponentIcon`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentIcon/)'s defaults, the mesh's origin in the middle of the picture). A component whose mod ships a picture of it ([`VehicleComponents.AddRecords`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleComponents/)) shows that instead.

### PickerCategory

```csharp
string PickerCategory { get; init; }
```

Where the debug menu's item picker lists the item: a category and a sub-category of the mod's own naming, shown as given (the mod translates them; no category: where the game puts such an item), handed to the game by [`VehicleComponents.AddPickerCategories`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleComponents/).

### PickerSubCategory

```csharp
string PickerSubCategory { get; init; }
```

### Watts

```csharp
float Watts { get; init; }
```

An engine's power at the wheels, in watts (0: no engine). The engines of a vehicle add up.

### Sound

```csharp
EngineSoundDefinition? Sound { get; init; }
```

How the vehicle's engine sounds with it (null: as the vehicle's own). Of several components with a sound, the one with the most `Watts` is heard (the first of equals).

### Gearing

```csharp
Gearing? Gearing { get; init; }
```

The gearing it gives a ground vehicle (a gearbox's; null: none). Of several, the last slot's.

### Generates

```csharp
float Generates { get; init; }
```

The most electricity an engine's generator makes ([`VehiclePower.Generates`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePower/); 0: none). The engines of a vehicle add up.

### Fuel

```csharp
float Fuel { get; init; }
```

The litres of regular fuel it holds (a tank's; 0: none): added to the vehicle's [`VehicleDefinition.FuelCapacity`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/). The fuel lies in its item, as a kit's charges (`FuelTanks`): a tank keeps it out of the vehicle and in another one.

### FuelCargo

```csharp
float FuelCargo { get; init; }
```

The litres of fuel it carries as cargo (a transport tank's; 0: none; not with `Fuel`): added to the vehicle's [`VehicleDefinition.FuelCargoCapacity`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), which its engine never burns. Kept in its item as `Fuel` is.

### FuelShared

```csharp
bool FuelShared { get; init; }
```

Whether any number of workers may pour into and take from the fuel it adds (its `Fuel` or its `FuelCargo`) at once, and each twice as fast, else one at a time: makes that pool of the vehicle shared ([`VehicleDefinition.FuelShared`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), [`VehicleDefinition.FuelCargoShared`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)).

### FuelUsed

```csharp
bool FuelUsed { get; init; }
```

The switches its tank starts with where it is installed ([`FuelTap`](https://helix-dev0.github.io/meitou-mods/api/reference/FuelTap/), `Taps`; the player switches them): whether the engine burns its fuel (on by default; a regular tank's only, off makes it a store that workers move fuel out of), whether workers may take its fuel for other tanks (off by default; on for a tank meant to be drawn from, such as a transport tank), and whether they refuel it (on by default). Only for a tank.

### FuelGives

```csharp
bool FuelGives { get; init; }
```

### FuelTakes

```csharp
bool FuelTakes { get; init; }
```

### Burn

```csharp
float Burn { get; init; }
```

The litres of fuel an engine burns an hour at its full rated power (0: it needs none): added to the vehicle's [`VehicleDefinition.Burn`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), in its hours. An engine's upgrades change it through its `Tune`.

### Weapon

```csharp
WeaponDefinition? Weapon { get; init; }
```

The weapon it is (null: none): installed in a slot a station's place names ([`WeaponPlace.Slot`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponPlace/)), it stands there.

### Weapons

```csharp
IReadOnlyList<WeaponStationDefinition> Weapons { get; init; }
```

The weapon stations it adds, in the mount's space: a mount for a weapon and who works it (one of its own `Seats`, or the driver), an arm that carries weapons.

### AmmoStore

```csharp
AmmoStoreDefinition? AmmoStore { get; init; }
```

The room for ammunition it adds to the vehicle's ammo store ([`VehicleDefinition.AmmoGrid`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)). Null: [`AmmoStoreDefinition.Default`](https://helix-dev0.github.io/meitou-mods/api/reference/AmmoStoreDefinition/) when it has `Weapons`, none without; given to one without stations, it is a rack for ammunition.

### AmmoRoom

```csharp
AmmoStoreDefinition? AmmoRoom { get; }
```

The room it adds to the ammo store as installed (`AmmoStore` with its default; null: none).

### Armour

```csharp
bool Armour { get; init; }
```

Whether it is armour: a vehicle with it installed is [`VehicleDefinition.Armoured`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/). What it adds to the health is its `Apply`'s.

### Seats

```csharp
IReadOnlyList<SeatDefinition> Seats { get; init; }
```

The seats it adds after the vehicle's own, in the mount's space; none is a driver's.

### Inventory

```csharp
InventoryDefinition? Inventory { get; init; }
```

The inventory it gives the vehicle instead of the vehicle's own (null: the vehicle's); of several, the first slot's.

### Apply

```csharp
Func<VehicleDefinition, VehicleDefinition>? Apply { get; init; }
```

What else it changes of any vehicle it is installed in (null: nothing): given the definition with every component's data applied, the slots in their order. It keeps the medium and the seats' count. The top speed is set last ([`TopSpeeds`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/)): where it is worked out of the power, a component changes it through what it is worked out of (the mass, the power, the [`VehicleDefinition.Resistance`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/), a hull's drag).

### DamagedItem

```csharp
string? DamagedItem { get; init; }
```

The ITEM record of the mod's own that the part is in a wreck (null: it is gone with the wreck and can't be taken out): a record of its own, of this component's footprint or smaller, which is no component, so no slot takes it. A vehicle's destruction puts one such item in this one's place in the slot (`Wreck`); the wreck stays fitted as it was.

### StrippedLast

```csharp
bool StrippedLast { get; init; }
```

Whether it is too rare to go early: [`VehicleSystem.Strip`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/) takes it after every other part.

### Slots

```csharp
IReadOnlyList<SlotDefinition> Slots { get; init; }
```

Its own slots (none: it takes nothing): what is fitted to it (an engine's upgrades). Installed in a vehicle's slot, each is a slot of the vehicle too ([`SlotDefinition.Fitted`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/)), shown beside its own and kept in the vehicle's components inventory; what lies there goes out beside the vehicle when this component is taken out, and stays when another that takes it replaces this one. Such a slot is never required and has no stock component; what is fitted there has no slots of its own. A fitting gives the vehicle only what `Tune` makes of this component with it and its own `Apply` (after this one's).

### Tune

```csharp
Func<ComponentDefinition, IReadOnlyList<ComponentDefinition>, ComponentDefinition>? Tune { get; init; }
```

What its fittings make of it (null: their weights are added to its own): given itself and the components in its `Slots`, in their order, the component as the vehicle has it (its weight, power, sound).

### Refuses

```csharp
Func<ComponentDefinition, IReadOnlyList<ComponentDefinition>, string?>? Refuses { get; init; }
```

The mod's rule for its `Slots` on top of each slot's own (null: none): why it does not take the first component beside the others fitted to it (English, translated through `Translate`), or null when it does. Only one of a kind, for one.

### Details

```csharp
IReadOnlyList<ComponentDetail> Details { get; init; }
```

What the item's tooltip tells of it beyond what the framework knows (its power, seats, turrets and storage are shown anyway): rows of a label (English, translated through `Translate`) and a value shown as given ("+20%", "4.2 m").

### Translate

```csharp
Func<string, string>? Translate { get; init; }
```

The mod's translations of its texts (null: shown as written), as [`VehicleDefinition.Translate`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/).

## Fields

### MaxWidth

```csharp
const int MaxWidth = 12
```

The largest footprint (cells): the game's biggest backpack.

### MaxHeight

```csharp
const int MaxHeight = 20
```

The largest footprint (cells): the game's biggest backpack.

## Methods

### Text

```csharp
string Text(string english)
```

`english` in the player's language (`Translate`), else as written.

### Problem

```csharp
string? Problem()
```

What is wrong with it, or null.
