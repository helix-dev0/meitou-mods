# VehicleSystem

Class in `VehicleFramework.Vehicles`, a `ITickSystem`, `IStateHashed`, `IDisposable`, `ISnapshotSource`, `IOrderTaker`, `IContainerSource`, `IModSaveData`, `IWorldReady`, `IPausedCommandHandler`, `IChooserOwner`, `ICombatHitObserver`, `ICombatHitFilter`, `ICombatEngageFilter`, `ICharacterLoadedObserver`

The vehicles: Meitou's own, the original has none. A vehicle mod registers a [`VehicleDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) ([`VehicleFrameworkMod.AddVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleFrameworkMod/)); a [`SpawnVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/SpawnVehicle/) puts one in the world. Each tick (serial, after the animation) their bodies step in a physics scene of their own on the wheels' forces and their drivers' wishes, and their riders are kept at their seats. Orders to riders are taken before the systems see them (`Take`). The engine's hooks: the vehicles are its carriers (seats, decks, carried buildings and their spaces), its snapshot extra, its order taker, the source of their inventories, and the mod's save data.

## Constructor

```csharp
VehicleSystem(IReadOnlyDictionary<string, VehicleDefinition> definitions, IRagdollEnvironment? environment, IGroundTypes? ground, bool synchronousPaths, PopulationData? data, RngPurpose crashRolls, IReadOnlyList<IVehicleListener>? listeners = null, IReadOnlyDictionary<string, ComponentDefinition>? components = null, IReadOnlyDictionary<string, float>? fuels = null, ItemFactory? items = null)
```

The system over the registered `definitions`; `environment` and `ground` are the host's (null: the world's walkable ground, `PlainGround`); it tells `listeners` (null: none) what happens. `components` are the registered components (null: none), besides the definitions' stock ones; `fuels` the fuel items, litres by item record (null: the game's own, [`VehicleFrameworkMod.GameFuel`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleFrameworkMod/)); `items` makes the components' items where there is no game data (null: `data`'s, else none).

## Properties

### Components

```csharp
IReadOnlyDictionary<string, ComponentDefinition> Components { get; }
```

### NoticeRead

```csharp
int NoticeRead { get; }
```

