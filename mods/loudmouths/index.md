# Loudmouths

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866137707) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/loudmouths)

**Kenshi's speech bubbles, spoken out loud by the people who say them.** Threats, taunts, whining and a lot of swearing, in rough and silly voices. And yes, fogmen go REEEEE. Only the bubbles over people's heads are voiced, not the conversation window.

## How it sounds

- **Up close only:** voices sit just above the noise of the fight and fade as you zoom out, like the game's own fighting sounds.
- **Follows the game speed:** at 2x they talk twice as fast and twice as high. Above 2x they keep quiet. Pause holds them mid-word.
- **Walls count:** inside a building a voice echoes. Through a wall it is dull and quiet.
- **Everyone has their own voice:** several voices each for human men, human women and Shek men, all a little higher or lower from person to person. The same bandit sounds the same to every player.
- **No wall of noise:** at most four talk at once, the nearest first.

## Done so far

This is an early version. Many bubbles are still silent, most of all in towns. These people talk now:

- **Dust bandits and starving bandits:** about 830 fight lines in over 6,000 recordings.
- **Fogmen:** their scream. In Kenshi they only scream around a prisoner on a pole, not in a normal fight.
- **Other humans and Shek men,** when they happen to say one of those lines.

## Still to do

All other lines are silent for now. Next on the list:

- **The rest of the bandits' lines,** such as hold-ups and getting up after a fight: about 1,000 lines.
- **People around the Hub,** such as drifters and mercenaries: about 8,000 lines.
- **Hivers, skin bandits and Shek women:** their voices are picked, their lines are not recorded yet.
- **Skeletons:** still looking for the right voice.
- **Talk outside of fights,** such as small talk, after the shouting is done.

Tell me in the comments who you want to hear first.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.53.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version. Each player hears the voices from their own camera and can turn them off.

## Good to know

- Player characters never speak, neither yours nor other players'.
- The swearing is spoken as Kenshi wrote it. Nothing is censored.
- Some lines have words the game swaps in, so now and then a voice says a slightly different word than the bubble.
- It changes nothing in the world and saves nothing. You can add or remove it at any time.

## Credits

**The voices are AI-made. Built with Fish Audio** (Drama 3), acting in invented voices made with VoxCPM2 and Qwen3-TTS. No real person's voice was copied. Free, noncommercial fan work. The lines are Kenshi's own, by Lo-Fi Games.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.loudmouths`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Voices | Enemies say their lines out loud. | On | On, off | You | `Enabled` |
| Volume (%) | On top of the game's own effects volume. | 100 | 0 to 200 | You | `Volume` |

## Versions and other mods

- **Version:** 0.1.0, for Meitou 0.53.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.loudmouths`
- **For other mods:** it has no API

## Changes

### 0.1.0

2026-12-30. First version.

- **New:** Dust bandits, starving bandits and fogmen say their lines out loud.
