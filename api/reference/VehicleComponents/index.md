# VehicleComponents

Static class in `VehicleFramework.Vehicles`

A vehicle's installed components as the game has them: items in an inventory of the vehicle's own, apart from its storage, one section per slot named by the slot's id (a component lies at its section's first cell), opened as a container by its key (`Key`, as [`VehicleInventories`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleInventories/)'). That inventory is what is installed: the simulation fits the vehicle to it (`Sync`), however an item got there. The items' records are made from the definitions (`AddRecords`).

## Fields

### IconsFolder

```csharp
const string IconsFolder = "icons"
```

Where a mod ships its components' icons, in its own folder, and what follows the component's id in a file's name.

### IconExtension

```csharp
const string IconExtension = ".png"
```

Where a mod ships its components' icons, in its own folder, and what follows the component's id in a file's name.

## Methods

### Key

```csharp
static string Key(VehicleId id)
```

The container key of vehicle `id`'s components.

### AddRecords

```csharp
static void AddRecords(ModDataContext data, IEnumerable<ComponentDefinition> components)
```

An ITEM record for each of `components`, from its definition: name, footprint, weight, value, a tank's litres as its charges (`FuelTanks`), its mesh (also on the ground) and its icon: the picture the mod ships as `icons/<component id>.png` in its folder, else one the game draws from the mesh ([`ComponentDefinition.Icon`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)). Called from the mod's own data phase (`IModDataPhase.EditData`: the engine gives one only to the mod's entry type, so the framework cannot do it for its mods), with the definitions the mod registers later ([`VehicleFrameworkMod.AddComponent`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleFrameworkMod/)).

### AddPickerCategories

```csharp
static void AddPickerCategories(ModContext context, IEnumerable<ComponentDefinition> components)
```

Lists each of `components` that names a [`ComponentDefinition.PickerCategory`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/) under it in the debug menu's item picker, the names as the component gives them. Called from the mod's `IMod.Initialize` with its own context.

### In

```csharp
static ItemInstance? In(Inventory components, string slot)
```

The item in `slot` of `components` (null: empty).
