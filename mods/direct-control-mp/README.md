# Direct Control (MP)

A fork of dxseba's **[Meitou Client] Direct Control Port** (Workshop 3845650498, itself a port of smokefoolius' *Direct Control
(Re_Kenshi)* 1.5.1; GPLv3, see `LICENSE`) that works on a Meitou **multiplayer server**. Controls, settings and single-player behaviour are
the original's: Shift+V drives the selected character with WASD, Shift+X cycles walk speed, Shift+O first person, U over the shoulder. The
upstream README is in `src/UPSTREAM-README.md`.

## Why the original fails in multiplayer

On a joined player's game the original says "Direct Control is off: your character cannot be controlled." at once, because:

1. It reads the session as a single player's `WorldSession` (`Core/HostAccess.cs`); a joined player's is a `ReplicaSession`, so it found no
   snapshot and switched itself off on the next control tick.
2. Its five commands were never registered as networked commands, so they never left the player's machine.
3. Its simulation side kept **one** controlled character for the whole world, so a server could not tell its players apart.

## What the fork changes

- `ControlSystem` keeps one `Driver` per seat; each command goes to the driver of the seat Meitou stamped on it (never taken from the payload).
- The commands are registered with `RegisterCommand` (API 9). The server takes one only if the seat may order that character, as Meitou's own
  `PlayerSeat.MayOrder`: a player character of the seat's faction in a squad its control list allows (seat 0: any squad of its faction). Every
  value must be inside its own row's range on the settings page (no faster-than-menu walking).
- Every tick the server lets go of a character whose player left (seat away) or lost control of the squad. One character has one driver: a second
  player taking it ends the first one's control, and only taking it again (not a settings change or Z) gets it back.
- Letting go always stops the character, whoever or whatever ended the drive: also on the game's way round a wall, after a quick reconnect, and
  after a frozen offline return (the stop then waits for the first tick the character is back). A held block's Block order ends with it; the
  weapon put aside by a swap and the dodge cooldown stay with the character.
- Your characters are those of your own clan. Another clan's are never picked by the camera's aim unless the clans are at war.
- The per-driver state the client draws (perfect-block glow, stuck) goes to joined players as a snapshot extra (`RegisterSnapshotExtra`).
- A player's game turns direct control off with a notice when the server has not driven the character for that player for 2 s of running
  game time: "another player is driving this character, or you may not control its squad". A reconnect starts with it off.
- Joined games use their own session's walkability for the over-the-shoulder camera.
- `dc` console command (test and diagnosis): `dc on [c:slot.gen] [force]`, `dc look <c:slot.gen>`, `dc walk <forward> <right>`, `dc off`, `dc state`, `dc squads`,
  `dc control <squad id> <seat> on|off`, `dc manual on|off`, `dc press attack|dodge|block|blockup [0-4]`, `dc stance sheathed|drawn`, `dc swap`,
  `dc bed`, `dc target <c:slot.gen>|none`. The server logs one line per event kind: `seat N drives c:x.y`, `seat N lets go of ...`.

The server and every player need the same build. 0.2.0 changed the command format, so it does not work with a 0.1.0 build.

