# VehicleSnapshot

Record in `VehicleFramework.Vehicles`

A vehicle as a tick publishes it: its definition, where its origin is and how it is turned, its wheels in the definition's order and who sits in each seat (none for a free seat).

## Constructor

```csharp
VehicleSnapshot(VehicleId Id, VehicleDefinition Definition, Vector3 Position, Quaternion Rotation, WheelView[] Wheels, CharacterId[] Riders)
```

## Properties

### Id

```csharp
VehicleId Id { get; init; }
```

### Definition

```csharp
VehicleDefinition Definition { get; init; }
```

### Position

```csharp
Vector3 Position { get; init; }
```

### Rotation

```csharp
Quaternion Rotation { get; init; }
```

### Wheels

```csharp
WheelView[] Wheels { get; init; }
```

### Riders

```csharp
CharacterId[] Riders { get; init; }
```

### Legs

```csharp
LegView[] Legs { get; init; }
```

A walker's legs, in the definition's order (none for any other).

### Owner

```csharp
int Owner { get; init; }
```

The faction that uses it, by its index now: its thief's while it is stolen, else its owner's; -1: nobody's.

### TitleOwner

```csharp
int TitleOwner { get; init; }
```

On a server the faction that owns it, stolen or not; -1: nobody.

### Theft

```csharp
VehicleTheft Theft { get; init; }
```

On a server what another faction can do with it, as of the last second.

### Passive

```csharp
bool[] Passive { get; init; }
```

The seats whose rider does nothing from them (an animal, one who is down), by seat; empty: none.

### Speed

```csharp
float Speed { get; init; }
```

The speed along its length (units per second, negative backwards).

### Goal

```csharp
Vector3? Goal { get; init; }
```

Where its driver takes it (null: nowhere).

### PathLeft

```csharp
int PathLeft { get; init; }
```

The points of its path still ahead (0 while it is asked for or without a goal).

### Column

```csharp
string? Column { get; init; }
```

Its part in a convoy on its way (the dev console's list): `lead`, `trail`, `rejoin`, `parted`; null in none.

### SpeedCap

```csharp
float SpeedCap { get; init; }
```

The cap on its driver's speed (units per second; the dev console's list).

### SpeedLimit

```csharp
SpeedLimit SpeedLimit { get; init; }
```

The player's settings of it ([`SetSpeedLimit`](https://helix-dev0.github.io/meitou-mods/api/reference/SetSpeedLimit/), [`SetCombatStance`](https://helix-dev0.github.io/meitou-mods/api/reference/SetCombatStance/); an air vehicle's height is its flight's, [`FlightView.CruiseHeight`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightView/)).

### CombatStance

```csharp
CombatStance CombatStance { get; init; }
```

### Ordered

```csharp
bool Ordered { get; init; }
```

Whether a move order of the player's is under way: being planned, waiting for its turn, on any of its stages, or a mod has it (`Claimed`): what [`StopVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/StopVehicle/) ends. Not under direct control, nor while the combat AI drives.

### Claimed

```csharp
bool Claimed { get; init; }
```

Whether a mod has it ([`VehicleClaim`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleClaim/)).

### Steered

```csharp
bool Steered { get; init; }
```

Whether the player has it under direct control: a held button's orders, or a flight steered ([`FlightSteerOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightSteerOrder/)).

### Course

```csharp
SteeredCourse? Course { get; init; }
```

Its course under direct control by a held button; null: none, or it stops, the point being at its body, or it follows another that is steered.

### Watts

```csharp
float Watts { get; init; }
```

The drive's power now, in watts (an engine's; a manual one's the work of who drives, pushes and pulls it, 0 with nobody).

### FarAhead

```csharp
IReadOnlyList<Vector3> FarAhead { get; init; }
```

