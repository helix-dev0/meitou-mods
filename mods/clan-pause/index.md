# Clan Pause

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861764507) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/clan-pause)

**Pausing for everyone, not just the admin.** On a Clans server only an admin can pause. With this mod any player can, as in co-op.

## How it works

- **Space** pauses and unpauses. The pause button on the HUD only pauses; Space or a speed button takes your pause back.
- The PAUSED banner says who paused.
- The game stays paused while any connected player holds a pause.
- If somebody's game drops while they hold the pause, it lifts by itself after about 10 seconds.
- Forcing a speed (Shift+click) is still for admins only, and overrides everyone's pause.

Nothing to set up.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.50.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.

**A tip for server owners:** anyone who joins can stop the game for everybody. It is made for friends, not for open public servers.

## Settings

Nothing to set.

## Versions and other mods

- **Version:** 0.1.3, for Meitou 0.50.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.clan-pause`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.1.3

2026-12-26

- **Changed:** Runs on Meitou 0.50 and newer.
