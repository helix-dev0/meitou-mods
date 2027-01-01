# Taskmaster: how it is built

The mod has been called Taskmaster since 0.4.2 and began as Foreman. The code, the console command, this folder and the mod id `helix.foreman` keep that name; saves and settings hang on the id.

One system on the server (`Core/ForemanSystem`) holds the state and calls three parts, **Gear**, **Clean** and **Work**. It publishes one
view. The **Window** on each player's game reads that view through `ClientModel` and sends commands; it never touches the world.

## Core

| File | What |
|---|---|
| `Model.cs` | categories, priorities 0-4, station settings, base switches, gear slots, outfits |
| `State.cs` | per clan (by the faction's record id): switches, stations, closed storages, outfits, people (by lasting id); save format 1. The hash is of the save bytes |
| `Ticks.cs` | the tick is a tag on the squad (`Squad.ModTags`) holding the squad's outfit id: squad ids are new at every load |
| `Roster.cs` | who is managed; keeps the original job lists and gives them back |
| `JobWriter.cs` | changes a job list without disturbing the running job |
| `Contracts.cs` | `IWork`, `IGear`, `Worker`, `Crew`: read this first |
| `Commands.cs`, `View.cs`, `Wire.cs` | what crosses the network |
| `ClientModel.cs`, `ForemanConsole.cs` | the players' side; `foreman` in the console does everything the window will |

Rules every part relies on:

- **Step** runs every 10 ticks for each clan with a ticked squad: roster, then Gear, then Clean, then Work. Never while paused. Commands apply at once, also paused, and
  set `ClanState.WorkDue` / `GearDue`; the part clears its own flag when it has planned.
- A `Worker` is present, alive and not excluded, and is good for that step only. Keep `Worker.Lasting`. Departed, suspended, dead, animals and AI-run squads
  never appear.
- **Job lists only through `Worker.SetJobs`.** It refuses while the person is claimed. It turns the jobs switch on once; if a player turns it off
  later, they want that person to rest, so leave it.
- **Errands:** Gear calls `Worker.Claim(world, hours)`, gives its order, and `EndClaim()` when done. A claim ends by itself at its hour. Work keeps
  the claimed person's station for them. When someone stops being managed, core calls `IGear.Abandon`, then gives the list back.
- State of a part: `Write`/`Read` with its own `Version`; the written bytes are also hashed, so write everything that decides something later.
- `Stations`, `Stores`, `Stock` and `Note` are called while publishing: return lists kept from the last step. Core fills in the current settings.

## Guard

`Work/Guard.cs`, a part of `WorkPlanner`, run by `IWork.Watch` every step before the parts. `Person.Turret` is the turret someone holds;
`Person.Posted` the one whose job is on top of their list now (`Worker.Guarding`: no errand starts). A turret job on any other turret is one a player
gave. The planner treats the called (`Posted`, Guard 2 to 4) as on an errand, so their station and list stay; a 1 at a turret has nothing in reach. The
alarm is not saved. Turrets are in `Base.Turrets`, not in the stations. Test: `t_guard.py`.

## Optimize

A switch per squad and side (`AutoParts` in the squad's tag, `Ticks.SetAuto`): `AutoWork`, `AutoGear`, `UndoWork`, `UndoGear` (region "Optimize" of
`ForemanSystem`), for the ticked squads the sender controls. While it is on, the clan is looked at again every `AutoHours` (`ClanState.NextLook`), and who
has a 1 or an outfit keeps it unless someone is clearly better. A number or outfit a player sets meanwhile stays (`Person.Kept`) until it is switched on anew.

- **Grid:** `IWork.Optimize` reads the base and calls `Planner.BaseWork` and `Planner.TeamGrid`, both pure. `Person.Emptied` (a bit
  per column, set by a player's `SetPriority` to 0) tells an emptied cell from one the first fill left empty.
- **Gear:** `Gear/AutoOutfits.cs` says which kind suits someone and what it holds. `Outfit.Kind` marks the clan's automatic outfits and only the server sets
  it. `Person.AutoDressed` is set while a person wears one Optimize gave them; a player's choice clears it. The hand-out itself is `IGear.EquipNow` and
  `Chooser`; trips under way are dropped first only when an assignment changed.
- **Undo:** per person (`Person.WorkUndo`, `GearUndo`), saved and hashed, so each player's Undo reaches their own squads. It puts back what was there
  before the switch went on, and switches it off. `PersonFlags.UndoWork`/`UndoGear` tell the window whether something is left to put back.

What trials in the game showed:

- A job that can run and stands above the running one takes over at once; one with nothing to do (no input, dummy at its cap) leaves the running one alone.
- An order comes before jobs, and the job list goes on by itself after it. `World.GiveOrder(MoveCusOrdered)` to `ProductionSystem.MachineGoal`, arrival by
  `ProductionSystem.AtInventory`, then take, `InventoryCommands.TryEquip`, `CharacterRefresh.Refresh(Equipment)`, `Machines.Touch()`.
- Mines are stations without a building: their id starts with `natural:`.
- A client's snapshot has worn items (`CharacterSnapshot.ItemGrid`) only for people it has selected or inspects, and no `CharacterSnapshot` for the away.

## Full and Forbidden storages

- A full storage: `BaseReader.Judge` gives each station `FullStores`, for each thing it makes that no storage has room for, the storages that take it.
  `Planner.Plan` ends the list of everyone who has that station with a "Hauling to" job for one (`JobKind.Wait`), which makes the engine leave the goods
  in the station (`ProductionSystem.WaitsForStorage`). `Planner.Clogged` closes it only when its own output is full; packs count only where no such job
  can be given (every storage that takes the goods is run by another mod).
- Forbidden: `World.StorageRank`, never the panel's level by itself. `BaseReader.Read` leaves a storage closed to putting in out of `Base.Stores`
  (no hauling, clean-up or put-away), `Judge` gives it no room, and no stock to one closed to taking out; `PutAway`, `CleanWorld` and `GearWorld` ask
  again per item or person.
- Put-away (`Work/PutAway.cs`): the half hour is skipped for someone about to walk to a rock or a station beyond the walls (more than `BaseReader.Beside`
  off, with a storage at most half as far); out there they keep left-overs while the pack has room for what they came for. It runs between plans too, for
  whoever has left-overs, or they would be half way there before it looked.

## The parts

### Work (`Work/`)
Source: upstream `WorkSystem.cs`, `Model.cs`. Without weapon XP, jailers, wall clock and `debug.txt`.

1. Find the base's stations and give each a `Category`. Food is known by the record, not by an English name.
2. `FirstFill`: good skills 2, the rest 3, Train 4; Medic off without a first aid kit.
3. Plan: a person's 1s before their 2s; equal numbers go to the higher skill; `StationSetting` (rule, threshold, workers). Medic, Build and Haul are jobs
   without one station.
4. A bench with all bills met, no power or switched off takes nobody (`StationState`); nor does a station with nowhere to put its goods or nothing to make
   them from (`Stock.cs`), or a growing farm with water.
   Between, people keep their places (`PlanInput.Calm`): one who loses theirs gets an open one, and skill decides anew once an hour or after a change.
5. Harvest crews, topping up, backup stations, each behind its `BaseSettings` switch.
6. Skip who is `Claimed`; keep their station.
7. Keep `Stations` for the window.

### Gear (`Gear/`)
Source: upstream `OutfitSystem.cs`, `Planner.cs`, `Scores.cs`. From storage only, never off another person.

1. The person's outfit: their own, or their squad's (`Outfit.AsSquad`, `Ticks`).
2. Pick per slot: item, best by focus, leave; "clearly better" only. Never locked items, backpacks, hip spares.
3. Look when `GearDue`, on the equip, death, limb and recruit observers, and by a slow scan (30-60 s). Not while `BaseSettings.KeepUpGear` is off, except Equip now.
4. Trips: claim, order, take, equip, old piece into storage or kept. Undo when it does not fit. Not while enemies are near or down; give up after too
   long and retry later. The item or storage may be gone on arrival.
5. `Abandon` takes back the order. After a load a trip goes on or is dropped cleanly.
6. Keep `Stores`, `Stock` and `Note` for the window.

### Clean (`Clean/`)
Dead enemies at the outposts, for people with a number in the Clean up column. Claims people and gives orders as Gear does.

1. `Cleaner.cs`: whose turn it is (`Turn`), which body, and the trip: strip, store, burn. `CleanWorld.cs`: what is on a body, where it goes, moving it.
2. `Work/Ground.cs` is the base as cleaning up sees it: outposts, storages, furnaces. Read once per step at most.
3. The pieces a person holds for the clan are kept as a list (`CleanState.Loads`), since in the pack they look like their own.
4. `CleanState` writes nothing while nobody cleans up.

### Window (`Window/`)
Meitou interface only, native look, movable, settings behind a cog. `docs/meitou-ui-modding.md`; patterns in `mods/party/src/PartyDock.cs`.

1. Panel and nav button; tabs Work and Gear; the model's `Squads` only.
2. Work: tick per squad, "run by Squad Autonomy" label, grid with `Priority.Step` on left and right click, skill in the tooltip, exclude, stations with
   their settings, Release everyone (asks first, says what it does).
3. Gear: outfits and their slots (items from `Clan.Stock`), outfit per squad and person, Equip now, storages on and off, the note.
4. Cog: `BaseSettings`.
5. Show what the server sent, also while paused; say so when `Connected` is false.

Frame cost: no allocation per character per frame.
