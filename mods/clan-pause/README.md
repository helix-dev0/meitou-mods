# Clan pause (Meitou code mod, 0.1.3)

On a Clans server any player can pause, as in co-op. Without it only an admin can.

- Space pauses and unpauses. The HUD's pause button only pauses; Space or a speed button takes your pause back.
- The game stays paused while any connected player holds a pause; the PAUSED banner names who.
- If someone's game drops while they hold the pause, it lifts when the server notices, about 10 seconds later.
- Forcing a speed (Shift+click) stays admin-only and still overrides everyone's pause.

Built and tested against Meitou 0.50.0, with no upper limit: it also loads on later versions, but patches Meitou internals, so retest it when Meitou updates. It refuses to load on versions before 0.50.0.

## Install

1. Close the game. Unzip into `Kenshi/mods/`, so you have `Kenshi/mods/ClanPause/ClanPause.mod`.
2. Tick **ClanPause** in the Meitou launcher's Mods page.
3. The server and every player need it, in the same version. A player without it is refused.
