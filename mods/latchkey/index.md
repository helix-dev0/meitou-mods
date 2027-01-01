# Latchkey

[Download](https://github.com/helix-dev0/meitou-mods/releases) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/latchkey)

Your people work your own gates. A clan's characters walk up to their clan's locked gate, unlock and open it, go through, and it shuts and locks again behind the last of them, on orders and on jobs alike. For **Meitou 0.53.0 or newer**; only the server needs it, players install nothing.

- **Raids:** a gate never opens while an enemy is within 50 m, and an open one shuts at once when one comes near. Someone you ordered through waits at the gate, and you are told once; workers go through once it is safe.
- **Opened by hand:** it stays open until an enemy comes near, then shuts and locks, and stays shut. Opened by hand with an enemy already near, it shuts once one of yours is through, or after 15 seconds.
- **Someone standing in the gateway:** the gate waits up to a minute for them, then shuts and locks.
- **Leave a gate alone:** set it to unlocked in its own window (Unlock Doors).

## Known limits

- Meitou does not let the corpse jobs and scavenging pick a body on the other side of a shut gate, so those jobs do not open it.
- Animals cannot work a lock. They go through when someone opens it; one ordered through on its own is not let through.
- Jobs more than about 650 m away are never picked up. That is the game's own rule. An engineer who picks a building that turns out to be too far once
  they are at the gate goes back to other work, and leaves the buildings too far from that gate alone for 5 minutes.

## Settings

In the server's [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file), under `helix.latchkey`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Your people work your gates | Off: gates behave as in the plain game | On | On, off | Server | `Enabled` |
| Raid distance (m) | A gate stays shut while an enemy is this near to it | 50 | 10 to 200 | Server | `RaidMetres` |
| Closing delay (s) | How long a gate waits after the last of your people is through | 3 | 0 to 30 | Server | `ClearSeconds` |

On a server these can only be set in the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file), because players don't have this mod. In a game of your own they are on the Mods page.

## Versions and other mods

- **Version:** 0.1.3, for Meitou 0.53.0 or newer
- **Install on:** the server. Players need nothing
- **Mod id:** `helix.latchkey`
- **For other mods:** it has no API

## Changes

### 0.1.3

2026-12-30

- **Fixed:** A gate shuts after 60 seconds even when someone is standing in it. People still walking through keep it open.

### 0.1.2

2026-12-28

- **Fixed:** Engineers no longer walk back and forth between your base and the gate because of a damaged building that is too far away.

### 0.1.1

2026-12-27

- **Fixed:** Your people no longer get stuck at your gate after an enemy scares them off. Once it is safe, they go on with what they were doing.
- **Changed:** Works with Meitou 0.54.0.

### 0.1.0

2026-12-27. First version.
