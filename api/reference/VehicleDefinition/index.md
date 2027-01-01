# VehicleDefinition

Record in `VehicleFramework.Vehicles`

A kind of vehicle a mod defines: its body, wheels, seats and power. The vehicle's space has x to the right, y up and z forward, its origin at the body box's middle.

## Constructor

```csharp
VehicleDefinition(string Id)
```

## Properties

### Id

```csharp
string Id { get; init; }
```

### Name

```csharp
string Name { get; init; }
```

The name the interface shows.

### Medium

```csharp
VehicleMedium Medium { get; init; }
```

What it moves on: ground, water or air.

### Size

```csharp
Vector3 Size { get; init; }
```

The body's collision box: its full width, height and length (units).

### MassSize

```csharp
Vector3? MassSize { get; init; }
```

The box its mass is spread over, for how hard it is to turn, pitch and roll (its full width, height and length; null: `Size`). A vehicle much wider than its main box (a motorcycle with a sidecar) gives its whole width here: taken for as narrow as that box, its tyres' hold threw it from side to side.

### Mass

```csharp
float Mass { get; init; }
```

The empty vehicle's mass in kilograms: as the mod gives it, the chassis alone; as a vehicle has it (`WithInstalled`), with the weight of every installed component. Its riders, deck passengers and inventory are its load on top.

### DesignLoad

```csharp
float DesignLoad { get; init; }
```

The load in kilograms the springs, brakes and buoyancy are set for on top of `Mass`: at it the vehicle rides at its wheels' [`WheelDefinition.Rest`](https://helix-dev0.github.io/meitou-mods/api/reference/WheelDefinition/), or floats at its hull's draft; more sags it, less lifts it. A rotor craft whose engine doesn't lift it with this and full tanks is `Powerless`.

### DesignMass

```csharp
float DesignMass { get; }
```

The mass it is laden with by design, what the springs, brakes, buoyancy and the top speed are set for: `Mass`, `DesignLoad` and its tanks full (`FuelMass`).

### FuelCapacity

```csharp
float FuelCapacity { get; init; }
```

The litres of fuel its tanks hold: as the mod gives it, the chassis' own; as a vehicle has it (`WithInstalled`), with every installed component's [`ComponentDefinition.Fuel`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/).

### Burn

```csharp
float Burn { get; init; }
```

The litres of fuel its engine burns an hour at its full rated power (0: it needs no fuel): as the mod gives it, the chassis' own; as a vehicle has it, with every installed component's [`ComponentDefinition.Burn`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/). The hour is the one the speeds shown go by, 3600 seconds of game time (never the game clock's, 33 times shorter), so a real engine's litres an hour make a real consumption on the way. At idle it burns `IdleShare` of that, at full load all of it, between them by the power it uses.

### FuelUse

```csharp
float FuelUse { get; init; }
```

The chassis' own multiplier on what its engine burns (1: as the engine's figure).

### Fuelled

```csharp
bool Fuelled { get; }
```

Whether it needs fuel: an engine's that burns some. Without fuel its engine does not run (`Dry`).

### FuelMass

```csharp
float FuelMass { get; }
```

The mass of its tanks' fuel when they are full (kg).

### FuelCargoCapacity

```csharp
float FuelCargoCapacity { get; init; }
```

The litres of fuel it carries as cargo (transport tanks): as the mod gives it, the chassis' own; as a vehicle has it, with every installed component's [`ComponentDefinition.FuelCargo`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/). Its engine never burns it, workers refuel it and draw from it as its tanks' switches say (`FuelTanks`), and its weight is load, not part of the `DesignMass`.

### FuelShared

```csharp
bool FuelShared { get; init; }
```

Whether any number of workers may pour into and take from its tanks and its fuel cargo at once, and each twice as fast (`Pace`), else one at a time (one per built-in tank): as the mod gives it, the chassis' own; as a vehicle has it, also true where any installed component that adds to that pool is [`ComponentDefinition.FuelShared`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/).

### FuelCargoShared

```csharp
bool FuelCargoShared { get; init; }
```

### FuelSlots

```csharp
IReadOnlyList<FuelSlot> FuelSlots { get; init; }
```

