# Settings

Every setting of every mod, what it does, and how to change it as a player or a server owner.

## In the game

1. Open **Settings**, then **Mods**.
2. Find the mod in the list. Its settings are under its row.
3. Change a value. It counts at once, unless the setting says otherwise.

The defaults are in the tables below. Careful with **Restore defaults** at the bottom of the settings: it resets everything in Meitou, your controls too, not only one mod. Keys are on the **Controls** page.

## On a server

Settings come in two kinds, and every table below says which is which.

| Set by | What it means |
|---|---|
| **You** | Yours alone. Each player has their own value, also on a server. |
| **Server** | One value for everyone on the server. Other players see the row greyed out, tagged "Overridden by host". Your own value comes back when you leave. |

**As the server's host or an admin** you change a **Server** setting in the game like any other, on **Settings > Mods** while you play there. It goes to the server and counts for everyone at once.

To become an admin, the server needs an admin password: `"adminPassword"` in its `meitou.server.json`, or the variable `MEITOU_ADMIN_PASSWORD`. Then press **F10** in the game and log in with it. Meitou's wiki has more on [hosting a server](https://github.com/VlcekM/MeitouClient/wiki/Hosting-a-dedicated-server).

## In the settings file

A server without a player can also be set up in its file, `meitou.user.json` in the server's data folder.

1. **Stop the server first.** It writes this file itself while it runs, and your change would be lost.
2. Find `"modSettings"`. If a mod isn't in there, all its settings are at their defaults: add it.
3. Write the mod's id, then the setting's **name in the file** and its value. Every value is in quotes, numbers and on/off too.
4. Start the server.

```json
"modSettings": {
  "helix.claim-ruins": {
    "Protected": "Unique loot only",
    "MostPerClan": "3"
  },
  "helix.latchkey": {
    "RaidMetres": "80"
  }
}
```

On and off are `"true"` and `"false"`. A number outside its range is moved to the nearest allowed one. A value the setting doesn't know is ignored, and the log says so.

**Latchkey** runs on the server only, so no player sees it on the Mods page: on a server, this file is the only way to set it.

## All settings

Mods that aren't listed here have nothing to set.

### Atlas

Id in the file: `helix.atlas`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Map zoom | How much closer the map zooms than in the plain game | 5 | 1 to 6 | You | `Zoom` |
| Buildings on the map | Show buildings, walls and ruins when the map is zoomed in | On | On, off | You | `Structures` |
| Fog of war | Show only the buildings in places someone of your faction has been to | On | On, off | You | `Fog` |

### Beep's Garage

Id in the file: `BeepsGarage`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Bandits can steal vehicles | In multiplayer bandits nearby may take a vehicle nobody looks after, and strip it at their lair | On | On, off | Server | `BanditsSteal` |
| Days until a key part is back | An Ancient engine or hover unit taken out of its ruin is there again after this many game days | 60 | 0 to 180 | Server | `KeyPartDays` |
| Hours between rumours of a stolen vehicle | Game hours, counted while a player of the owners is connected. 0: no rumours | 24 | 0 to 240 | Server | `RumourHours` |
| Hours a garage takes to repair a vehicle | Game hours from nearly wrecked to whole, while it stands in or beside your clan's Garage. 0: garages repair nothing | 24 | 0 to 240 | Server | `GarageRepairHours` |

