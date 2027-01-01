# Caravan Radio

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864085219) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/caravan-radio)

**Everyone hears the same song at the same time.** One radio for the whole server, with its own music for each kind of land.

## What it does

- **Four channels:** desert, plains and bones, swamp, ash and fog. Everyone who looks at the same kind of land hears the same track at the same moment.
- **Room to breathe:** a few quiet minutes between tracks, 4 to 7 by default.
- **No repeats** until every song has played.
- **/skip** in the chat ends the music for everyone.
- Regions that had no music of their own get the channel that fits best.

A track goes on when you cross a border; the next one fits the new land. If you join in the middle of a track, you hear the next one. Your Music volume slider works as always.

## What it plays

- Kenshi's own biome music, day and night, its title theme and radio songs the game never used
- [Caravan Radio Songs](https://steamcommunity.com/sharedfiles/filedetails/?id=3864126233) adds 47 songs. **Recommended.**
- [Vanilla Style Music Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=3436247219): its songs join in when that mod is on
- Track packs you make yourself: the README in the mod's folder says how

This mod contains no recordings. It plays what the game and the other mods already have.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.53.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version.

## With Vanilla Style Music Expanded

- Put Caravan Radio **above** it in the load order. Below it, both play at once.
- Turn Vanilla Style Music Expanded - Meitou Rotation **off**. It plays its own songs on each player's game.

It works in single player too, without /skip.

## Load order

- Above *Vanilla Style Music Expanded*. Below it, Expanded's music plays over the radio.
- Turn *Vanilla Style Music Expanded - Meitou Rotation* off: it plays songs of its own on each player's game.

The server's `log.txt` says when either is wrong. It also names every track as it starts.

## Track packs

A pack is a mod with a sound bank and a `caravan-radio.json` in its folder, on the server and every player's game:

    { "songs": [ { "id": "my-song", "title": "My Song", "author": "...", "licence": "CC BY 4.0", "source": "https://...",
                   "biomes": ["Dunes"], "event": "...", "seconds": 212.4 } ] }

`biomes` lists where it plays: `Dunes` (desert), `Savannah` (plains and bones), `Swamplands`, `Tarsands` (ash and fog). The bank has an event
`<event>__<biome>` for each. `tools/radio-bank` in this repository makes both files from `.ogg` files. `"needs": "<mod name>"` leaves a song out when that mod is off.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.caravan-radio`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Shortest quiet time (minutes) | Silence after a track, at least this long. | 4 | 0 to 60 | Server | `QuietMin` |
| Longest quiet time (minutes) | Silence after a track, at most this long. | 7 | 0 to 60 | Server | `QuietMax` |
| Songs (%) | How many of the tracks are whole songs; the rest are Kenshi's biome mixes. | 50 | 0 to 100 | Server | `SongShare` |
| Longest song (minutes) | Longer songs are never picked. Someone who joins during a song waits for the next track. | 8 | 1 to 30 | Server | `LongestSong` |

**More music:** set both quiet times to 0. **Only Kenshi's own mixes:** set Songs to 0.

## Commands

| Command | What it does |
|---|---|
| `/skip` | In the chat: ends the music for everyone, in every land |

## Versions and other mods

- **Version:** 0.2.0, for Meitou 0.53.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.caravan-radio`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API; songs can be added with a [track pack](#track-packs)

## Changes

### 0.2.0

2026-12-27. Update Caravan Radio Songs too.

- **New:** Music by biome. Regions without music of their own get the best fit.

### 0.1.0

2026-12-26. First version.