The slots whose installed component is a tank, with what it holds and the switches it starts with (as a vehicle has it, `WithInstalled`; none as the mod gives it): the tanks the player sets the switches of (`Taps`). The chassis' own tank is no slot's and has no item: refuelled, never drawn from, burnt last (`FuelTanks`).

### BuiltInTanks

```csharp
IReadOnlyList<BuiltInTank> BuiltInTanks { get; init; }
```

The tanks the chassis' own regular fuel lies in, named and placed (none: one tank, unnamed): their litres add up to its own `FuelCapacity`. Each is a tank of its own, with its litres and its switches (`BuiltIn`, `BuiltInTaps`: used, taking, not giving to start with), shown on the window's Fuel tab as a fuel slot's tank is; the ones worked together (burnt, filled or drawn from) share the litres by what each holds or has room for, so tanks equally full stay so (`FuelTanks`). Their pool takes one worker per tank at once unless it is shared (`FuelShared`).

### CentreOfMass

```csharp
Vector3 CentreOfMass { get; init; }
```

The centre of mass in the vehicle's space (lower is steadier).

### Parts

```csharp
IReadOnlyList<VehiclePart> Parts { get; init; }
```

The meshes drawn with the body.

### Wheels

```csharp
IReadOnlyList<WheelDefinition> Wheels { get; init; }
```

The wheels (a ground vehicle needs at least three, one with a `Balance` two).

### Drivetrain

```csharp
DrivetrainDefinition? Drivetrain { get; init; }
```

The drive axles drawn from the centreline to the wheels (null: none).

### Seats

```csharp
IReadOnlyList<SeatDefinition> Seats { get; init; }
```

The seats, in the order they are taken; exactly one is the driver's.

### Weapons

```csharp
IReadOnlyList<WeaponStationDefinition> Weapons { get; init; }
```

Its own weapon stations (its components add theirs, [`ComponentDefinition.Weapons`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)): each a mount for a weapon or an arm that carries some, worked by one of its seats' riders or its driver. As it has them now: `Stations`.

### AmmoStore

```csharp
AmmoStoreDefinition? AmmoStore { get; init; }
```

