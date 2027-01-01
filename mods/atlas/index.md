# Atlas

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865341099) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/atlas)

**A world map worth exploring.** Zoom in five times closer than before and see every ridge, every canyon, and every town your faction has visited, building by building.

## What you get

- **5x zoom:** scroll from the whole continent down to a single town. The zoom glides instead of jumping.
- **Sharp all the way in:** ridges, dunes and riverbeds appear where the plain map turns to blur, drawn from the game's own height and colour data.
- **Buildings:** houses, town walls, gates, farms and ruins, in their real shape and place. Your own base too.
- **Fog of war:** a town's buildings appear once someone of your faction has been there.

## One map for the whole faction

Explore with friends and you fill in the map together. Whatever one of you finds, everyone in the faction has. The map is saved with the world, and whoever joins the faction later gets it too.

Adding Atlas to a game you are already playing? Towns you have explored and your own outposts are there from the start.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.52.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.

## Good to know

- The sharp picture and the buildings are for the Meitou interface. The Faithful interface gets the extra zoom.
- Markers, pins, roads and labels are the game's own, and towns you have not found stay unmarked.
- On a server, a ruin that someone repaired far away looks like a ruin until you or your squads are near it.
- The open map uses roughly 45 to 160 MB of graphics memory at 1440p. Most of it is given back shortly after you close it.
- You can remove the mod at any time. It changes nothing in the world.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.atlas`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Map zoom | How much closer the map zooms than in the plain game | 5 | 1 to 6 | You | `Zoom` |
| Buildings on the map | Show buildings, walls and ruins when the map is zoomed in | On | On, off | You | `Structures` |
| Fog of war | Show only the buildings in places someone of your faction has been to | On | On, off | You | `Fog` |

## Versions and other mods

- **Version:** 0.1.1, for Meitou 0.52.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.atlas`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.1.1

2026-12-29

- **Changed:** Also runs on Meitou 0.52.0 and newer. It needed 0.56.0 before.

### 0.1.0

2026-12-28

- **New:** Buildings, walls and ruins on the map when you zoom in.
- **New:** A fog of war your faction shares. You see buildings only where one of you has been.

### 0.0.2

2026-12-28. First version.

- **New:** The world map zooms in 5 times closer and stays sharp.