How vehicles are stolen and guarded is set in [Vehicle Framework MP](https://helix-dev0.github.io/meitou-mods/mods/vehicle-framework-mp/#settings), which this mod runs on.

### Caravan Radio

Id in the file: `helix.caravan-radio`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Shortest quiet time (minutes) | Silence after a track, at least this long. | 4 | 0 to 60 | Server | `QuietMin` |
| Longest quiet time (minutes) | Silence after a track, at most this long. | 7 | 0 to 60 | Server | `QuietMax` |
| Songs (%) | How many of the tracks are whole songs; the rest are Kenshi's biome mixes. | 50 | 0 to 100 | Server | `SongShare` |
| Longest song (minutes) | Longer songs are never picked. Someone who joins during a song waits for the next track. | 8 | 1 to 30 | Server | `LongestSong` |

**More music:** set both quiet times to 0. **Only Kenshi's own mixes:** set Songs to 0.

### Claim Ruins

Id in the file: `helix.claim-ruins`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Ruins that can't be claimed | A claimed ruin's chests don't refill. Good loot: unique items (AI Cores, science books, the best gear), special maps and documents | All good loot | All good loot, Unique loot only, Nothing | Server | `Protected` |
| Most ruins per clan | 0: no limit. A clan that holds more already keeps them | 0 | 0 to 20 | Server | `MostPerClan` |

**Which to choose:** *All good loot* keeps every ruin that is worth looting open to all clans. *Unique loot only* lets clans claim more, and still protects what exists once. *Nothing* is for a server of friends.

### Direct Control MP

Id in the file: `helix.directcontrol-mp`

#### Keys

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Attack key | One press, one swing at the enemy you point at (a key name such as E). Only in the Direct Control scheme. | E | Text | You | `AttackKey` |
| Block key | Hold to guard; tap as a hit lands for a perfect block. Only in the Direct Control scheme. | F | Text | You | `BlockKey` |
| Dodge key | Press as an attack comes in. Only in the Direct Control scheme. | Q | Text | You | `DodgeKey` |

#### Movement

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Cap WASD speed | Keep WASD speed under the character's real top speed (injuries, loads, shackles). | On | On, off | You | `SpeedCap` |
| WASD speed multiplier | Scales WASD movement speed. | 1 | 0.25 to 3 | You | `SpeedMult` |
| Camera faces character in inventory | The camera turns to face your character while its inventory is open (not in combat); off: keep moving with WASD. | On | On, off | You | `InventoryFaceCam` |

#### Manual combat

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Character still blocks on their own | In manual combat your character also blocks by itself. | Off | On, off | You | `AiBlocks` |
| Character still dodges on their own | In manual combat your character also dodges by itself. Only in the Direct Control scheme. | Off | On, off | You | `AiDodges` |
| Longest held block (ms) | A held Block guards this long, then drops. Only in the Direct Control scheme. | 1200 | 200 to 5000 | You | `BlockHoldMs` |
| Block cooldown (ms) | Wait before Block counts again. Only in the Direct Control scheme. | 800 | 0 to 3000 | You | `BlockCooldownMs` |
| Perfect-block window (ms) | After a Block tap, hits from the front are stopped whatever the skill. Only in the Direct Control scheme. | 1000 | 100 to 3000 | You | `PerfectBlockWindowMs` |
| Perfect-block reward (ms) | After a perfect block, how long the next press is free (blue glow). Only in the Direct Control scheme. | 1200 | 0 to 5000 | You | `PerfectBlockRewardMs` |
| Dodge window (ms) | How long a Dodge press is remembered. Only in the Direct Control scheme. | 600 | 100 to 3000 | You | `DodgeWindowMs` |
| Dodge skill bonus | Dodge skill added for a timed press. Only in the Direct Control scheme. | 20 | 0 to 100 | You | `DodgeSkillBonus` |
| Dodge cooldown (ms) | Extra wait after a dodge. Only in the Direct Control scheme. | 300 | 0 to 3000 | You | `DodgeCooldownMs` |
| Attack window (ms) | How long an Attack press is remembered. | 400 | 100 to 3000 | You | `AttackWindowMs` |
| Attack step-in (ms) | Step-in time for an out-of-reach attack. | 1500 | 0 to 5000 | You | `AttackApproachMs` |
| Attack recovery (ms) | Pause after a swing before the next Attack press counts. | 400 | 0 to 3000 | You | `AttackRecoveryMs` |
| Dodge recovery (ms) | Pause after a dodge before the next Dodge press counts. Only in the Direct Control scheme. | 400 | 0 to 3000 | You | `DodgeRecoveryMs` |
| Double-press guard (ms) | Ignore presses closer together than this. | 250 | 0 to 1000 | You | `InputRepeatGuardMs` |
| Crosshair target cone (degrees) | First and third person: the enemy nearest the crosshair within this cone is the target. | 35 | 5 to 90 | You | `AimConeDeg` |
| Target name and health bars | Name and blood / head / chest / stomach bars over the target. | On | On, off | You | `AimNameTag` |
| Weapon glint | An enemy's weapon glows while it swings at you. Only in the Direct Control scheme. | On | On, off | You | `WeaponGlint` |
| Glint length (ms) | How long a swing's glint lasts. Only in the Direct Control scheme. | 700 | 100 to 3000 | You | `GlintLeadMs` |
| Show direction arrows | Show the mouse direction and the locked attack direction around the crosshair. Only in the Action RPG scheme. | On | On, off | You | `ShowDirectionArrows` |
| Combat focus HUD | In V mode hide the squad, orders, shortcut, floor and build panels while the view is held. Only in the Action RPG scheme. | On | On, off | You | `CombatFocusHud` |

#### Third person

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Camera distance | Third-person camera: distance behind the shoulder. | 20 | 5 to 120 | You | `OtsDistance` |
| Camera height | Third-person camera: height of the look point over the feet. | 15 | 5 to 30 | You | `OtsHeight` |
| Camera side | Third-person camera: how far to the side of the character. | 4 | 0 to 15 | You | `OtsSide` |
| Third-person mouse sensitivity | Mouse-look speed in the third-person camera. | 1 | 0.1 to 5 | You | `OtsSensitivity` |

#### First person

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Mouse sensitivity | First-person mouse-look speed. | 1 | 0.1 to 5 | You | `Sensitivity` |
| Field of view | First-person field of view in degrees. | 75 | 50 to 110 | You | `Fov` |
| Clipping distance | Lower shows more of your own body; higher keeps the view clear of it. | 1 | 0.5 to 5 | You | `NearClip` |
| Hide your own head | Hide your head, hair and headgear in first person. | On | On, off | You | `HideHead` |
| Body is solid from the inside | Draw your own body and clothes two-sided in first person. | On | On, off | You | `BodySolidInside` |
| Grass range in first person | Scales the grass draw range in first person (the original's GrassRangeMult). | 1 | 0.25 to 2 | You | `GrassRangeMult` |
| Show floors below you in buildings | First person: buildings show every storey, not only the viewed floor. | On | On, off | You | `RevealFloors` |
| Eye height | Raise or lower the eye from the head bone. | -0.2 | -5 to 5 | You | `EyeDrop` |
| Eye forward | Move the eye forward of the head bone. | 0 | -3 to 5 | You | `EyeForward` |

The Mods page shows only the rows of the scheme in use: Direct Control (keys for combat) or Action RPG (mouse for combat).

### Glizzmo

Id in the file: `helix.plumbline`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Flat placing | New and moved pieces sit flat on the ground or floor, and Shift+scroll turns them. Off: build mode as in the game | On | On, off | You | `Enabled` |

### Latchkey

Id in the file: `helix.latchkey`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Your people work your gates | Off: gates behave as in the plain game | On | On, off | Server | `Enabled` |
| Raid distance (m) | A gate stays shut while an enemy is this near to it | 50 | 10 to 200 | Server | `RaidMetres` |
| Closing delay (s) | How long a gate waits after the last of your people is through | 3 | 0 to 30 | Server | `ClearSeconds` |

On a server these can only be set in the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file), because players don't have this mod. In a game of your own they are on the Mods page.

### Loudmouths

Id in the file: `helix.loudmouths`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Voices | Enemies say their lines out loud. | On | On, off | You | `Enabled` |
| Volume (%) | On top of the game's own effects volume. | 100 | 0 to 200 | You | `Volume` |

### Party

Id in the file: `helix.party`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Show the party window | Also: Ctrl+P | On | On, off | You | `Open` |
| Collapse it to its title | - | Off | On, off | You | `Collapsed` |
| Squad bar: also show clanmates' private squads | Off: only the squads you control. The party window shows your clanmates either way | Off | On, off | You | `OthersTabs` |
| Window place, across | The classic interface's window; set by dragging it | 0 | -4000 to 4000 | You | `X` |
| Window place, down | The classic interface's window; set by dragging it | 0 | -4000 to 4000 | You | `Y` |

### Shared Dialogue

Id in the file: `helix.shared-dialogue`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Pause during conversations | The world stands still while a clan member talks to someone | On | On, off | Server | `Pause` |
| Resume after minutes without a reply | 0 waits until the conversation ends | 2 | 0 to 60 | Server | `ResumeMinutes` |
| Move my camera to the conversation | When a clanmate talks to someone; it returns when the conversation closes | On | On, off | You | `MoveCamera` |

**On a server with several clans** think about switching the pause off: every conversation stops the world for everyone.

### Stockroom

Id in the file: `helix.stockroom`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Layout | Stockroom's item page: tiles or a list. | Tiles | Tiles, List | You | `Layout` |
| Sort by | The order of items on Stockroom's item page. | Most | Most, Name, Fullest | You | `Sort` |
| Count what people carry | Adds what your people at an outpost carry to its totals. | Off | On, off | You | `CountCarried` |

### Taskmaster

Taskmaster keeps its settings in its own window, behind the cog. They belong to your clan and are saved with the world, so they are not on the Mods page.

| Setting | What it does | Default |
|---|---|---|
| Harvest crews | When a farm is ripe, others help with the harvest if there is enough of it | On |
| Top up machines | Empty machines get what they need carried from storage | On |
| Backup stations | People get further stations, for when theirs has nothing to do | On |
| Keep outfits up | Workers fetch better gear by themselves. Off: only the Equip buttons and Optimize | On |
| Melt poor gear | Clean up: poor weapons and metal armour are melted, poor clothing and leather burn with the body | Off |

### Vehicle Framework MP

Id in the file: `VehicleFrameworkMP`

#### Theft

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Players can steal vehicles | In multiplayer another clan's vehicle can be taken while nobody looks after it. Off: only its own clan uses it, and one already stolen can still be taken back. | On | On, off | Server | `Stealing` |
| Guard radius (m) | A vehicle is guarded while somebody of its clan sits in it or stands this near. | 50 | 10 to 200 | Server | `GuardRadius` |
| Days until a stolen vehicle is the thief's | Game days, counted only while a player of the owners is connected. 0: it is the thief's as soon as one is. | 10 | 0 to 60 | Server | `TitleDays` |
| Hours between parts taken from a stolen vehicle | Until it is the thief's, one part may be taken out for every this many game hours, counted as the days are. | 24 | 0 to 72 | Server | `PartHours` |

#### Behaviour

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Tree and rock collisions | Trees, boulders and ruins stop vehicles. Off: only those the game itself gives a collision do. Takes effect after a restart of the game. | On | On, off | You | `TreeCollisions` |
| Route search limit (seconds) | How long the search for a ground vehicle's way may take. After that the best way found so far is taken, or the order is given up. | 60 | 10 to 120 | You | `SearchLimit` |
| Show current routes on the map | The ways of the vehicles under way, as lines on the world map with a marker on each goal. | On | On, off | You | `MapRoutes` |
| Developer tools | The Vehicles window that spawns vehicles and switches cheats, the test keys and the test commands. The same as vehicle-debug in the console. | On | On, off | You | `DeveloperTools` |

#### Effects

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Tracks | Tracks of tyres and belts and the footprints of walkers on soft ground. They need Ground trails in the graphics settings. | On | On, off | You | `Tracks` |
| Dust | Dust from wheels that spin or slide, and from the ground under a helicopter's rotor. | On | On, off | You | `Dust` |
| Water spray | Spray at the bow, waves breaking on the hull, and the water that side thrusters churn up. | On | On, off | You | `WaterSpray` |
| Wakes | The foam a moving hull leaves on the water. | On | On, off | You | `Wakes` |
| Exhaust smoke | Smoke from the exhausts of running engines. | On | On, off | You | `ExhaustSmoke` |

#### Sounds

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Engines (%) | Engines and rotors. | 100 | 0 to 150 | You | `EngineVolume` |
| Weapons (%) | Shots of the vehicles' own weapons. The game's turrets on a vehicle go by the game's volume. | 100 | 0 to 150 | You | `WeaponVolume` |
| Explosions (%) | Exploding vehicles and shells. | 100 | 0 to 150 | You | `ExplosionVolume` |
| Other sounds (%) | Horns, walkers' steps, reloading, turret motors and breakdowns. | 100 | 0 to 150 | You | `OtherVolume` |

**No theft at all:** switch *Players can steal vehicles* off here, and *Bandits can steal vehicles* in [Beep's Garage](https://helix-dev0.github.io/meitou-mods/mods/beeps-garage/#settings). **Developer tools** open a window that spawns vehicles: switch them off if you don't make mods. They work in your own game; someone who joined a server can't spawn or cheat with them there.

### Wallwright

Id in the file: `helix.wallwright`

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Level walls | Off: walls follow the ground, as in the game. Also a key and a button in build mode | On | On, off | You | `Level` |
| Curved walls | Click the start, click the end, bow the wall out with the mouse, click again | Off | On, off | You | `Curve` |
| Join walls | New walls snap to the ends of walls and gates nearby and to the sides of buildings, and ramps to any place along a wall | On | On, off | You | `Join` |
