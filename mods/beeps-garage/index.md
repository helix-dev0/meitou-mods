# Beep's Garage

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170532) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/beeps-garage)

**Early test version:** expect faults, and keep a copy of your save.

**Build your way from a wagon behind a garru to a hover speeder.** Six vehicles, put together from parts you make, buy or dig out of ruins. Works in single player and on multiplayer servers.

*The Rat, Bones, Puma and Halo come from deseven's [Mad Beep: Bugman Road](https://steamcommunity.com/sharedfiles/filedetails/?id=3851326964), changed and used under its open licence. This is not deseven's release, so please don't report its problems there.*

## The vehicles

- **Wagon:** seats 3, pulled by a garru or a bull. Needs no fuel and no garage.
- **Rat:** a scrap buggy for 2, or 4 with two standing on the back.
- **Bones:** a fast motorcycle for one.
- **Puma:** a pickup. Fit benches for 4 more, a cargo bed, or a crossbow or harpoon turret with a gunner.
- **Halo:** a buggy cut from an ancient pod. Its engine can only be found.
- **Speeder:** a hover bike for one, the fastest and the hardest to get.

## How you get one

- **Research it.** Each vehicle follows from the one before.
- **Make the parts** at a Weapon Smith or a Robotics Bench. Shops sell some of them now and then.
- **Build a Garage** for everything but the wagon. Set the frame down inside and fit the parts from the vehicle's window. A parts storage keeps the rest. Damaged vehicles parked at the Garage slowly repair themselves.
- **Search the ruins.** The ancient engine and the hover unit can't be made or bought.

Engines burn the game's own Fuel. A wrecked vehicle leaves damaged parts that you can repair.

## Lost and stolen

In multiplayer, other clans and bandits who dislike you can take a vehicle nobody is guarding. Bandits hide it near their base or a ruin and strip it bit by bit. Your map shows where it was last seen, and rumours tell you roughly where it is now. Go and get it back.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.61.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **[Vehicle Framework MP](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170120),** loaded above this mod.
- **Multiplayer:** the server and every player need both, in the same versions.
- Optional: [Hand Cart](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170292). With it, the cart's research comes first.

## Good to know

- NPCs don't drive.
- The speeder glides over bumps, but not over trees, boulders and cliffs. Hitting one wrecks it and throws you off.
- The Garage is big: about 42 by 60 m.
- Server settings: bandit theft on or off, how long until a looted ruin has its part again, how fast garages repair, and how often rumours come. [What each one does](https://helix-dev0.github.io/meitou-mods/mods/beeps-garage/#settings).
- English only.

## Credits

The Rat, Bones, Puma and Halo, their models, pictures and design, are deseven's, from Mad Beep, used under the GNU AGPL v3. Mad Beep has many more vehicles. The wagon's shafts follow mightybush3's harness mod. The wagon and the speeder are my own.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `BeepsGarage`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Bandits can steal vehicles | In multiplayer bandits nearby may take a vehicle nobody looks after, and strip it at their lair | On | On, off | Server | `BanditsSteal` |
| Days until a key part is back | An Ancient engine or hover unit taken out of its ruin is there again after this many game days | 60 | 0 to 180 | Server | `KeyPartDays` |
| Hours between rumours of a stolen vehicle | Game hours, counted while a player of the owners is connected. 0: no rumours | 24 | 0 to 240 | Server | `RumourHours` |
| Hours a garage takes to repair a vehicle | Game hours from nearly wrecked to whole, while it stands in or beside your clan's Garage. 0: garages repair nothing | 24 | 0 to 240 | Server | `GarageRepairHours` |

How vehicles are stolen and guarded is set in [Vehicle Framework MP](https://helix-dev0.github.io/meitou-mods/mods/vehicle-framework-mp/#settings), which this mod runs on.

## Versions and other mods

- **Version:** 0.1.0, for Meitou 0.61.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `BeepsGarage`
- **Needs:** [Vehicle Framework MP](https://helix-dev0.github.io/meitou-mods/mods/vehicle-framework-mp/) from 0.2.0, below 0.3.0, above this mod in the load order
- **For other mods:** it has no API

## Changes

### 0.1.0

2027-01-01. First version, for testing.

- **New:** A wagon pulled by a garru or a bull, no fuel needed.
- **New:** The Rat, Puma and Halo cars and the Bones motorcycle, from deseven's Mad Beep.
- **New:** A hover speeder, the fastest and the hardest to get.
- **New:** A Garage to put them together in. Damaged vehicles parked there slowly repair themselves.
- **New:** Bandits and other clans can steal a vehicle nobody guards, and you can get it back.
