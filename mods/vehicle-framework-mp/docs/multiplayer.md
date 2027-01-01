# Multiplayer
What a vehicle mod needs to know to work on a server. In single player none of this applies: nobody owns a vehicle there, and every kind of vehicle runs.

The server simulates the vehicles and sends them to every player. A joined player's game draws them and sends orders, which the server checks. The server and every player need the same version of the framework and of your mod.

## What runs on a server
| Runs | Is refused |
|---|---|
| Vehicles on wheels or tracks, and hovering ones | Hulls (boats and ships) |
| Engines, vehicles moved by hand, vehicles drawn by an animal | Aircraft |
| Component slots, lamps, fuel tanks, cargo | Walkers |
| The game's own turrets (`TurretWeapon`) | Any other weapon, decks, ramps |

It is asked of a vehicle as it is fitted. A server spawns none of the refused kinds, lets nobody use one that a save brought, and refuses a part that would turn a vehicle into one. The player is told which vehicle doesn't work in multiplayer yet.

## Who owns a vehicle
- The first clan to take the driving seat owns the vehicle. The whole clan may use it and its cargo; no other clan may, unless it steals it.
- `VehicleSystem.SetOwner` sets the owner from code, for a vehicle your mod places or sells. Call it after `Spawn` with the faction's place in the world's faction list.
- While the whole clan is offline, its vehicle standing in an outpost of its own takes no harm and can't be taken. Anywhere else it can.

## Theft
- A vehicle is guarded while one of its clan sits in it or stands within the guard radius.
- Another clan takes an unguarded one by sitting down at the driving seat. A locked one has to be broken into first: one that has an engine, is broken or overturned, or has `BreakInSeconds` set.
- The thief's clan then uses it as its own. The owner can take it back the same way, until the days the server sets have passed.

The server's owner sets this on the Mods page:

| Setting | Default | Range |
|---|---|---|
| Players can steal vehicles | on | |
| Guard radius (m) | 50 | 10 to 200 |
| Days until a stolen vehicle is the thief's | 10 | 0 to 60 |
| Hours between parts taken from a stolen vehicle | 24 | 0 to 72 |

Days and hours are game time, and count only while a player of the owners is connected.

## From your code
All of these are on `VehicleSystem` and belong to the simulation, which on a server runs only there.

| Member | What it does |
|---|---|
| `OwnerOf(world, id)` | The clan a vehicle belongs to, stolen or not; -1 for none. |
| `HolderOf(world, id)` | The faction that holds it stolen; -1 when it isn't stolen. |
| `SetOwner(world, id, faction)` | Settles it on a clan and ends any theft. |
| `Take(world, id, faction, by)` | Steals it for a faction, or gives it back to its owner, guarded or not. |
| `Strip(world, id)` | Takes one part out of a stolen vehicle for its holder, when enough hours have passed. |
| `MoveTo(world, id, at, yaw)` | Puts a vehicle with nobody in it on the nearest free, level spot. |

`IVehicleListener.Taken` tells you of a theft and of a vehicle taken back.

```csharp
// A garage of your mod's sells a vehicle to the clan that paid.
static VehicleId Sell(World world, Vector3 at, float yaw, int clan)
{
    var vehicles = world.SystemOf<VehicleSystem>()!;
    var id = vehicles.Spawn(world, "mycars-buggy", at, yaw);
    vehicles.SetOwner(world, id, clan);
    return id;
}
```

## Commands from a joined player
A joined player's game can send only commands that are registered with the engine. The framework registers these:

`BoardOrder`, `SeatBodyOrder`, `LeaveVehicleOrder`, `SeatJobOrder`, `BoardCrewsOrder`, `RepairVehicleOrder`, `EngineerJobOrder`, `RefuelVehicleOrder`, `RefuelJobOrder`, `RecoverVehicle`, `PickUpVehicleOrder`, `BreakInOrder`, `StopVehicle`, `VehicleLightsOrder`, `SetFuelTap`, `SetWeaponSwitch`, `SetSpeedLimit`, `SetCombatStance`

- Any other command of the framework's, such as `SpawnVehicle` or `DamageVehicle`, does not reach the server from a joined game. Act from a system of your own there.
- Register your own commands with `ModContext.RegisterCommand`. Check in them that the player may do what they ask: a changed game can send anything.

## Rules for code that runs on both sides
- A joined player's game builds a vehicle's definition itself from the ids of its parts. Let `Apply`, `Tune` and a slot's rules go only by what they are given: no clock, no `Random`, no settings of the player's.
- Settings that change how a vehicle behaves need `Server = true`, so everyone has the server's value.
- A vehicle's way is drawn on the map in single player only.

## Test it
Try every vehicle with two players on a server before you release it: both see it move, a passenger stays seated, a player leaves and comes back while riding, and the server restarts with a loaded vehicle.
