# Vehicle Framework MP (VehicleFrameworkMP 0.2.0)
**This is a modified version of [deseven's Vehicle Framework](https://github.com/deseven/MeitouVehicleFramework)** (id `VehicleFramework`, version 0.5.4 and later changes, commit 9aaa58a), by Ivan Novohatski and licensed under the GNU AGPL v3. It is not deseven's release: please don't report its problems to them.

It works in multiplayer: the server runs the vehicles, and every player sees the same ones. Vehicle mods declare `VehicleFrameworkMP` as a dependency. It can't run beside `VehicleFramework`, and needs Meitou 0.61.0 or newer. In multiplayer the server and every player need the same version of it.

## Version 0.2.0
Made in December 2026 and January 2027: deseven's changes up to commit 9aaa58a are merged in, and:
- A server runs motor vehicles too: everything on wheels or tracks, with its parts, fuel, lamps and the game's turrets. Joined players drive, refuel, swap parts by hand, take seat jobs and set lamps, fuel taps, weapons, speed and combat stance, from the dock, the toolbar, the menu and the vehicle window. It still refuses boats, aircraft, walkers, decks, ramps and the framework's own guns, and says so.
- Vehicles can be stolen on a server: another clan may take one nobody guards, its owners are told and may take it back, and after some days it is the thief's. The server's settings set all of it, or switch it off.
- New kinds of vehicles: drawn by a garru or a bull, and hovering.
- Wrecks keep their parts, damaged, and an emptied wreck can be picked up.
- A vehicle holds on a slope when it is parked or let go.
- A mod can say where parts may be changed, move vehicles, and take parts out of stolen ones.

## Changes from Vehicle Framework 0.4.3
Made on 2026-12-25 and 2026-12-26, for version 0.1.0.

Multiplayer:
- A server sends its vehicles to every player; joined players can board, pull, get off, load, repair, recover and pick up.
- Every order is checked by the server: a vehicle belongs to the clan that first uses it, and only that clan moves it or its cargo, unless it is stolen. While the whole clan is offline it is safe in the clan's own outpost.
- A player who leaves lets go of the vehicle; a passenger's place is kept for them. Owners are saved.
- A vehicle's route shows on the map in single player only.

Everywhere, single player too:
- Vehicles drawn by hand: the puller walks at the bar with their hands on it, turns the vehicle nearly on the spot, holds the bar down when the front is thrown up, and climbs what their strength allows.
- Seats for someone who is down, put there by another character. Vehicles that pack into an item and are picked up again.
- A destroyed vehicle with nothing to blow up drops its cargo whole. A saved vehicle whose mod is missing is kept in the save.
- A move click counts for the characters each player has selected. "Unstuck" lets go of the vehicle.
- The id and name became `VehicleFrameworkMP`, and the package holds the licence and the source.

## Licence and source
`LICENSE` is the GNU Affero General Public License v3. `source.zip` is the complete source of this build, with `build.sh` to build it. Bundled third-party work: `THIRD_PARTY_NOTICES.md`.
