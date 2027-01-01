# Claim Ruins

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3862733310) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/claim-ruins)

**Move into a ruin instead of building beside it.** Click a building in an abandoned ruin, press Claim, and the whole place is your clan's, walls and gate included.

## How it works

1. Bring a character to a ruin where nobody lives any more.
1. Click any building in it and press **Claim**. It is free, and any player can do it.
1. Repair the ruined buildings and the gate with Build and materials.

If a ruin can't be claimed, a message says why. Passers-by count as somebody living there, so wait until they are gone or make them go.

## What you get

- Every building in the ruin belongs to your clan
- You can build on the open ground inside it, as at your own outpost. Other clans can't.
- Claims and repairs are saved with the world
- **Raids can target it**, like any outpost

## Ruins with good loot stay open to everyone

Chests in a claimed ruin don't refill. So ruins with unique items (AI Cores, science books, the best gear), special maps or documents can't be claimed unless you change it. That leaves 48 of the 111 ruins for you to live in.

Two settings on the Mods page. In multiplayer the server's values count for everyone.

- **Ruins that can't be claimed**: all good loot (default), unique loot only, or nothing.
- **Most ruins per clan**: no limit by default.

## For server admins

On the server console or by RCON, to undo a claim or claim for somebody else:

- **claimruin <town> --list**: the buildings, their owner and state. Changes nothing.
- **claimruin <town> <player or clan>**: gives the ruin to that clan. Add --force if somebody lives in it or the settings protect it.
- **unclaimruin <town>**: gives it back to its old faction. What was repaired is a ruin again. Refused while the ruin is a Fiefdom town: turn that off first.

Put a name with spaces in quotes, or use the town's number from the towns command.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.56.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.

## Before you remove the mod

Run unclaimruin on every claimed ruin first. Otherwise the walls and whatever wasn't repaired go back to the old faction, while your clan keeps the buildings it repaired.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.claim-ruins`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Ruins that can't be claimed | A claimed ruin's chests don't refill. Good loot: unique items (AI Cores, science books, the best gear), special maps and documents | All good loot | All good loot, Unique loot only, Nothing | Server | `Protected` |
| Most ruins per clan | 0: no limit. A clan that holds more already keeps them | 0 | 0 to 20 | Server | `MostPerClan` |

**Which to choose:** *All good loot* keeps every ruin that is worth looting open to all clans. *Unique loot only* lets clans claim more, and still protects what exists once. *Nothing* is for a server of friends.

## Versions and other mods

- **Version:** 0.3.0, for Meitou 0.56.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.claim-ruins`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.3.0

2026-12-30

- **New:** Ruins with good loot can no longer be claimed, unless the server's settings allow it.
- **New:** A server setting for the most ruins one clan can claim.
- **Changed:** The claim box now says that chests won't refill.
- **Changed:** The unclaimruin command is refused while the ruin is a Fiefdom town.

### 0.2.4

2026-12-29

- **Fixed:** A ruin given back with unclaimruin stays given back after a restart.

### 0.2.3

2026-12-27

- **Changed:** Works with Meitou 0.54.0.

### 0.2.2

2026-12-26

- **Changed:** Runs on Meitou 0.50 and newer.
