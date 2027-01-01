# Taskmaster

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865450097) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/foreman)

**Run your base from one window.** A grid says who does which kind of work and how important it is. Outfits say what people wear. Your workers find the station and fetch the gear themselves.

## Work

- **Priority grid:** people down the side, kinds of work across the top. 1 is done first, 4 last, empty never. Left click steps forward, right click back.
- **The right person at the right station:** equal numbers go to whoever has the higher skill. Work moves on when a farm is ripe, a machine runs empty or a bench has made all you asked for.
- **Station rules:** say who may work at a station, and how many.
- **What the base needs comes first:** a station with nowhere to put its goods, or nothing to make them from, takes nobody. Among the rest, what you have least of is made first.
- **Hauling worth the walk:** nobody crosses the base for a single ore. They wait for a load, a bigger one from further away.
- **They stay home:** people work at the outpost they belong to, and in a walled outpost they stay inside the walls. A move order to another outpost moves them there.
- **Outside the walls, person by person:** tick **Out** in someone's row and they may leave for ore, bodies and building. Everyone else stays in.
- **Guard the walls:** a column of its own for turrets. 1 keeps someone at a turret all day; 2 to 4 lets them work and calls them to a turret when someone of yours at the outpost sees enemies.
- **Clean up after a raid:** give someone a number in the Clean up column. They strip the dead bandits inside your outpost and just outside its gates, store the gear and burn the bodies in a Corpse Furnace. Optionally the worst gear is melted down for iron, a full furnace at a time.
- **Packs get emptied:** leftover materials go to storage between jobs, so haulers have room for the next load.
- **Optimize:** a switch. It hands out the numbers for the whole team, so every kind of work your base has goes to someone good at it, and looks again every game hour. Numbers you set yourself stay. When someone has nothing to do, a short line tells you why.

## Gear

- **Outfits:** each slot is one exact item, the best there is, or left alone. Give an outfit to a person or a whole squad.
- **Kept up from storage:** people walk to your storages and swap when something clearly better turns up. You can close a storage to them.
- **Never touched:** locked items, backpacks and gear on other people.
- **Optimize:** sends your squads for the best gear in storage. Anyone without an outfit gets one that suits their skills.

Both Optimize switches have an Undo beside them. For gear it puts back the outfit choices; pieces already swapped stay swapped.

## How to start

1. Open the window with the **BASE** button, above the Floor and speed buttons.
1. Tick a squad. Nobody is managed until you do.
1. Change the numbers you don't like, or switch on Optimize.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.53.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version. You manage the squads you control; the server checks that.
- The window needs the Meitou interface, not the Faithful one.

## Good to know

- This mod was called Straw Boss until version 0.4.1, and Foreman before that. Saves and settings carry over; tick Taskmaster in your mod list. The other Foreman on the Workshop is a different mod: use one of the two.
- Make a save before you try it on a big base.
- The game does not take materials for a machine out of a General Storage Chest. Keep them in the storage made for them.
- Untick a squad and everyone in it gets back the job list they had before. **Before you remove the mod,** press Release everyone behind the cog.
- Squads run by Squad Autonomy are left alone. Jobs from other mods are kept.
- Each person gets backup stations, so their job list in the game looks long.

## Credits

The work and gear rules are adapted from [Meitou Work Manager](https://github.com/sivert-io/meitou-work-manager) and [Meitou Auto Equip](https://github.com/sivert-io/meitou-auto-equip) by Sivert Gullberg Hansen, under the PolyForm Noncommercial License 1.0.0. The licence text is in the download, and this mod is for noncommercial use under the same terms.

## Settings

Taskmaster keeps its settings in its own window, behind the cog. They belong to your clan and are saved with the world, so they are not on the Mods page.

| Setting | What it does | Default |
|---|---|---|
| Harvest crews | When a farm is ripe, others help with the harvest if there is enough of it | On |
| Top up machines | Empty machines get what they need carried from storage | On |
| Backup stations | People get further stations, for when theirs has nothing to do | On |
| Keep outfits up | Workers fetch better gear by themselves. Off: only the Equip buttons and Optimize | On |
| Melt poor gear | Clean up: poor weapons and metal armour are melted, poor clothing and leather burn with the body | Off |

## Keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Open or close the window | None: set your own |

## Commands

| Command | What it does |
|---|---|
| `foreman` | Lists who is managed |
| `foreman window` | Opens or closes the window |
| `foreman release` | Gives everyone their own jobs back; use it before you remove the mod |
| `foreman tick <squad>` | Manages a squad; `untick` stops it |

## Versions and other mods

- **Version:** 0.4.2, for Meitou 0.53.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.foreman`
- **For other mods:** it has no API

## Changes

### 0.4.2

2027-01-01. Straw Boss is now called Taskmaster. Tick Taskmaster in your mod list.

- **Changed:** The mod has a new name, Taskmaster. Nothing else changes: your settings, outfits and jobs stay.

### 0.4.1

2026-12-31. Less running about.

- **Changed:** With your storages full, stations keep working until they are full themselves. The goods stay in the station instead of filling your people's packs.
- **Changed:** A storage set to Forbidden in the game is left alone.
- **Changed:** People put left-overs away before walking off to a far mine, in one trip where one storage takes them.
- **Changed:** Optimize gives the medic job to your best medic with a first aid kit.
- **Fixed:** No more trips to a far mine that its own miner empties.
- **Fixed:** Two people no longer go for one load.

### 0.4.0

2026-12-30

- **New:** A Guard column. 1 keeps someone at a turret, 2 to 4 call them there when enemies are seen near the outpost.
- **New:** The BASE button can be moved, scaled or hidden in HUD Edit Mode.
- **Changed:** The Work page is calmer and easier to read.

### 0.3.3

2026-12-30

- **Fixed:** Workers put ore and other materials from their packs into storage again, also between jobs and with Ditch items off.
- **New:** The Stations page says when a crafting bill waits because of Unpause at.
- **Changed:** People change to better hats, and to a better grade of what they wear.

### 0.3.2

2026-12-30. Works better with Claim Ruins and Fiefdom.

- **Fixed:** A claimed ruin counts as one outpost, so people work and haul between its old houses and what you built in the open.
- **Fixed:** Someone you settle in a Fiefdom town no longer gets their old jobs back.

### 0.3.1

2026-12-30. Foreman is now called Straw Boss, because another mod has the old name. Tick Straw Boss in your mod list; saves and settings carry over.

- **Changed:** Works with Meitou 0.60.0.

### 0.3.0

2026-12-30

- **New:** Optimize is a switch that looks again every game hour.
- **New:** Choose person by person who may leave the walls.
- **New:** When someone has nothing to do, a short line says why.
- **Changed:** Haulers wait for a load worth the walk, and stations that are stuck or not needed no longer hold people.
- **Changed:** The Item Furnace is filled before it is lit, and poor clothing burns with the body.
- **Changed:** The Base button sits above the Floor and speed buttons, always in view.

### 0.2.0

2026-12-29

- **New:** A Clean up column. People with a number in it strip the dead bandits at your outpost, store the gear and burn the bodies in a Corpse Furnace. Off until you set a number.
- **New:** Poor gear can be melted for iron, if you switch it on.

### 0.1.2

2026-12-29

- **Changed:** Also runs on Meitou 0.53.0 and newer. It needed 0.56.0 before.

### 0.1.1

2026-12-28

- **Changed:** People stay at their own outpost and inside its walls, and dig the nearest ore first.
- **New:** A switch for work outside the walls.
- **Fixed:** Left-over materials in packs go to storage.

### 0.1.0

2026-12-28. First version.
