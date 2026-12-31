# Straw Boss

Run your base from one window: a grid says who does which kind of work and how important it is, and named outfits say what they wear. For Meitou 0.53.0 or newer, on the
server and on every player's game.

Nobody is managed until you tick their squad. Unticking a squad gives everyone in it the job list they had before; **Release everyone** does that for all
squads you control. Use it before you remove the mod. People whose player is offline get theirs back when they return, so let them come back once first.

People work at the outpost they belong to. Give someone a move order to another outpost and they stay and work there. Ore is dug nearest first.

If an outpost is walled in, people stay inside: they take no station, storage, gear trip or body out there, and are called back from a build, rescue or
haul that leads outside. Tick **Out** in someone's row to let them go. Your own orders are never touched. In a save from before 0.3.0 with **Work outside
walls** on, everyone may leave; else only those whose station is outside now.

Hauling waits until there is a load worth the walk: a bigger one from a far machine, a smaller one from a near one. A station with nowhere to put what it
makes, or nothing to make it from, takes nobody, and among the rest what your base has least of comes first. A growing farm takes nobody until it is ripe or dry, and a small
harvest only calls a few. Whoever has a place keeps it; someone clearly better takes it over about once a game hour, or at once when you change something.
The game does not take materials for a machine out of a General Storage Chest, nor put anything a machine made in one, so it does not count. A generator that runs low is refuelled before other work. Untick a station on the Stations page to
close it.

Materials left over in someone's pack go to a storage of their outpost after half a game hour, between jobs, and so does ore or anything else their own station makes once they carry a full
load of it. This holds for everyone Straw Boss manages, whatever the game's "Ditch items" option says; people you left out still follow that option.

**Optimize** is a switch on each tab, for the ticked squads you control, and it looks again every game hour. On the Work tab it hands the 1s to those
good at it, one for every kind of work your base has except hauling, which people do when their own work is done; who has a 1 keeps it unless someone is
clearly better. Cells you emptied stay empty, and a number you set while it is on stays until you switch it on anew. On the Gear tab it gives everyone without an outfit one that suits their skills, and sends your squads
for the best gear in storage. Switched off, numbers and outfits stay as they are. **Undo** beside it puts back what it changed and switches it off; gear
already swapped stays swapped. While it is on and someone has no work, a short line beside it on the Work tab names the biggest reason.

**Clean up** is a column of its own, empty until you put a number in it. People with a number strip dead bandits, slaves and anyone with a bounty inside your
outpost and up to 100 m outside its gates, put the gear in your storages, and burn the bodies if you have a Corpse Furnace. Bodies outside the walls are for those with **Out** ticked. Soldiers without a bounty, animals, the
unconscious and players' people are left alone. With **Melt poor gear** behind the cog, the two lowest grades of weapons and metal armour go into the Item
Furnace instead, and poor clothing and leather burn with the body, except what an outfit names. The Item Furnace is filled before it is lit.

**Guard** is the last column, empty until you put a number in it. 1 keeps someone at a turret of their outpost all day. 2, 3 or 4: they work as
usual and, when anyone of your clan at that outpost sees enemies, run to a turret and go back to their work once it is quiet again; the lower number
gets a turret first. It is one person a turret, the nearest free one, and they keep it. Whoever Straw Boss does not manage keeps the turret they man or
have a job for. A Turret guard job you give by hand (Shift and right-click on a turret) makes that turret theirs, and someone who had one when you tick
them is a 1 or a 4 on it. Turrets are no longer stations of the Craft column.

The **BASE** button can be moved, scaled or hidden in the game's HUD Edit Mode, and a key for the window can be set on the Controls page. With the button
hidden, `foreman window` in the console opens it too.

Squads run by Squad Autonomy are left alone.

Work and gear rules adapted from Meitou Work Manager and Meitou Auto Equip by Sivert Gullberg Hansen, PolyForm Noncommercial 1.0.0 (CREDITS.md,
LICENSE-sivert-io.md).
