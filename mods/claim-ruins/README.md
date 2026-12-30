# Claim ruins (Meitou code mod, 0.2.4)

Claim an abandoned ruin for your clan: click any building in it and press **Claim** in its panel. It is free, for any player. A character of
yours must be near, and nobody but players may be in the ruin (passers-by count). If it can't be claimed, a message says why.

Every building in it becomes the clan's, walls and gate included:

- Ruined buildings and the gate are repaired with Build and materials, like a bought ruin. Nothing is repaired for free.
- The ruin is the clan's own outpost and keeps its name: the clan can build on open ground inside it, other clans can't, and raids can target it.
- Claims and repairs are saved with the world.

Needs Meitou 0.56.0 or later, with no upper limit: it patches Meitou internals, so retest it when Meitou updates.

## Admin commands (server console or RCON)

For undoing a claim, or claiming for somebody else.

| Command | What it does |
|---|---|
| `claimruin <town> --list` | Lists the ruin's buildings, their owner and state, and whether it can be claimed. Changes nothing. |
| `claimruin <town> <player or clan>` | Gives the ruin to that clan. |
| `claimruin <town> <player or clan> --force` | The same, even if someone is living in it or no player is near enough to tell. |
| `unclaimruin <town>` | Gives it back to its old faction. **What was repaired there is a ruin again, and the materials are gone.** |

`<town>` is a name in quotes (`"Ruined Holy Outpost"`) or its number from `towns`. Some ruins share a name; the command then asks for the number.

Refused, with the reason: a town that isn't a ruin, a ruin another clan holds or has built in, and (without `--force`) one with anybody but players in it.
Passers-by count too. `unclaimruin` is refused while players' own buildings stand there: dismantle them first.

## Install

1. Close the game. Unzip into `Kenshi/mods/`, so you have `Kenshi/mods/ClaimRuins/ClaimRuins.mod`.
2. Tick **ClaimRuins** in the Meitou launcher's Mods page.
3. The server and every player need it, in the same version. A player without it is refused.

## Removing it

Run `unclaimruin` on every claimed ruin first. Without that the world still loads, but the walls and whatever wasn't repaired go back to the old faction, while
the clan keeps the buildings it repaired.