The number of the last notice the player has read in this game ([`ReadVehicleNotice`](https://helix-dev0.github.io/meitou-mods/api/reference/ReadVehicleNotice/); 0: none). Saved.

### CharacterSpeeds

```csharp
bool CharacterSpeeds { get; }
```

Whether the vehicles go by their drivers' speed modes, not by limits of their own ([`SetSpeedControl`](https://helix-dev0.github.io/meitou-mods/api/reference/SetSpeedControl/)). Saved and hashed while it is so: it decides how every order is driven, and a world loaded where no interface sets it must go on as the one it was saved from.

### ClockSpeed

```csharp
float ClockSpeed { get; }
```

How many seconds of game time pass in one of the player's ([`SetClockSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/SetClockSpeed/)): the simulation knows only the game's, and what the player does with a button takes the player's however fast the game runs. Hashed while it is not 1; not saved (the interface tells it again).

### Definitions

```csharp
IReadOnlyDictionary<string, VehicleDefinition> Definitions { get; }
```

### Count

```csharp
int Count { get; }
```

## Fields

### SceneReach

```csharp
const float SceneReach = 500
```

The farthest round a point `SceneReady` builds the scene (units: 50 m).

## Methods

### SetOwner

```csharp
void SetOwner(World world, VehicleId id, int faction)
```

Makes vehicle `id` the clan's of the faction at `faction` in the world's list, or nobody's (-1); serial phases. Outside a server it does nothing: nobody owns a vehicle there.

### OwnerOf

```csharp
int OwnerOf(World world, VehicleId id)
```

The clan that owns vehicle `id`, stolen or not, by its place in the world's faction list; -1 for nobody, no such vehicle and outside a server.

### Take

```csharp
bool Take(World world, VehicleId id, int faction, CharacterId by)
```

On a server vehicle `id` becomes the faction's at `faction` (its place in the world's faction list, a player clan or any other), whoever stands by it: stolen, or back with its owner, who `by` names. Both clans are told. False when nothing changed: nobody owns it, that faction has it already or is not one of the world's, or there is no such vehicle.

### HolderOf

```csharp
int HolderOf(World world, VehicleId id)
```

The faction that holds vehicle `id` stolen, by its place in the world's faction list; -1 when it is not stolen, there is no such vehicle, and outside a server.

### Repair

```csharp
bool Repair(World world, VehicleId id, float share)
```

Mends `share` of vehicle `id`'s whole health (0 to 1), as a repairer's work does: for a mod whose workshop does it. A broken one works again once it is mended far enough. False, and nothing is mended, when it is whole, moving, under way, carried, under water or a wreck, or there is no such vehicle. Serial phases.

### MoveTo

```csharp
bool MoveTo(World world, VehicleId id, Vector3 at, float yaw)
```

Puts vehicle `id` on the nearest free spot where it stands level round `at` (a water vehicle: afloat there), facing `yaw`, on its wheels as the ground there lies, still and with no goal: for a mod that takes one somewhere. Its id, owner and holder, cargo and parts stay. False, and nothing moves, when there is no such vehicle, while anybody is in a seat of it or on its deck (an away player's kept seat too) or it carries anything, and when no spot is in reach. Serial phases, outside a listener's call and the vehicles' own step.

### Strip

```csharp
ItemInstance? Strip(World world, VehicleId id)
```

On a server takes one part out of a stolen vehicle `id`, as its holder: for a mod that strips it (bandits). The hours of a player's own takes hold it too (`TooSoon`). First the parts of slots it moves without, then of the required ones, each by slot id, a component after what is fitted to it, and those of [`ComponentDefinition.StrippedLast`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/) after all others. The item, no longer in the vehicle and in no inventory, is the caller's; null when none comes out now: no such vehicle, not stolen, under way, too soon, or nothing left that does (a wreck gives its parts' damaged items only). Serial phases, outside a listener's call and the vehicles' own step.

### IsAmmo

```csharp
bool IsAmmo(string record)
```

Whether `record`'s items are ammunition: what a registered weapon uses, or what one of the game's crossbows loads. Only they go into an ammo store.

### Register

```csharp
void Register(ChooserRegistry chooser)
```

### Spawn

```csharp
VehicleId Spawn(World world, string definition, Vector3 at, float yaw, IReadOnlyDictionary<string, string>? components = null)
```

Puts a vehicle of `definition` in the world facing `yaw` (serial phases): a ground vehicle on the ground at `at` (X, Z), its wheels resting at the middle of their travel, tilted as the ground under them lies (`Tilted`); a water vehicle afloat at its draft on the nearest water deep enough for it within 200 m. [`VehicleId.None`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleId/) for an unknown definition or no water. Asked for while the vehicles are stepped or a listener is told something, it comes once that is done (`Changes`), under the id given now.

### Remove

```csharp
void Remove(World world, VehicleId id)
```

Takes vehicle `id` out of the world for good, its components and its storage with what they hold (nothing is dropped) and the buildings on its deck; its riders get out beside it, those on its deck are let go (serial phases). Put off as a `Spawn` is while the vehicles are stepped or a listener is told something.

### Seat

```csharp
bool Seat(World world, VehicleId id, CharacterId character, int seat = -1)
```

Seats `character` in seat `seat` of vehicle `id` at once (-1: the first free one in the seats' order); false when the vehicle or seat is gone or taken, or the character cannot sit (serial phases).

### Unseat

```csharp
bool Unseat(World world, CharacterId character)
```

Puts `character` out of its seat, beside its vehicle (serial phases); false when it sits in none.

### LeanOf

```csharp
Quaternion? LeanOf(VehicleId id)
```

The tilt of vehicle `id` without its yaw (its turn = this after the yaw about up its riders face), what its riders lean by; null when it is gone.

### DriveTo

```csharp
void DriveTo(VehicleId id, Vector3? goal)
```

Sends vehicle `id` to `goal` (null: stops it there); its driver drives it (serial phases). Whoever has the vehicle otherwise may send it elsewhere in the next tick; nothing while a mod has it (`Claim`).

### Claim

```csharp
VehicleClaim? Claim(World world, VehicleId id, bool ordered = false)
```

Gives a mod vehicle `id` to drive ([`VehicleClaim`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleClaim/); serial phases), standing until the mod says where; null when it can't have it: the vehicle is gone or can't go on (`Able`), another mod has it, or it is the player's: an order of theirs stands or is less than ten seconds old (`Told`), they fly it by hand, or one of their riders waits to get out. With `ordered` the player told the mod to (by its row in the menu, say): it takes the vehicle from all of these, and the player is told why when it can't go on.

A server has more refusals: a vehicle of an offline clan, and with `ordered` one that a clan owns, as nothing says here which player asked. A claim ends when its vehicle's clan goes offline.

### Raycast

```csharp
SceneHit? Raycast(Vector3 from, Vector3 way, float length, VehicleId except = default)
```

The first thing a ray from `from` along `way` meets within `length` (units) in the scene the vehicles collide with: the ground (from above), buildings with all that stands on them (a wall's battlements), rocks, trunks and other vehicles' bodies, but not `except`'s, nor characters. Null for nothing, also where the scene isn't built (`SceneReady`). Serial phases.

### SceneReady

```csharp
bool SceneReady(World world, Vector3 at, float reach)
```

Whether the scene (`Raycast`) is built round `at` within `reach` (units, at most `SceneReach`). It stands only round the vehicles and, for a minute, where this asked for it; it is built as it is asked for, a little a tick for all mods together (10 m round a point: at once on open ground, about a second among buildings). So ask before each look, and look once it says yes. Never where the world has no vehicle. Serial phases.

### Inputs

```csharp
void Inputs(World world, IReadOnlyList<SimCommand> commands)
```

This tick's spawn and removal commands, then the path answers. While paused (`IPausedCommandHandler`) only the commands marked `IPausedCommand` come, the components and the lights, beside the game's own interface commands: after any of them the vehicles are fitted to their components, so one moved by hand in the paused game is followed at once.

### SlowWorld

```csharp
void SlowWorld(World world)
```

The serial step: the riders checked, the walks to seats, the bodies stepped on their wheels and drivers, their hits on characters, the riders kept at their seats and unused tiles dropped.

### HitResolved

```csharp
void HitResolved(World world, in CombatHit hit)
```

### HitLanding

```csharp
void HitLanding(World world, ref PendingHit hit)
```

### Allows

```csharp
bool Allows(World world, in EngageAsk ask)
```

Whether a fighter may take on a target (the engine's ask, on any thread): while a station's operator chooses its target, only one of its stations can bear on (`Bearable`); else not a rider who may not fight where it sits (`MayFight`).

### Take

```csharp
IReadOnlyList<SimCommand> Take(World world, IReadOnlyList<SimCommand> commands)
```

The tick's commands with the riders' orders taken out (see `Take`); serial, the table in its inputs phase.

### Ready

```csharp
void Ready(World world, bool fromSave)
```

The world is the running one; one loaded from a save has its fuel items and tanks put right (`Settle`), and its vehicles whose models have changed since (`Lift`).

### Loaded

```csharp
void Loaded(World world, in CharacterLoaded notice)
```

### Container

```csharp
Fixture? Container(World world, string site)
```

### Refusal

```csharp
string? Refusal(VehicleId vehicle, string slot, ItemInstance item)
```

Why `item` may not be installed into `slot` of vehicle `vehicle` now, in the player's language, or null when it may: the vehicle there and neither a wreck nor under way, the slot its own, the item a component of the slot's kind and size that the slot's own rule lets in. A taken slot is no reason: what is in it comes out for the new one. Every way a component is installed asks this ([`InstallComponent`](https://helix-dev0.github.io/meitou-mods/api/reference/InstallComponent/); a drop on the vehicle window's slot, `Refuses`). Only reads.

### Reaches

```csharp
bool Reaches(World world, int slot, string site)
```

### Sections

```csharp
IReadOnlyList<ContainerSection> Sections(World world, string site)
```

The component slots of the vehicle `site` names. The engine shows the sections of any container a player's game names (`ShowContainers`) to anybody, so a server declares none of a vehicle nobody there can use; a storage declares none, so its cargo is never shown that way. Another clan is shown the slots of a vehicle's parts, which are no secret, and can move none (`Refuses`).

### Refuses

```csharp
string? Refuses(World world, in ContainerSectionAsk ask)
```

The rule of a vehicle's containers for a move by hand, by one who reaches them (`VehicleReach`). On a server only its owner's clan moves anything (`Refusal`). A components inventory's slots: what goes in is what `Refusal` lets in, what comes out is what `TakeRefusal` lets out, and then `PartRefusal` may refuse either. A main grid: the ammo store takes only ammunition, a storage only what it is for ([`InventoryDefinition.Only`](https://helix-dev0.github.io/meitou-mods/api/reference/InventoryDefinition/)). Another mod's container, and a move already refused, are left as they are.

### Publish

```csharp
object? Publish(World world)
```

The vehicles as drawn now, the snapshot's extra ([`VehicleViews`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleViews/)): always there once the world has published a tick, so a snapshot without it is a world just made or loaded that tells nothing yet (the notice read in its save, for one).

### View

```csharp
VehicleSnapshot? View(World world, VehicleId id)
```

Vehicle `id` as `Publish` would show it now, or null when there is no such vehicle (for the listeners and other mods' systems; serial phases).

### Write

```csharp
void Write(Stream stream)
```

Writes the vehicles for the save (`VehicleSave`), between ticks.

### Read

```csharp
void Read(Stream stream)
```

Puts the saved vehicles back, right after the save is loaded (`VehicleSave`): each with its inventories' items ([`VehicleInventories.Load`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleInventories/)) and its ammo store's ([`VehicleAmmo.Load`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleAmmo/)).

### Hash

```csharp
void Hash(ref StateHasher hasher)
```

Adds every vehicle's pose, motion, wheels, riders, those on its deck, route, storage (each grid's items and their counts) and ammo store (its size, its items, their counts and charges), and the walks to seats.

### Dispose

```csharp
void Dispose()
```
