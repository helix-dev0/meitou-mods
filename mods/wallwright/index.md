# Wallwright

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864080917) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/wallwright)

**Build walls without the fiddling.** Flat tops over rough ground, real curves, and ends that meet without a gap.

## What it does

- **Level:** a wall keeps one flat top over uneven ground. Where the ground falls away, a row of the same wall fills in underneath; a small gap is closed by setting the wall a little lower. Gates and towers stand upright instead of leaning with the slope.
- **Curve:** click the start, click the end, bow the wall out with the mouse, click again.
- **Join:** ends snap to walls and gates nearby and close without a gap, whichever way those were drawn. Point at the side of a tower or house and the wall ends in it, or starts there.
- **Other end:** hold the wall by its other end, or turn a started line to face the other way.
- **Ramps and stairs** made for a wall slide along it with the pointer, flush with its walkway. On a high wall, further flights are added down to the ground, all with one click.

## How to use it

Open build mode and pick any wall. The four switches are buttons beside Confirm:

- **Level**: Shift+G, on at the start
- **Curve**: Shift+U
- **Join**: Shift+N, on at the start
- **Other end**: Shift+K

The line above the panel shows what the wall costs, foundation included. The game's height keys raise and lower a level wall. A right click takes back one step of a curve.

**Tip:** place the gate first, at the height you want. A wall joined to it takes its height.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.52.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.

## Good to know

- Works with the game's walls and with walls from other mods, such as [Building Variety](https://steamcommunity.com/sharedfiles/filedetails/?id=3846561746) (the walls in the pictures).
- Only walls you draw from now on are changed. Your old ones stay as they are.
- The walls are ordinary buildings, so they stay when you remove the mod.
- If another mod already uses one of the keys, that key is left out. The buttons still work, and you can pick your own key under Settings, Controls.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.wallwright`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Level walls | Off: walls follow the ground, as in the game. Also a key and a button in build mode | On | On, off | You | `Level` |
| Curved walls | Click the start, click the end, bow the wall out with the mouse, click again | Off | On, off | You | `Curve` |
| Join walls | New walls snap to the ends of walls and gates nearby and to the sides of buildings, and ramps to any place along a wall | On | On, off | You | `Join` |

## Keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Build mode: level walls | `Shift+G` |
| Build mode: curved walls | `Shift+U` |
| Build mode: join walls | `Shift+N` |
| Build mode: hold the wall by its other end | `Shift+K` |

## Versions and other mods

- **Version:** 0.2.1, for Meitou 0.52.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.wallwright`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.2.1

2026-12-29

- **Changed:** Also runs on Meitou 0.52.0 and newer. 0.2.0 needed 0.57.0.

### 0.2.0

2026-12-29

- **New:** Walls attach to the sides of towers and houses, at either end. Point at the end of a wall itself to join it.
- **New:** Shift+K holds the wall by its other end, or turns a started line to face the other way.
- **Fixed:** A gap of up to 2 m under a level wall no longer adds a second row. The wall goes down instead.
- **Fixed:** The cost no longer stays on the screen after a cancelled wall.

### 0.1.1

2026-12-27. Corners built with 0.1.0 have to be dismantled and drawn again.

- **Fixed:** Corners no longer show a gap when a wall was drawn backwards.
- **New:** A hint after setting the end of a curve.
- **Changed:** The keys are now Shift+G, Shift+U and Shift+N, as other mods use the plain ones.

### 0.1.0

2026-12-26. First version.
