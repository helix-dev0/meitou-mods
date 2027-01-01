# Bounty Board

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865437073) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/bounty-board)

**Read a wanted poster, or run into someone with a price on their head, and they go into your clan's bounty board, a notebook of who you are hunting.** It holds only what posters say and what your clan has seen for itself, so finding them is still up to you.

## What it does

- **Read posters:** right click a wanted poster in your character's inventory, with no shop or container open. You keep the poster.
- **People you run into:** anyone with a bounty that one of you sees goes on the board, no poster needed. Named characters stay. Bandits and other ordinary people are listed below them, highest reward first (20 at most), and drop off when they die, lose their bounty, or a day after you last saw them.
- **One board per clan:** everyone in the clan sees the same list. Other clans don't.
- **Before you find them:** the name, the printed reward, and where the poster says they are, if it says at all.
- **Once one of you has seen them:** the real reward, who pays it, where they were last seen, and a flag on the map at that spot.
- **No cheating:** the flag doesn't follow them out of sight, and someone who dies far away stays Wanted until you find out.

## How to use it

- Open the board with the **BNTY** button, near MAP and WIKI, or press **Ctrl+B**.
- Click a row to read its poster and see where to hand them in, and what they pay alive or dead.
- The **Pin** box shows or hides the flag. Named targets get one by themselves; for ordinary people, tick it.
- **x** takes a line off the board. A named target comes back when you read their poster; an ordinary person stays off.
- On the map, point at a flag to see who it is. Grey means dead or captured.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.54.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version. It works in single player too.
- The window needs the Meitou interface, not the Faithful one.

## Good to know

- Posters are not always right. The real reward can be higher or lower than the printed one.
- Players' characters are never listed, so the board can't be used to track anyone.
- In a big crowd your characters can miss someone.
- 'Four-Teeth' Milton and the Butcher of Black Scratch have posters but are not in the game, so their lines never change.
- The board covers the game's own posters. It ignores new ones from other mods.
- You can remove the mod at any time. Your save still loads.

## Settings

Nothing to set.

## Keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Bounty Board | `Ctrl+B` |

## Commands

| Command | What it does |
|---|---|
| `bounty` | Lists your clan's bounties |
| `bounty pin <line>` | Shows its flag on the map; `unpin` hides it |
| `bounty remove <line>` | Takes it off the board |

## Versions and other mods

- **Version:** 0.3.1, for Meitou 0.54.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.bounty-board`
- **For other mods:** it has no API

## Changes

### 0.3.1

2026-12-29

- **Changed:** Also runs on Meitou 0.54.0 and newer. It needed 0.56.0 before.

### 0.3.0

2026-12-28

- **New:** Anyone with a bounty that your clan sees goes on the board, no poster needed.
- **New:** Click a line to see where to hand them in.
- **Changed:** Named characters stay on the board. Ordinary people are listed by reward and drop off a day after you last saw them.
- **Changed:** King Gurgler keeps his trophy value.

### 0.2.0

2026-12-28. First version on the Workshop.
