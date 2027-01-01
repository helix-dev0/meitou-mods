# Meitou mods

Code mods for [Meitou](https://github.com/VlcekM/MeitouClient), the open-source rebuild of Kenshi's engine. Most are made for playing together on a server.

**[Website: every mod, its settings, and the API docs](https://helix-dev0.github.io/meitou-mods/)** (for coding agents: [llms.txt](https://helix-dev0.github.io/meitou-mods/llms.txt))

| Mod | What it does | Version | Meitou from | Install on | Get it |
|---|---|---|---|---|---|
| [Atlas](mods/atlas) | Detailed World Map with Buildings and Fog of War | 0.1.1 | 0.52.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865341099) |
| [Beep's Garage](mods/beeps-garage) | Wagons, Cars and a Hover Speeder (early test version) | 0.1.0 | 0.61.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170532) |
| [Bounty Board](mods/bounty-board) | Wanted Posters That Lead Somewhere | 0.3.1 | 0.54.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865437073) |
| [Caravan Radio](mods/caravan-radio) | Synced Music for Your Server | 0.2.0 | 0.53.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864085219) |
| [Caravan Radio Songs](mods/caravan-radio-songs) | 47 Track Pack | 0.2.0 | 0.53.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864126233) |
| [Claim Ruins](mods/claim-ruins) | Make an Abandoned Ruin Your Outpost | 0.3.0 | 0.56.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3862733310) |
| [Clan Pause](mods/clan-pause) | Any Player Can Pause | 0.1.3 | 0.50.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861764507) |
| [Direct Control MP](mods/direct-control-mp) | WASD Movement for Multiplayer | 0.2.3 | 0.52.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865401575) |
| [Taskmaster](mods/foreman) | Base Work and Outfits | 0.4.2 | 0.53.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865450097) |
| [Hand Cart](mods/hand-cart) | Pull Your Loot Home (early test version) | 0.2.0 | 0.61.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170292) |
| [Latchkey](mods/latchkey) | Your people unlock, pass and relock your own gates | 0.1.3 | 0.53.0 | server only | [release](../../releases) |
| [Loudmouths](mods/loudmouths) | Voiced Speech Bubbles | 0.1.0 | 0.53.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866137707) |
| [Party](mods/party) | Clan HUD and Squad Control | 0.4.6 | 0.52.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861778571) |
| [Glizzmo](mods/plumbline) | Flat, Easy Building Placement | 0.1.1 | 0.52.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867538165) |
| [Shared Dialogue](mods/shared-dialogue) | Conversations for the Whole Clan | 0.1.5 | 0.53.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864053668) |
| [Stockroom](mods/stockroom) | Outpost Stock and Production | 0.1.1 | 0.53.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867525057) |
| [Vehicle Framework MP](mods/vehicle-framework-mp) | Vehicles for Multiplayer (early test version) | 0.2.0 | 0.61.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3868170120) |
| [Wallwright](mods/wallwright) | Level, Curved and Joined Walls | 0.2.1 | 0.52.0 | server and players | [Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864080917) |

## Install

Subscribe on the Workshop, or download a mod's zip from [Releases](../../releases) and unzip it into `Kenshi/mods/`. Tick it on the Mods page of the Meitou launcher. On a
server, everyone needs the same version of a mod. **Latchkey** is a server plugin: it goes into the server's `data/plugins/`, and players install nothing.

## Build

You need the .NET 11 SDK, Python 3 and, installed by the Meitou launcher, the Meitou version in the table. Then:

    tools/package.sh party      # mods/party/dist/Party/ and its zip

Elsewhere than on Linux, or for another version, set `MeitouDir` to the folder with Meitou's DLLs and `MeitouVersion` to its version. Caravan Radio Songs has a `build.py` of
its own, which downloads the songs.

**The vehicle mods** compile against Vehicle Framework MP, so build that first, with the folder of Meitou 0.61.0 or newer:

    MEITOU_GAME_DIR=~/.local/share/Meitou/versions/0.61.0 mods/vehicle-framework-mp/build.sh build
    tools/package.sh hand-cart

Each mod's folder has its `README.md`, its source in `src/` and its Workshop page in `workshop/`. Comments that name a file under `docs/` mean Meitou's own repository.

## Problems and ideas

Open an issue, with the mod's version, your Meitou version and the lines about the mod in Meitou's `log.txt`.

## Licence

GPL-3.0 (`LICENSE`), except:

- **Taskmaster** (`mods/foreman`): PolyForm Noncommercial 1.0.0, because it is adapted from two mods by Sivert Gullberg Hansen. See its
  [credits](mods/foreman/assets/CREDITS.md) and [licence](mods/foreman/assets/LICENSE-sivert-io.md).
- **Vehicle Framework MP, Hand Cart and Beep's Garage**: AGPL-3.0, in their folders. Vehicle Framework MP is a modified version of
  [deseven's Vehicle Framework](https://github.com/deseven/MeitouVehicleFramework), and Beep's Garage uses vehicles from deseven's
  [Mad Beep](https://github.com/deseven/MeitouMadBeep). Neither is deseven's release.
- **The voices** of Loudmouths (`mods/loudmouths/assets/voices.pak`): AI-made with Fish Audio, for noncommercial use only.
- **The songs** of Caravan Radio Songs: each under its own Creative Commons licence, listed in its [README](mods/caravan-radio-songs).

Direct Control MP is a changed version of dxseba's Direct Control Port, itself a port of smokefoolius' Direct Control, GPL-3.0. Kenshi belongs to Lo-Fi Games.
