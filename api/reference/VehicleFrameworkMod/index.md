# VehicleFrameworkMod

Class in `VehicleFramework`, a `IMod`

Meitou's vehicle framework, a code mod: the vehicles a vehicle mod registers (`AddVehicle`), their simulation ([`VehicleSystem`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/), after the animation), their display and interface (`VehicleDisplay`) and the dev tools for all of them (`VehicleTools`). A vehicle mod declares it as a dependency and gets it with `context.Dependency<VehicleFrameworkMod>(VehicleFrameworkMod.Id)`.

## Properties

### Definitions

```csharp
IReadOnlyDictionary<string, VehicleDefinition> Definitions { get; }
```

### Components

```csharp
IReadOnlyDictionary<string, ComponentDefinition> Components { get; }
```

### Fuels

```csharp
IReadOnlyDictionary<string, float> Fuels { get; }
```

### SelectedVehicle

```csharp
VehicleId? SelectedVehicle { get; }
```

The vehicle the player selected with a left click (its panel shown), null for none (host thread: a console command, a frame).

### WorkshopRule

```csharp
Func<WorkshopAsk, string?>? WorkshopRule { get; set; }
```

Where a vehicle's components may be changed, for a mod to set (a garage): asked for every part a player puts in or takes out by hand, in multiplayer and single player, after the vehicle's owner, the reach and the vehicle standing still. Null allows it, anything else refuses it with that text, already in the player's language. It runs on the simulation, so it may go only by the world. One that throws refuses the change and is logged once. Unset: anywhere.

## Fields

### Id

```csharp
const string Id = "VehicleFrameworkMP"
```

### GameFuel

```csharp
const string GameFuel = "1514-gamedata.base"
```

The game's own fuel item (its ITEM record "Fuel") and the litres one is worth (decided by the user): registered as fuel from the start, its record left as the game has it.

### GameFuelLitres

```csharp
const float GameFuelLitres = 1
```

## Methods

### AddFuel

```csharp
void AddFuel(string record, float litres)
```

An item that is fuel: one of the ITEM record `record` is worth `litres`, poured into a vehicle's tanks whole by refuelling, once they have room for all of it (the game's own, `GameFuel`, is one already). Called from a mod's `Initialize`. A blank record, litres that are not positive, a record the game's data lacks or one registered already throws (refusing that mod).

### AddListener

```csharp
void AddListener(IVehicleListener listener)
```

Has `listener` told what happens to the vehicles, in every world. Called from a mod's `Initialize`.

### AddBlastEffect

```csharp
void AddBlastEffect(Func<BlastEffect, bool> handler)
```

Registers a display-only hook called for each vehicle blast (primary and secondary) and shell burst. Return `true` to replace the framework's built-in fire, smoke and spark particles for that blast, or `false` to layer alongside them; sound and debris still play either way. A hook that throws is logged and called no more. Called from a mod's `Initialize`.

### MenuVehicle

```csharp
static VehicleId? MenuVehicle(UiMenuTarget target)
```

The vehicle a right-click menu is for (null: something else's), for a mod's own rows in it (`AddMenuVerbs`).

### Initialize

```csharp
void Initialize(ModContext context)
```

The vehicle system, its display and its interface, and the framework's translations.

### AddVehicle

```csharp
void AddVehicle(VehicleDefinition definition)
```

A kind of vehicle: a [`SpawnVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/SpawnVehicle/) naming its id puts one in the world. Called from a vehicle mod's `Initialize`. A definition that cannot be built, or whose id is registered already, throws (refusing that mod).

### AddComponent

```csharp
void AddComponent(ComponentDefinition component)
```

A component vehicles' slots take: an item of its record's id installed in a slot of its kind and size is this component, in any mod's vehicle. Called from a mod's `Initialize`; the mod makes the item's record in its data phase ([`VehicleComponents.AddRecords`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleComponents/)). A slot's stock component need not be added. One that cannot be built, or whose id is registered already, throws (refusing that mod).