0.2.3: a double click on a character you do not control (a clanmate's, in the squad bar or a party list) keeps the camera there and turns direct control off, with a
notice; before, the camera jumped straight back to the driven character. A double click on one you control still hands direct control over to it.

0.2.2: the same mod built for Meitou 0.52.0 and newer.

0.2.1 (Meitou 0.56.0): first person hides the character's own head again. Meitou 0.48.0 added a parameter to the two renderer methods the mod asks for the
headless look, so it never got one. The interface's portraits keep the head: the character is listed a second time for them, as Meitou does for "Hide hats:
portraits only". A renderer method that is not found is now named in the log.

Id `helix.directcontrol-mp`, `.mod` name `DirectControlMP`; incompatible with `dxseba.directcontrol` and `dxseba.actionrpg` (enable one).
Settings and key bindings are stored under the new id, so they start at the defaults.

## Tested (2026-12-22, Meitou 0.45.0, with 21 mods loaded)

A private dedicated server on a copy of a played world with clans, with one or two `--no-gpu` clients driven by the control channel.
Combat keys were pressed with the `dc` verbs, which call what the keys call. Units are world units; a healthy character runs about 76 a second.

| Test | Result | Measured |
|---|---|---|
| A and B drive at once, release | PASS | 154 and 154 in 2 s; 0.0 after release |
| Another clan forces A's character | PASS | moved 0.0, 2 commands refused, B's pilot turns off |
| One clan: B drives A's character, A takes it, B changes a setting | PASS | B 95, then A 92; B does not get it back |
| Owner unticks B's squad while B walks | PASS | moved 0.0 after; B's pilot turns off |
| Release against a wall, and in the open | PASS | 0 and 0.0 |
| (a) Attack gate | PASS | 4 s engaged without a press: foe's health unchanged; hit after 1 press |
| (a) Block | PASS | Block order on while held, off when let go or when control ends |
| (a) Perfect block and its glow reach the client | PASS | both seen within 25 s of a fight |
| (a) Dodge | PASS | two runs, 18 s each way per run: 6 hits without presses, 1 with (the foe left the fight during the last round of each run); dodge clips play only with |
| (a) Stance, weapon swap | PASS | sheathes and draws; back weapon aside and back again, also after control off and on |
| (a) "Stuck" reaches the client (character in a bed) | PASS | then gets up and walks 90 in 1.2 s |
| (b) Knocked out while driven | PASS | control off in 0.3 s; 0.0 walked on waking; walks 5.3 s after being taken again (it was getting up) |
| (b) Dies while driven | PASS | control off, no driver left |
| (c) Recruit joins the driven squad | PASS | drive goes on, 77 in 1 s; recruit driven, 68; full squad of 20, 74 |
| (d) Both offline with `--freeze-offline`, rejoin | PASS | 0.0 stray; own order 76 a second; driven again, 79 in 1 s |
| (d) The same with `--pause-when-empty` | PASS | clock held (136 ticks in 10 s, the rejoin included); 0.0 stray; 76; 79 |
| (e) Same game loses its link mid-drive, joins again by itself | PASS | back 1.1 s after the link returned, control off on both sides, 0.0; driven again, 75 in 1 s |
| (e) Quick rejoin with a new process, mid-walk | PASS | no driver left; the player's own order is obeyed |
| (e) Game killed mid-walk | PASS | let go when the server drops it, 10 s here (up to about 20 s); it walks until then |
| (f) Server stopped and started | PASS | no drive data in the save; control off, 0.0; driven again, 85 |
| (g) Admin pause and resume | PASS | clock still; both pilots stay on through 5 s of pause and 3 s after; no false notice |
| (h) `--net-delay` 200 ms, jitter 50, loss 2 % | PASS | stays on; 140 in 2 s; stops 73 past the release |
| (h) `--net-delay` 600 ms | PASS | stays on; 151 in 2 s; stops 81 past the release |
| (i) Single player | PASS | driven 33 a second, own order 34 (overloaded character); 0.0 after release; pause keeps control; attack gate works |

Meitou 0.46.0 (2026-12-22): the same 0.2.0 DLL, not rebuilt, passes every test above again. Dodge was measured anew, since 0.46.0 changed the
timing of blocks and dodges: 4 rounds of 9 s each way, a new attacker each round, 6 hits without presses and 2 with.

Meitou 0.46.2 (2026-12-22): the same DLL again. Rerun and passing: two drivers and release, one clan, stance and swap, fight and perfect block, quick
rejoin, dodge (3 rounds each way: 3 hits without presses, 0 with). The rest was not rerun on it.

Meitou 0.56.0 (2026-12-28): 0.2.1, all 18 scenarios on a copy of a played world, with 23 mods loaded.
All pass (65 checks): what the table above lists, with 113 and 114 units in 2 s for two drivers at once and 0.0 after release; dodge, two runs:
10 hits without presses, 2 with. Also seen in a drawn game: with 0.2.0 the inside of the character's head covers the view in first person; with 0.2.1 the view
is clear and the portrait has its head. After a join Meitou keeps every character still until the server has loaded its zone (25 to 28 s here), normal orders
included, so the scenarios now wait for a normal order to work first.

Not tested: real key presses and mouse, the cameras in a fight or indoors, the Action RPG scheme's own keys, aiming at
an enemy clan's character, a player hosting from the game (listen host), more than two players, a real internet connection.

Known: with LEAF loaded, first person has no key until the player sets one (LEAF's window has Shift+O). In first person the character's shadow has no head.
In a clan war, another player's characters attacking yours get no weapon glint or automatic name tag; the snapshot does not say whom
they fight.
