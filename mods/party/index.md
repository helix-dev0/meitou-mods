# Party

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861778571) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/party)

**See how your friends are doing, and decide who controls your squads.** A small party window for Clans servers that looks like part of the game.

## The party window

- Every clanmate who is online, with portrait, status and health
- **Click** one to see their health and stats
- **Double click** to follow them with the camera. Double click again, or move the camera, to stop.
- **>>** has your selected characters walk after them, with the game's own Follow order
- The arrow below a clanmate opens the rest of their squad

Drag the window by its title, or collapse it with the arrow: the title then shows who is in trouble. **Ctrl+P** shows and hides it. Nothing in it gives orders to a clanmate's characters.

## Squad settings (the cog)

- **Private:** only you control the squad, and it leaves the world when you log off
- **Shared:** the whole clan controls it, and it stays while anyone is on
- Or tick the clanmates who may control it
- **Set as main:** the character your clanmates see for you

The clan's owner has to follow these lists too. Without the mod, Meitou lets the owner control every squad.

## Tidier squad bar

The squad bar shows only the squads you control. A setting brings the others back.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.52.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.

## Good to know

- Works in both the Meitou and the classic interface. In the Meitou one it uses your theme and scale, and the HUD editor can move it.
- Made for servers in Clans mode.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.party`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Show the party window | Also: Ctrl+P | On | On, off | You | `Open` |
| Collapse it to its title | - | Off | On, off | You | `Collapsed` |
| Squad bar: also show clanmates' private squads | Off: only the squads you control. The party window shows your clanmates either way | Off | On, off | You | `OthersTabs` |
| Window place, across | The classic interface's window; set by dragging it | 0 | -4000 to 4000 | You | `X` |
| Window place, down | The classic interface's window; set by dragging it | 0 | -4000 to 4000 | You | `Y` |

## Keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Party window | `Ctrl+P` |

## Commands

| Command | What it does |
|---|---|
| `party` | Lists the clan and its squads |
| `party window` | Opens or closes the window |
| `party private <squad>` | Makes a squad private; `shared` shares it |

## Versions and other mods

- **Version:** 0.4.6, for Meitou 0.52.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.party`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.4.6

2026-12-31. Private squads stay private on newer Meitou.

- **Fixed:** A Leader can use Meitou's own ticks only on a squad they control.
- **Fixed:** Your private squad leaves the world when you log off, even if one of the clan owner's characters is in it.

### 0.4.5

2026-12-30. For clans of three or more.

- **Fixed:** The owner no longer loses a squad by ticking or unticking someone else in Meitou's own Squads tab.
- **Fixed:** A clanmate's private squad stays private.

### 0.4.4

2026-12-30

- **Fixed:** Following a clanmate works on Meitou 0.60.0 too.

### 0.4.3

2026-12-30

- **Fixed:** If the clan's owner steps back from a squad in Meitou's own Squads tab, the party window shows it.
- **Fixed:** A clanmate can then give the squad back with Shared or the owner's tick.

### 0.4.2

2026-12-29

- **Changed:** Also runs on Meitou 0.52.0 and newer. It needed 0.56.0 before.

### 0.4.1

2026-12-28

- **Changed:** The button now reads PRTY, so it fits.

### 0.4.0

2026-12-27

- **New:** A >> button beside each clanmate has the characters you selected follow them.
- **Fixed:** The scrollbar of a long list works again.

### 0.3.2

2026-12-26

- **Fixed:** The party dock is back on Meitou 0.51 and 0.52.
