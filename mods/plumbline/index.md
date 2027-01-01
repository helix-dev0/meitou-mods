# Glizzmo

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867538165) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/plumbline)

**Put things down and move them without fiddling with height and tilt.** Pieces find the ground or the floor by themselves, and Shift + mouse wheel turns them.

## What it does

- **New pieces sit right:** a piece stays on the ground or floor under your cursor. A bump you passed on the way no longer leaves it hanging in the air.
- **Moving follows the ground:** drag the centre of the gizmo, or one of its flat arrows, and the piece keeps to the ground and its slope while you drag.
- **From floor to floor:** hold the centre of the gizmo and press PageUp or PageDown, and the piece comes along. Furniture can be dragged out of a building, or into another one.
- **Shift + mouse wheel** turns a new, a selected or a dragged piece by 15 degrees a notch. The camera does not zoom meanwhile.

## Level or flush

- **Level:** buildings, and tall or walkable things such as wind generators, silos, towers, statues, lamp and torch posts, walkways and platforms. On a steep spot they lean only as far as the game needs to accept them.
- **Flush with the slope:** everything low or small, such as storage boxes, campfires, mines and farms.
- **Your choice:** the button left of the Confirm panel, or **Shift+L**, switches the piece in hand.

You can still raise a piece by hand. It keeps that height above the ground when you move it.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.52.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.
- The gizmo and the button belong to the Meitou interface. With the Faithful one you still get the help with new pieces, Shift + wheel and Shift+L.

## Good to know

- It moves what the game lets you move: furniture and outdoor pieces, not finished houses.
- A piece you raised in an earlier session comes down to the ground the first time you drag it, because the game does not save that height.
- Shift no longer slows down the centre of the gizmo, since it now turns the piece. The Precision button still does.
- Walls, turrets and pieces that snap onto others are left as they are. For walls there is [Wallwright](https://steamcommunity.com/sharedfiles/filedetails/?id=3864080917), and the two work together.
- Everything you build is an ordinary building, so it stays when you remove the mod.
- You can turn it off under Settings, Mods, and change the key under Settings, Controls.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.plumbline`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Flat placing | New and moved pieces sit flat on the ground or floor, and Shift+scroll turns them. Off: build mode as in the game | On | On, off | You | `Enabled` |

## Keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Build mode: level or flush | `Shift+L` |

## Commands

| Command | What it does |
|---|---|
| `glizzmo-classes [name]` | Lists every piece you can build and how it stands: level, flush or the game's own way |

## Versions and other mods

- **Version:** 0.1.1, for Meitou 0.52.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.plumbline`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.1.1

2027-01-01. A new name. Tick Glizzmo on the Mods page; your settings and keys carry over.

- **Changed:** The mod is now called Glizzmo, it was Plumbline. The console command `plumbline-classes` is now `glizzmo-classes`. Nothing else changes.

### 0.1.0

2026-12-31. First version.

- **New:** Pieces find the ground or the floor by themselves, while you place them and while you drag them.
- **New:** Shift + mouse wheel turns a piece by 15 degrees a notch.
- **New:** Shift+L switches the piece in hand between level and flush with the slope.