The room for ammunition of its own (null: [`AmmoStoreDefinition.Default`](https://helix-dev0.github.io/meitou-mods/api/reference/AmmoStoreDefinition/) when it has `Weapons` of its own, none without). With its components' ([`ComponentDefinition.AmmoStore`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)): `AmmoGrid`.

### AmmoGrid

```csharp
AmmoStoreDefinition? AmmoGrid { get; }
```

Its ammo store as fitted (null: none): one grid of its own room and that of every installed component that brings some, as wide as the widest and their heights added ([`AmmoStoreDefinition.Join`](https://helix-dev0.github.io/meitou-mods/api/reference/AmmoStoreDefinition/)). Its weapons take their ammunition from it alone, and it takes nothing but ammunition.

### Power

```csharp
VehiclePower Power { get; init; }
```

The drive power. An engine's watts here are the chassis' own (0 for one whose engines are components: theirs are added).

### MaxSteer

```csharp
float MaxSteer { get; init; }
```

The steering wheels' largest turn (radians).

### Skid

```csharp
SkidSteering? Skid { get; init; }
```

Steering by the sides' drive (null: by the wheels that steer). Its driver turns on the spot instead of backing and looping.

### Balance

```csharp
BalanceDefinition? Balance { get; init; }
```

Kept upright by its rider on wheels in one line (null: it stands on its wheels by itself). Such a vehicle needs only two wheels.

### Walker

```csharp
WalkerDefinition? Walker { get; init; }
```

Walks on legs instead of rolling on wheels (null: a vehicle on wheels or none). A walker has no wheels; its feet's grip and what walking costs are its `Ground` (null: `Feet`), and it turns on the spot as a skid-steered vehicle does.

### Hover

```csharp
HoverDefinition? Hover { get; init; }
```

Floats on its wheels, which are then lift pads, instead of rolling on them (null: it rolls). A ground vehicle with an engine, on at least three pads; a pad that steers says how hard the body turns.

### Draught

```csharp
DraughtDefinition? Draught { get; init; }
```

Drawn by animals in its walking seats (null: it is not): a ground vehicle moved by muscle ([`PowerSource.Manual`](https://helix-dev0.github.io/meitou-mods/api/reference/PowerSource/)) whose driver sits on it. Those seats take only the animals these shafts fit, and only they give it power.

### TopSpeed

```csharp
float TopSpeed { get; init; }
```

What it makes in ideal conditions (units per second; 10 units a metre): flat hard ground, still air or calm water, its design mass, full power. A figure, no limit: nothing in the physics holds a vehicle to it but a puller's pace (muscle power), where it is that pace. As a vehicle has it, it is worked out of its power where [`TopSpeeds`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/) says so; a wheeled vehicle or a rotor craft given one and no `Resistance` gets the resistance its power makes it at ([`TopSpeeds.Resolved`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/)).

### BackShare

```csharp
float? BackShare { get; init; }
```

How fast the drive takes a ground vehicle backwards at most, as a share of its `TopSpeed` (over 0, at most 1: as fast as ahead). Null: a quarter, as a car's reverse gear, and no less than 3 m/s; 3 m/s for one that balances (`Balance`), walked back by its rider. A walker has its own ([`WalkerDefinition.BackShare`](https://helix-dev0.github.io/meitou-mods/api/reference/WalkerDefinition/)), and a hull's follows from its screw ([`WaterHull.Astern`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/)). What it comes to: [`TopSpeeds.Astern`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/).

### Braking

```csharp
float Braking { get; init; }
```

The brakes' deceleration on firm ground (units per second squared, 0.8 g; the tyres' grip may hold less, as a car's brakes lock its wheels). A water vehicle's: the least its brake slows it (its engine stopped, nobody paddling); a screw turning astern brakes it harder by its power ([`WaterHull.Astern`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/)).

### Drag

```csharp
float Drag { get; init; }
```

The air's drag: the force at a speed is this times its square (kg per unit; about 16.7 times it is the drag area in m²). On wheels and under a rotor what resists the way is the larger of this and `Resistance`, so more than that lowers the top speed.

### Ground

```csharp
GroundResponse? Ground { get; init; }
```

How the ground types slow and hold this vehicle (null: [`GroundResponse.Default`](https://helix-dev0.github.io/meitou-mods/api/reference/GroundResponse/)).

### Hull

```csharp
WaterHull? Hull { get; init; }
```

A water vehicle's hull (null: the defaults; a ground vehicle has none).

### Flight

```csharp
FlightDefinition? Flight { get; init; }
```

An air vehicle's rotor and how it flies (the others have none).

### Impacts

```csharp
CharacterImpacts? Impacts { get; init; }
```

How the body meets characters (null: it passes through them, as a cart or a bicycle may).

### Health

```csharp
float Health { get; init; }
```

The damage the vehicle takes before it breaks (a blow at a gate does 20 to 60).

### Armoured

```csharp
bool Armoured { get; init; }
```

Whether the body is armoured: built so, or as a vehicle has it, with a component that is armour installed ([`ComponentDefinition.Armour`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)). The combat AI drives an armoured ground vehicle into its enemies (`CombatChoice`).

### Boxes

```csharp
IReadOnlyList<BodyBox> Boxes { get; init; }
```

The body's other solid boxes (a cabin), besides the main one.

### Mounts

```csharp
IReadOnlyList<VehicleMount> Mounts { get; init; }
```

The snap nodes on its deck (none without a deck).

### Lights

```csharp
IReadOnlyList<VehicleLight> Lights { get; init; }
```

Its fixed lamps (none: it has no lights and no lights row).

### NavigationLights

```csharp
IReadOnlyList<NavigationLight> NavigationLights { get; init; }
```

Its navigation lights (none: it has none), apart from its lamps: lit at night while anybody is aboard, whatever its lights row says.

### Crashes

```csharp
CrashDefinition Crashes { get; init; }
```

How it takes its own crashes.

### Blast

```csharp
BlastDefinition? Blast { get; init; }
```

How it blows up when it is destroyed; null: as `Explosion` has it.

### BreakVoice

```csharp
Func<int, IOneShot>? BreakVoice { get; init; }
```

The mod's own sound of the vehicle breaking down instead of the synthesizer's (null: the synthesizer), made for the sample rate it is given; silence once it is over.

### Translate

```csharp
Func<string, string>? Translate { get; init; }
```

The mod's translations of this vehicle's texts (null: shown as written): its name and its seats' and slots' names are written in English and looked up here, as the mod's `ModContext.Tr` does from its catalogs.

### BreaksUnder

```csharp
float? BreaksUnder { get; init; }
```

The share of its health left under which it is broken (null: 0.3, an air vehicle's 0.5, so that one broken in the air has health left for its landing).

### BrokenAt

```csharp
float BrokenAt { get; }
```

The share of its health in damage from which it is broken.

### Explosion

```csharp
BlastDefinition? Explosion { get; }
```

Its blast: its own, else the default one for a vehicle with an engine; null for one without (nothing to blow up: it neither burns down while broken nor explodes).

### Inventory

```csharp
InventoryDefinition? Inventory { get; init; }
```

Its own item storage (null: none).

### PackedItem

```csharp
string? PackedItem { get; init; }
```

The ITEM record the vehicle can be packed into (null: it can't be picked up). Its menu then has Pick up, which puts one such item in the inventory of the character and takes the vehicle out of the world, when it is undamaged, empty and with nobody at it (`VehiclePacking`). Placing the vehicle from the item is the mod's: spawn it and, on a server, give it its clan with [`VehicleSystem.SetOwner`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/). What differs between two of one definition (installed components) does not stay with the item.

### WreckItem

```csharp
string? WreckItem { get; init; }
```

The ITEM record a wreck of it is picked up as (null: it can't be), `WreckCount` of them: its menu's Pick up, once nothing is left to take out of it ([`ComponentDefinition.DamagedItem`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)); on a server, one that is not stolen, by the clan that owns it or, owned by nobody, by anybody.

### WreckCount

```csharp
int WreckCount { get; init; }
```

### BreakInSeconds

```csharp
float? BreakInSeconds { get; init; }
```

On a server the seconds one of skill 50 takes to break into it before it is theirs (`VehicleBreakIns`); null: 30 with an engine, none without.

### EngineSound

```csharp
EngineSoundDefinition? EngineSound { get; init; }
```

How its engine sounds (null: it makes no engine sound, a pedalled or paddled one).

### Horn

```csharp
HornDefinition? Horn { get; init; }
```

How its driver's horn sounds (null: silent, those in its way still step aside).

### Exhausts

```csharp
IReadOnlyList<ExhaustPipe> Exhausts { get; init; }
```

Its exhaust outlets (none: no smoke), smoking while its engine runs.

### Smoke

```csharp
ExhaustSmoke? Smoke { get; init; }
```

How its exhaust smokes (null: as its engine sound's kind, [`ExhaustSmoke.For`](https://helix-dev0.github.io/meitou-mods/api/reference/ExhaustSmoke/)).

### WreckFire

```csharp
Vector3? WreckFire { get; init; }
```

The top of its engine, where a small fire burns and mild smoke rises while it is broken (its space; null: no engine, nothing burns).

### WreckFireSize

```csharp
float WreckFireSize { get; init; }
```

How wide what burns there is (units): the engine, or the hood over it. The fire is made a tenth wider than it and the smoke grows with it.

### Slots

```csharp
IReadOnlyList<SlotDefinition> Slots { get; init; }
```

Its slots, each for one component (none: the vehicle is whole as it is, a hand cart). The cabin and the body are the vehicle's own, never components.

### Templates

```csharp
IReadOnlyList<VehicleTemplate> Templates { get; init; }
```

The mod's named fits of its slots (none: only the built-in ones, `TemplateNames`): what the dev tools spawn a vehicle with or refit it to. Their names may not be the built-in ones.

### Picture

```csharp
string? Picture { get; init; }
```

The picture its slots are laid out on in the vehicle window ([`SlotDefinition.Point`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/)): a PNG file's full path (one in the mod's folder), the vehicle seen from above with its nose up and its right side on the right, on a transparent background, drawn light on the window's panel (null: none, the slots are shown in rows).

### PictureSize

```csharp
float PictureSize { get; init; }
```

The picture's long side in the vehicle window, in layout pixels, within the doll's room of 660 x 500 (0: as large as leaves room for a column of boxes either side). The slots' boxes keep their size ([`SlotDefinition.Box`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/)), so a larger picture gives them more room on it.

### Resistance

```csharp
float Resistance { get; init; }
```

What holds a wheeled vehicle or a rotor craft back at speed besides rolling or hovering, as `Drag` is given (kg per unit: the force at a speed is this times its square): all of it (the air, its drivetrain, a rotor's own drag). Its physics meets the larger of this and `Drag` ([`TopSpeeds.Along`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/)) and its top speed is worked out of the installed power against the same. 0: the one at which its power makes the `TopSpeed` given.

### Gearing

```csharp
Gearing? Gearing { get; init; }
```

A ground vehicle's gearing (null: none, the drive as [`Gearing`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/)'s defaults without a cap): set by an installed component's [`Gearing`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/).

### LeastClimb

```csharp
float LeastClimb { get; init; }
```

The slope (degrees) a ground vehicle's pull from rest must take on dirt with its `DesignMass` for it to move at all (0: none): its power over its gearing's [`Gearing.PullSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/) against the slope's share of its weight and its rolling. With less it does not move as fitted (`Powerless`), however slowly it would crawl on the flat. The ground's grip is not counted: that is the ground's, the same for any engine.

### Installed

```csharp
IReadOnlyDictionary<string, ComponentDefinition> Installed { get; init; }
```

The component in each slot this definition was made with, by slot id (`WithInstalled`; empty: none, or the definition as the mod gave it).

### Missing

```csharp
IReadOnlyList<SlotDefinition> Missing { get; init; }
```

The required slots that are empty (`WithInstalled`).

### Operable

```csharp
bool Operable { get; }
```

Whether it works: no required slot is empty. One that does not is still a vehicle (its seats and its storage are used, it is struck and repaired), but it takes no drive: its engine does not start and it goes nowhere.

### Powerless

```csharp
bool Powerless { get; }
```

Whether its engine makes no way with what is fitted: it works (`Operable`) but its top speed is none ([`TopSpeeds.Of`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/): what the components take leaves no power, or a rotor that does not lift what is fitted with the `DesignMass`). Its engine runs, and it takes no move order.

### ComponentParts

```csharp
IReadOnlyList<VehiclePart> ComponentParts { get; init; }
```

The installed components' parts among `Parts`: gone from a wreck.

### Stations

```csharp
IReadOnlyList<WeaponStation> Stations { get; init; }
```

Its weapon stations as it has them now (`WithInstalled`): its own (`Weapons`) and its components', each with the weapons that stand on it.

### Debris

```csharp
IReadOnlyList<VehiclePart> Debris { get; init; }
```

What a blast throws of the installed components: `ComponentParts`, and the own mesh of each one that is not drawn at its mount, from there.

### Fittings

```csharp
IReadOnlyList<SlotDefinition> Fittings { get; init; }
```

The slots of the installed components ([`ComponentDefinition.Slots`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), as [`SlotDefinition.Fitted`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/)), after the vehicle's own in their order (`WithInstalled`).

### AllSlots

```csharp
IReadOnlyList<SlotDefinition> AllSlots { get; }
```

Every slot the vehicle has now: its own, then those of its installed components (`Fittings`).

### Stocked

```csharp
VehicleDefinition Stocked { get; }
```

The definition with each slot's stock component: a new vehicle's.

### TemplateNames

```csharp
IEnumerable<string> TemplateNames { get; }
```

The names of the templates it has, in order: [`VehicleTemplate.Bare`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTemplate/) (with slots only), [`VehicleTemplate.Stock`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTemplate/), then the mod's own (`Templates`).

### Bare

```csharp
VehicleDefinition Bare { get; }
```

The definition as the mod gave it, without components (itself when it was not made with any).

### Ramps

```csharp
IReadOnlyList<RampDefinition> Ramps { get; init; }
```

The vehicle's ramps (empty: none), each at a side of its deck ([`RampDefinition.Side`](https://helix-dev0.github.io/meitou-mods/api/reference/RampDefinition/)), lowered and raised one by one. The first is the one a single-ramp vehicle's orders, saves and moving parts mean.

### Ramp

```csharp
RampDefinition? Ramp { get; init; }
```

Its one ramp: the first of `Ramps` (null: none); setting it makes it the only one.

### Deck

```csharp
DeckDefinition? Deck { get; init; }
```

The deck characters stand and walk on (null: none; they only ride in seats).

### DriverSeat

```csharp
int DriverSeat { get; }
```

The index of the driver's seat (-1: none).

### Radius

```csharp
float Radius { get; }
```

The radius of a circle round the body's footprint (what a path must leave free).

### HalfWidth

```csharp
float HalfWidth { get; }
```

How far the body reaches to either side of its middle line (units), what a way must leave free beside it: half its box, or where another of its boxes ends further out (a sidecar's). A walker's feet don't count: with a splayed one's, it found no way through gullies it walks through.

## Fields

### FuelDensity

```csharp
const float FuelDensity = 0.8
```

A litre of fuel's mass (kg).

## Methods

### Text

```csharp
string Text(string english)
```

`english` in the player's language (`Translate`), else as written.

### OnPicture

```csharp
static Vector2 OnPicture(Vector2 size, float x, float z)
```

Where the vehicle's point `x` across and `z` forward lies on a picture that covers `size` of its space (its width and its length in units), centred on its origin: 0 to 1 from the picture's left (the vehicle's own left, +x, as seen from above with its nose up) and from its top, as [`SlotDefinition.Point`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/) and [`SlotDefinition.Box`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/) take it.

### Refusal

```csharp
static string? Refusal(SlotDefinition slot, ComponentDefinition component)
```

Why `slot` does not take `component` (English), or null when it does: its kind and size, then the slot's own rule. The whole rule of what fits where, whatever the vehicle's state ([`VehicleSystem.Refusal`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/) adds that).

### Refusal

```csharp
string? Refusal(string slot, ComponentDefinition component)
```

Why the slot `slot` of this vehicle as it is fitted now does not take `component` (English), or null when it does: `Refusal`, and for a component's slot its rule beside what else is fitted to it ([`ComponentDefinition.Refuses`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)).

### Template

```csharp
IReadOnlyDictionary<string, ComponentDefinition>? Template(string name)
```

The components of the template named `name` (case aside), by slot id, as the vehicle keeps them (`Kept`); null when it has none of that name.

### TemplateCargo

```csharp
IReadOnlyDictionary<string, int> TemplateCargo(string name)
```

What the template `name` puts into a spawned vehicle's ammo store and storage ([`VehicleTemplate.Cargo`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTemplate/)); nothing for a built-in one or no such template.

### With

```csharp
VehicleDefinition With(string slot, ComponentDefinition? component)
```

This definition with `component` in `slot` (null: empty), the other slots kept.

### WithInstalled

```csharp
VehicleDefinition WithInstalled(IReadOnlyDictionary<string, ComponentDefinition> installed)
```

The definition as a vehicle has it: made from the mod's (`Bare`) with the component of each slot in `installed` (by slot id; a slot not named, or named with what it does not take: empty; what is kept is `Kept`'s). First what the components are (each tuned by its fittings, [`ComponentDefinition.Tune`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), and as its slot has it, [`SlotDefinition.Adapt`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/) and [`SlotDefinition.AdaptBeside`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/)), the slots in their order: their weights added to the mass, their [`ComponentDefinition.Watts`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/) to the power, their [`ComponentDefinition.Fuel`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/) and [`ComponentDefinition.Burn`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/) to the tanks and the burn, the most powerful one's engine sound, their seats after the vehicle's own, their meshes at the mounts, the first inventory instead of the vehicle's and their ammo stores joined to its own. Then what they do, again in the slots' order: each component's [`ComponentDefinition.Apply`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/) and its slot's [`SlotDefinition.Fit`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/) and its fittings' [`ComponentDefinition.Apply`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), or an empty slot's [`SlotDefinition.Empty`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/). Last the top speed ([`TopSpeeds.Of`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/)).

### SeatsOf

```csharp
(int, int) SeatsOf(string slot)
```

The first seat of the component in `slot` among this definition's seats (the vehicle's own, then each slot's in the slots' order), and how many it has.

### SeatName

```csharp
string SeatName(int seat)
```

The name of seat `seat` in the player's language: its own, else "Seat" and its number from 1.

### StationName

```csharp
string StationName(int station)
```

The name of weapon station `station` (of `Stations`) in the player's language: its own, else its operator's seat's (the driver's for a driver's station), else its id.

### Drives

```csharp
bool Drives(int seat)
```

Whether whoever has `seat` drives: the driver's seat, and with a driver who walks every other walking seat too (any of a team leads it where it is told).

### Problem

```csharp
string? Problem()
```

What is wrong with the definition, or null when it can be built. The mod's own (`Bare`) is checked as a new vehicle has it (`Stocked`) and with every slot empty; one made with components, as it is.
