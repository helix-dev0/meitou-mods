# Latchkey

Your people work your own gates. A clan's characters walk up to their clan's locked gate, unlock and open it, go through, and it shuts and locks again behind the last of them, on orders and on jobs alike. For **Meitou 0.53.0 or newer**; only the server needs it, players install nothing.

- **Raids:** a gate never opens while an enemy is within 50 m, and an open one shuts at once when one comes near. Someone you ordered through waits at the gate, and you are told once; workers go through once it is safe.
- **Opened by hand:** it stays open until an enemy comes near, then shuts and locks, and stays shut. Opened by hand with an enemy already near, it shuts once one of yours is through, or after 15 seconds.
- **Someone standing in the gateway:** the gate waits up to a minute for them, then shuts and locks.
- **Leave a gate alone:** set it to unlocked in its own window (Unlock Doors).

Settings (the server's settings file; Mods page in a game of your own): on or off, raid distance (50 m), closing delay (3 s).

## Known limits

- Meitou does not let the corpse jobs and scavenging pick a body on the other side of a shut gate, so those jobs do not open it.
- Animals cannot work a lock. They go through when someone opens it; one ordered through on its own is not let through.
- Jobs more than about 650 m away are never picked up. That is the game's own rule. An engineer who picks a building that turns out to be too far once
  they are at the gate goes back to other work, and leaves the buildings too far from that gate alone for 5 minutes.

## For developers

Reaches a few internals of `Meitou.Simulation` through the `MeitouPublicized` reference package, no Harmony. The one member that differs between 0.53.0 and
0.54.0 is looked up by name (`src/DoorWay.cs`). Test it on every Meitou release.
