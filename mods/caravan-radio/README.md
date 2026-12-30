# Caravan Radio

One radio for everyone on a Meitou server, with its own music for each kind of land. Everyone who looks at the same kind of land hears the same track at
the same moment, then a few quiet minutes, then the next.

- **What plays:** Kenshi's biome music in full mixes (day and night), Kenshi's title theme and its unused radio songs, and, when *Vanilla Style Music
  Expanded* is on, its songs. *Caravan Radio Songs* adds 47 more. Half mixes, half songs. No song comes again before all have played.
- **Where:** Kenshi's four kinds of music: desert, plains and bones, swamp, ash and fog. 25 regions had none and get the one that fits best. A track that
  plays goes on when you cross a border; the next one fits the new land.
- **`/skip`** in the chat ends the music for everyone, in every land; the chat says who skipped what. When nothing plays anywhere it does nothing.
- **Joining:** you hear the next track, not the one that is playing.
- Pause and game speed don't touch the music. The Music volume slider works as always; the title screen keeps its theme.
- **Server settings** (Settings, Mods): shortest and longest quiet time (4 and 7 minutes), share of songs (50%), longest song (8 minutes).
- In a single-player game it plays the same way, without `/skip`.

The server and every player need the same build; a player with another one is refused.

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

## How it works

The bank answers the game's own music events with nothing and holds one event per track, made of recordings the game and Expanded already have; no
recording is in this mod. The server picks a track for each kind of land and posts all four at once, which Meitou sends to every player. Each event
starts only on a game whose own `Biomes` switch, which follows the camera, has that value. `CaravanRadio.mod` sets the `music` field of the 25 regions. `/skip` patches one Meitou method
(`HubChat.Receive`) and uses three more of its names; when a release changes them the log says so and the radio plays on without `/skip`. Rebuild and
test it on every Meitou release.
