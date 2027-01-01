# Vehicle Framework MP

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170120) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/vehicle-framework-mp)

**Early test version:** expect faults, and keep a copy of your save.

**The base that vehicle mods run on, made to work on multiplayer servers.** It adds no vehicle of its own. Get one of the mods below for something to drive.

## A modified version of deseven's mod

This is a changed copy of [deseven's Vehicle Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3851326722), used under its licence, the GNU AGPL v3. The physics, route finding, windows and nearly everything else are deseven's work. **It is not deseven's release, so please don't report its problems there.** The two can't be switched on together.

## What this version adds

- **Multiplayer servers:** the server runs the vehicles and everybody sees the same ones. Joined players drive, ride, load, refuel, repair and swap parts.
- **Clans own vehicles.** Yours is used by your whole clan and by nobody else, unless it is stolen.
- **Theft.** Another clan can take a vehicle nobody is guarding. You are told, and you can take it back.
- **New kinds of vehicles:** carts pulled by a person, wagons drawn by a garru or a bull, and hovering ones.
- **Log out safely:** vehicles, riders and cargo are kept when you leave or the server restarts.

## Stealing

- A vehicle is guarded while one of its clan sits in it or stands within 50 m.
- While your whole clan is offline, it is safe at your own outpost.
- A stolen vehicle becomes the thief's after 10 game days. Until then it can be taken back. Days count only while one of its owners is online.
- The server's settings change all of this, or switch theft off: [what each one does](https://helix-dev0.github.io/meitou-mods/mods/vehicle-framework-mp/#settings).

## Mods that use it

- [Hand Cart](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170292): an early cart one person pulls
- [Beep's Garage](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170532): a wagon, cars, a motorcycle and a hover speeder

Vehicle mods made for deseven's framework do not run on this one unless their author adds it.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.61.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.
- Load it above the mods that use it.

## Good to know

- On a server only vehicles on wheels or tracks, drawn ones and hovering ones work. Boats, aircraft and walking machines are refused there.
- NPCs don't drive.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `VehicleFrameworkMP`.

### Theft

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Players can steal vehicles | In multiplayer another clan's vehicle can be taken while nobody looks after it. Off: only its own clan uses it, and one already stolen can still be taken back. | On | On, off | Server | `Stealing` |
| Guard radius (m) | A vehicle is guarded while somebody of its clan sits in it or stands this near. | 50 | 10 to 200 | Server | `GuardRadius` |
| Days until a stolen vehicle is the thief's | Game days, counted only while a player of the owners is connected. 0: it is the thief's as soon as one is. | 10 | 0 to 60 | Server | `TitleDays` |
| Hours between parts taken from a stolen vehicle | Until it is the thief's, one part may be taken out for every this many game hours, counted as the days are. | 24 | 0 to 72 | Server | `PartHours` |

### Behaviour

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Tree and rock collisions | Trees, boulders and ruins stop vehicles. Off: only those the game itself gives a collision do. Takes effect after a restart of the game. | On | On, off | You | `TreeCollisions` |
| Route search limit (seconds) | How long the search for a ground vehicle's way may take. After that the best way found so far is taken, or the order is given up. | 60 | 10 to 120 | You | `SearchLimit` |
| Show current routes on the map | The ways of the vehicles under way, as lines on the world map with a marker on each goal. | On | On, off | You | `MapRoutes` |
| Developer tools | The Vehicles window that spawns vehicles and switches cheats, the test keys and the test commands. The same as vehicle-debug in the console. | On | On, off | You | `DeveloperTools` |

### Effects

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Tracks | Tracks of tyres and belts and the footprints of walkers on soft ground. They need Ground trails in the graphics settings. | On | On, off | You | `Tracks` |
| Dust | Dust from wheels that spin or slide, and from the ground under a helicopter's rotor. | On | On, off | You | `Dust` |
| Water spray | Spray at the bow, waves breaking on the hull, and the water that side thrusters churn up. | On | On, off | You | `WaterSpray` |
| Wakes | The foam a moving hull leaves on the water. | On | On, off | You | `Wakes` |
| Exhaust smoke | Smoke from the exhausts of running engines. | On | On, off | You | `ExhaustSmoke` |

### Sounds

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Engines (%) | Engines and rotors. | 100 | 0 to 150 | You | `EngineVolume` |
| Weapons (%) | Shots of the vehicles' own weapons. The game's turrets on a vehicle go by the game's volume. | 100 | 0 to 150 | You | `WeaponVolume` |
| Explosions (%) | Exploding vehicles and shells. | 100 | 0 to 150 | You | `ExplosionVolume` |
| Other sounds (%) | Horns, walkers' steps, reloading, turret motors and breakdowns. | 100 | 0 to 150 | You | `OtherVolume` |

**No theft at all:** switch *Players can steal vehicles* off here, and *Bandits can steal vehicles* in [Beep's Garage](https://helix-dev0.github.io/meitou-mods/mods/beeps-garage/#settings). **Developer tools** open a window that spawns vehicles: switch them off if you don't make mods. They work in your own game; someone who joined a server can't spawn or cheat with them there.

## Keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Selected people get into the vehicles | None: set your own |
| Selected people become drivers | None: set your own |
| Vehicles window (spawn, cheats) | `Ctrl+Shift+D` |

## Commands

| Command | What it does |
|---|---|
| `vehicles` | Lists every vehicle with its number and state |
| `vehicle-debug` | Switches the developer tools on or off |

## Versions and other mods

- **Version:** 0.2.0, for Meitou 0.61.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `VehicleFrameworkMP`
- **Can't run together with:** `VehicleFramework`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** [guide and API reference](https://helix-dev0.github.io/meitou-mods/api/)

## Changes

### 0.2.0

2027-01-01. First version, for testing. It adds no vehicle of its own: get Hand Cart or Beep's Garage to drive something.

- **New:** The server runs the vehicles, and everybody sees the same ones.
- **New:** Clans own vehicles, and another clan can steal one nobody guards.
- **New:** Vehicles, riders and cargo are kept when you log out or the server restarts.