Its planned path still to go (the dev console's far view).

### PathAhead

```csharp
IReadOnlyList<Vector3> PathAhead { get; init; }
```

The points of its path still ahead (the dev console's ground view), and whether that path is an earlier order's, driven on while the way to `Goal` is searched.

### PathStale

```csharp
bool PathStale { get; init; }
```

### RouteAhead

```csharp
IReadOnlyList<Vector3> RouteAhead { get; init; }
```

What is left of its column's route when it sails in a column of hulls, or the way planned from the end of its way out of a cluster while it is on that (the world map's line: its path is only the piece it steers by); empty otherwise.

### Held

```csharp
bool Held { get; init; }
```

Whether its body is held still: parked, its driver asleep, or its ground not there yet.

### RampLowered

```csharp
float RampLowered { get; init; }
```

How far its first ramp is lowered (0 raised, 1 lowered).

### RampDown

```csharp
bool RampDown { get; init; }
```

Whether its first ramp is going down or down.

### RampFit

```csharp
float RampFit { get; init; }
```

Its first ramp's fit to the ground: a plate that only tilts, how many times its definition's length it is when lowered; a sliding one, its lowered angle (radians).

### Ramps

```csharp
IReadOnlyList<RampView> Ramps { get; init; }
```

Each of its ramps, in the order of its definition's [`VehicleDefinition.Ramps`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/).

### Anchors

```csharp
IReadOnlyList<AnchorView> Anchors { get; init; }
```

A hull's anchors, in the order of its [`AnchorGear.Places`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorGear/) (none without [`WaterHull.Anchors`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/)), and whether it lies at anchor (every one down: it may lower a ramp, `VehicleAnchors`).

### Anchored

```csharp
bool Anchored { get; init; }
```

### AnchorRefusal

```csharp
string? AnchorRefusal { get; init; }
```

Why the next anchor order (`Weighs`) would be refused now (`NextRefusal`), and why its ramps can't be lowered now (`LowerRefusal`, only while one is up); null: they would not be.

### RampRefusal

```csharp
string? RampRefusal { get; init; }
```

### DeckOpen

```csharp
bool DeckOpen { get; }
```

Whether its deck is open: any of its ramps is fully down and staying down.

### Slots

```csharp
IReadOnlyList<SlotView> Slots { get; }
```

Its slots in the definition's order, each with what is installed in it: what a window of slots shows (each slot's kind, size and places on [`VehicleDefinition.Picture`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) are the slot's own).

### Gone

```csharp
IReadOnlyList<string> Gone { get; init; }
```

A wreck's slots that nothing is left in: its definition stays as it was destroyed, and these had their parts taken out.

### PartsLeft

```csharp
bool PartsLeft { get; }
```

Whether a wreck still has a part that comes out of it ([`ComponentDefinition.DamagedItem`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)).

### Salvageable

```csharp
bool Salvageable { get; }
```

Whether there is anything to do with a wreck: a part to take out, or the wreck itself to pick up ([`VehicleDefinition.WreckItem`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)).

### Operable

```csharp
bool Operable { get; }
```

Whether it works ([`VehicleDefinition.Operable`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)), and the required slots that are empty.

### Missing

```csharp
IReadOnlyList<SlotDefinition> Missing { get; }
```

### ComponentsKey

```csharp
string ComponentsKey { get; }
```

The container key of its components inventory ([`VehicleComponents.Key`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleComponents/)): its sections are the slots, by id.

### LightsOff

```csharp
bool LightsOff { get; init; }
```

Its lights are switched off (false: on auto).

### LightsLit

```csharp
bool LightsLit { get; }
```

Its lights may shine: it has some, they are on auto, its driver sits in it and it is not broken (the night is the renderer's rule).

### HasDriver

```csharp
bool HasDriver { get; }
```

Whether somebody drives it from a seat that does ([`VehicleDefinition.Drives`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/): its driver's, or any of a walking team's; not one who is `Passive` there).

### Night

```csharp
bool Night { get; init; }
```

Whether it is night by the game's rule for its night lamps (the daylight factor at most `WorldLights.NightDaylightLimit`).

### Daylight

```csharp
float Daylight { get; init; }
```

How light the sky is now: 0 by night, 1 by day, between them through the twilights (`VehicleSystem.SkyLight`).

### LightsShine

```csharp
bool LightsShine { get; }
```

Its lamps shine now: `LightsLit` at night (their glass glows).

### Crewed

```csharp
bool Crewed { get; }
```

Whether anybody is aboard: in a seat or on its closed deck.

### NavigationShine

```csharp
bool NavigationShine { get; }
```

Its navigation lights shine now ([`VehicleDefinition.NavigationLights`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): at night, crewed, not a wreck.

### Aboard

```csharp
CharacterId[] Aboard { get; init; }
```

The characters it carries on its closed deck.

### Health

```csharp
float Health { get; init; }
```

Its health left, 0 to 1.

### Broken

```csharp
bool Broken { get; init; }
```

Whether it is broken (it needs repair before it drives).

### EngineOn

```csharp
bool EngineOn { get; init; }
```

Whether its engine runs or is starting, and the seconds of game time since its last start began (under `StartSeconds`: it is starting and does not drive yet).

### EngineAge

```csharp
float EngineAge { get; init; }
```

### DeckDead

```csharp
int DeckDead { get; init; }
```

The electricity asked for aboard and what its generator makes of that now (units, `VehicleElectrics`), whether its lamps ask and get none and how many of its deck's buildings do (a weapon station's: [`StationView.Unpowered`](https://helix-dev0.github.io/meitou-mods/api/reference/StationView/)).

### ElectricAsked

```csharp
float ElectricAsked { get; init; }
```

### ElectricLoad

```csharp
float ElectricLoad { get; init; }
```

### EngineLoad

```csharp
float EngineLoad { get; init; }
```

### DeckMakes

```csharp
float DeckMakes { get; init; }
```

### DeckFlow

```csharp
float DeckFlow { get; init; }
```

### LampsDead

```csharp
bool LampsDead { get; init; }
```

### Stations

```csharp
StationView[] Stations { get; init; }
```

Its weapon stations now, in the order of the definition's [`VehicleDefinition.Stations`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/).

### Stranded

```csharp
bool Stranded { get; init; }
```

Whether it is a hull lying on the ground, standing: its menu offers Recover.

### SeaShare

```csharp
float SeaShare { get; init; }
```

A hull's share of the waves (`SeaShare`) and how much of its screw is in the water (`Immersion`: 1 in it, 0 out of it).

### Roughness

```csharp
float Roughness { get; init; }
```

A hull's sea roughness (`Roughness`, units) and whether it is too rough for its ramp (`TooRough`).

### TooRough

```csharp
bool TooRough { get; init; }
```

### Immersion

```csharp
float Immersion { get; init; }
```

### Destroyed

```csharp
bool Destroyed { get; init; }
```

Whether it is destroyed: a wreck that cannot be repaired.

### Burning

```csharp
bool Burning { get; init; }
```

Whether its wreck burns: broken, or destroyed not long ago.

### Throttle

```csharp
float Throttle { get; init; }
```

What its driver asks of the throttle this tick (-1 full reverse .. 1 full ahead; 0 without a driver or held); a hull's screw, its brake turning it against its way included (`Screw`).

### Brake

```csharp
float Brake { get; init; }
```

Its driver's brake (0..1) this tick (diagnostics).

### Steer

```csharp
float Steer { get; init; }
```

Its driver's steering (-1 left .. 1 right) this tick (diagnostics).

### Screws

```csharp
IReadOnlyList<float> Screws { get; init; }
```

A hull's screws as they turn now, each a signed share of full ahead (-1 full astern .. 1), its main one first (none for any other vehicle). What their moving parts are drawn by ([`PartInput.Screw`](https://helix-dev0.github.io/meitou-mods/api/reference/PartInput/)).

### Rudder

```csharp
float Rudder { get; init; }
```

A hull's rudder angle now (radians, a turn about the vehicle's up: positive takes its trailing edge toward -x; 0 for any other vehicle). What its moving parts are drawn by ([`PartInput.Rudder`](https://helix-dev0.github.io/meitou-mods/api/reference/PartInput/)).

### BowThruster

```csharp
float BowThruster { get; init; }
```

A hull's bow and stern side thrusters as they push now, each a signed share of its push at rest (-1 .. 1, positive pushing the hull toward +x, its jet leaving on the -x side; fading with the hull's way; 0 without thrusters, with its engine off, held or out of the water, and for any other vehicle). What the churn at their tunnels is drawn by.

### SternThruster

```csharp
float SternThruster { get; init; }
```

### Items

```csharp
int Items { get; init; }
```

How many items its inventories hold, all grids together (0 without one).

### AmmoItems

```csharp
int AmmoItems { get; init; }
```

How many items its ammo store holds and how many shots they are (0 without one; its size is its definition's [`VehicleDefinition.AmmoGrid`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)).

### AmmoRounds

```csharp
int AmmoRounds { get; init; }
```

### AmmoFill

```csharp
float? AmmoFill { get; init; }
```

How full its ammo store is, 0 to 1 ([`VehicleAmmo.Fill`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleAmmo/)); null: no weapon fitted on it uses ammunition.

### Stores

```csharp
StoreView[] Stores { get; init; }
```

Its inventories, each a container of its own: its storage's grids in order, then its ammo store (none for a wreck).

### Load

```csharp
float Load { get; init; }
```

What it carries on top of its definition's mass, in kilograms.

### Fuel

```csharp
float Fuel { get; init; }
```

The litres of fuel in the tanks its engine burns (`Fuel`), what its engine burns now (litres an hour, `VehicleFuel`), whether it needs fuel and has none in them, and whether workers would refuel it now as it stands, either kind of tank (`Refuelable`: its menu offers Refuel).

### FuelBurn

```csharp
float FuelBurn { get; init; }
```

### FuelRate

```csharp
float FuelRate { get; init; }
```

The figures its window shows: what its engine burns while it stands, averaged over the last seconds (litres an hour, `FuelRate`; negative: it travels or its engine is off), and the litres it burns on 100 km as it last travelled (`FuelPer100Km`; negative: not known yet).

### FuelPer100Km

```csharp
float FuelPer100Km { get; init; }
```

### Dry

```csharp
bool Dry { get; init; }
```

### Refuelable

```csharp
bool Refuelable { get; init; }
```

### FuelCargo

```csharp
float FuelCargo { get; init; }
```

The litres in its transport tanks (of its definition's [`VehicleDefinition.FuelCargoCapacity`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)), and in its regular tanks its engine does not use.

### FuelUnused

```csharp
float FuelUnused { get; init; }
```

### Taps

```csharp
FuelTap[] Taps { get; init; }
```

The switches of each of its definition's [`VehicleDefinition.FuelSlots`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)' tanks (`Taps`).

### Tanks

```csharp
TankView[] Tanks { get; init; }
```

Each of its tanks with its litres, in `Of`'s order.

### HornTick

```csharp
long HornTick { get; init; }
```

The tick its driver last sounded the horn (negative: never).

### BrokeTick

```csharp
long BrokeTick { get; init; }
```

The ticks it last broke and blew up at (-1: not since the load), and where it blew up: what the sounds and the blast's effects start on.

### BlastTick

```csharp
long BlastTick { get; init; }
```

### WreckedTick

```csharp
long WreckedTick { get; init; }
```

The tick of its first blast (-1: not since the load): a big vehicle has several.

### BlastPoint

```csharp
Vector3 BlastPoint { get; init; }
```

### BlastFloor

```csharp
BlastFloor? BlastFloor { get; init; }
```

The ground round its first blast (null: none since the load) and the deck buildings destroyed with it, as they stood: what the debris falls on and what flies off the deck.

### Blown

```csharp
IReadOnlyList<BlownSite> Blown { get; init; }
```

### Flight

```csharp
FlightView? Flight { get; init; }
```

An air vehicle's flight (null for the others).

### Usable

```csharp
bool Usable { get; }
```

Whether its seats can be used: not broken and not overturned.

### Rises

```csharp
bool Rises { get; init; }
```

Whether it is a fallen walker that could get up from how it lies: it is boarded as it lies.

### Afoot

```csharp
bool Afoot { get; init; }
```

Whether it is a walker that is not down: however far it leans with a hillside, it is not overturned.

### Recoverable

```csharp
bool Recoverable { get; init; }
```

Whether its menu offers Recover ([`VehicleSystem.Recoverable`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)).

### Down

```csharp
bool Down { get; init; }
```

Whether a balanced vehicle lies fallen ([`BalanceDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/BalanceDefinition/)): taking a seat stands it up.

## Methods

### World

```csharp
Vector3 World(Vector3 local)
```
