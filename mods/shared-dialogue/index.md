# Shared Dialogue

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864053668) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/shared-dialogue)

**When one of you talks, everyone hears it.** On Clans servers the whole clan sees a member's conversation, wherever they are, so nobody misses the story.

## Who it's for

**Friends who play as one clan on their own private server**, in Meitou's Clans game mode. You explore together, so you want to follow the story together: who is being recruited, what the guard wants, which answer your friend is about to pick.

**Not made for large clans or big public servers.** There it would be chaos: every member's conversations open for the whole clan, and each one pauses the world for everyone, other clans included. The server can turn the pause off, but not the sharing.

## What it does

- Your clan sees the same conversation window. **Only the one who talks picks the replies**; for the others they are dimmed, and the pick shows above the next line.
- Your camera goes to the conversation and comes back when it ends.
- The world stands still meanwhile, so nobody dies while you read. After 2 minutes without a reply it goes on.
- When somebody walks up to a private squad, the player who controls that squad answers.
- Close the window to leave early. That changes nothing for the others.

## It stays out of your way

- **Shopping stays your own.** A conversation that can still end in a sale or with a plastic surgeon's new face isn't shared and doesn't stop the world.
- While you trade, build, type or edit a character, the conversation waits until you are done.
- Your own conversation always comes first.
- Other clans see nothing.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.53.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.shared-dialogue`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Pause during conversations | The world stands still while a clan member talks to someone | On | On, off | Server | `Pause` |
| Resume after minutes without a reply | 0 waits until the conversation ends | 2 | 0 to 60 | Server | `ResumeMinutes` |
| Move my camera to the conversation | When a clanmate talks to someone; it returns when the conversation closes | On | On, off | You | `MoveCamera` |

**On a server with several clans** think about switching the pause off: every conversation stops the world for everyone.

## Versions and other mods

- **Version:** 0.1.5, for Meitou 0.53.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.shared-dialogue`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.1.5

2026-12-30

- **Fixed:** Runs on Meitou 0.60.0 too, where 0.1.4 stopped the game.

### 0.1.4

2026-12-29

- **Changed:** Also runs on Meitou 0.53.0 and newer. It needed 0.56.0 before.

### 0.1.3

2026-12-28

- **Changed:** Conversations with plastic surgeons are no longer shared and do not pause the world.

### 0.1.2

2026-12-27

- **Fixed:** When an NPC walks up to a character of a private squad, the player who controls that squad answers, not whoever has the nearest camera.
- **Changed:** Conversations about shopping are not shared and do not pause the world.

### 0.1.0

2026-12-26. First version.
