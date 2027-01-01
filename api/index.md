# For developers

What another mod can build on, and the same documentation as plain files for coding agents.

## Vehicle Framework MP

The one mod here with an API. Describe a vehicle as a `VehicleDefinition`, register it, and the framework does the driving, the models, the windows, the saving and the multiplayer part. It is a modified version of [deseven's Vehicle Framework](https://github.com/deseven/MeitouVehicleFramework), and most of this guide is deseven's work.

This is an early test version (0.2.0): the API can still change between versions, so give your dependency an upper limit.

- [**Your first vehicle**](https://helix-dev0.github.io/meitou-mods/api/start/): the smallest mod that adds a car
- [**Multiplayer**](https://helix-dev0.github.io/meitou-mods/api/multiplayer/): what runs on a server, who owns a vehicle, theft
- [**API reference**](https://helix-dev0.github.io/meitou-mods/api/reference/): every public type and member
- [**Hand Cart's source**](https://github.com/helix-dev0/meitou-mods/tree/master/mods/hand-cart): a complete small vehicle mod to copy from

### Guides

- [Ground vehicles](https://helix-dev0.github.io/meitou-mods/api/ground-vehicles/): How a vehicle on wheels, tracks or lift pads is powered, stands, steers and drives.
- [Seats and cargo](https://helix-dev0.github.io/meitou-mods/api/seats-and-cargo/): Where a vehicle's crew sits, how safe it is there, and the vehicle's storage.
- [Components](https://helix-dev0.github.io/meitou-mods/api/components/): A vehicle can be a chassis with slots, its engine, tyres and other parts being components.
- [Fuel and electricity](https://helix-dev0.github.io/meitou-mods/api/fuel-and-electricity/): Both are optional. A vehicle whose engine has no Burn never needs fuel, and one without a generator simply has no electricity.
- [Weapons](https://helix-dev0.github.io/meitou-mods/api/weapons/): A gun on a vehicle has three parts to it.
- [Weapons of your own](https://helix-dev0.github.io/meitou-mods/api/own-weapons/): When the framework's gun (GunWeapon) and the game's turrets (TurretWeapon) are not enough, write the weapon's behaviour yourself.
- [Looks and sound](https://helix-dev0.github.io/meitou-mods/api/looks-and-sound/): What makes a vehicle look and sound alive.
- [The vehicle window](https://helix-dev0.github.io/meitou-mods/api/vehicle-window/): Every vehicle has a window (Vehicle info in its menu) with a tab for each thing it has.
- [Extending](https://helix-dev0.github.io/meitou-mods/api/extending/): How your own code hears about vehicles, acts on them, drives them and reads their state.
- [Multiplayer](https://helix-dev0.github.io/meitou-mods/api/multiplayer/): What a vehicle mod needs to know to work on a server.
- [Walkers](https://helix-dev0.github.io/meitou-mods/api/walkers/): Machines on legs, experimental.
- [Decks and ramps](https://helix-dev0.github.io/meitou-mods/api/decks-and-ramps/): A deck lets a vehicle of any kind carry people on their feet, buildings and other vehicles.
- [Hulls](https://helix-dev0.github.io/meitou-mods/api/hulls/): Boats and ships: Medium = VehicleMedium.Water and a Hull, with no wheels.
- [Aircraft](https://helix-dev0.github.io/meitou-mods/api/aircraft/): Helicopters and airships: Medium = VehicleMedium.Air and a Flight.

## The other mods

They have no API: nothing in their code is meant to be called by another mod, and it changes without notice. What you can do:

- **Add songs to Caravan Radio** with a [track pack](https://helix-dev0.github.io/meitou-mods/mods/caravan-radio/#track-packs), which needs no code.
- **Check whether one is there** before you patch the same part of the game. Its id has to be in your `meitou.json`, as an optional dependency:

```json
"dependencies": [{ "id": "helix.wallwright", "version": ">=0.2.0", "optional": true }]
```

```csharp
if (context.HasDependency("helix.wallwright")) { /* leave the wall tool alone */ }
```

- **Read the source.** All of it is on [GitHub](https://github.com/helix-dev0/meitou-mods). Mind the licence of the mod you copy from: most are GPL-3.0, the vehicle mods AGPL-3.0, Taskmaster is for noncommercial use.

The ids, versions and settings of all mods are in [mods.json](https://helix-dev0.github.io/meitou-mods/mods.json).

## For coding agents

Every page here is also a Markdown file: add `index.md` to its address. Start with one of these:

| File | What it is |
|---|---|
| [llms.txt](https://helix-dev0.github.io/meitou-mods/llms.txt) | The table of contents, with a link to every Markdown page |
| [llms-full.txt](https://helix-dev0.github.io/meitou-mods/llms-full.txt) | All guides, mod pages and settings in one file, without the API reference |
| [api/reference/index.md](https://helix-dev0.github.io/meitou-mods/api/reference/index.md) | All public types, one line each, with links |
| [api/reference.json](https://helix-dev0.github.io/meitou-mods/api/reference.json) | The whole API reference as data |
| [mods.json](https://helix-dev0.github.io/meitou-mods/mods.json) | Every mod: id, version, Meitou version, settings, keys |

To give your agent the framework's documentation, put this in your project's `AGENTS.md` or `CLAUDE.md`:

```text
The vehicle API we build on is documented at https://helix-dev0.github.io/meitou-mods/llms.txt. Read the page for the
part you work on before writing code, and look members up in https://helix-dev0.github.io/meitou-mods/api/reference/index.md
instead of guessing them.
```

Meitou's own modding API is documented in [Meitou's repository](https://github.com/VlcekM/MeitouClient/blob/master/docs/modding.md).
