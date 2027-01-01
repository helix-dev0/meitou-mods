# Direct Control MP

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865401575) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/direct-control-mp)

**Walk your character with WASD, in first person or over the shoulder, on a multiplayer server.** Everyone on the server can drive their own character at the same time.

## What it does

- **WASD:** take over one character and walk it yourself. Let go of the keys and it stops.
- **Three views:** the normal camera, over the shoulder, or first person.
- **Manual combat:** attack, block and dodge with your own key presses. A well-timed block stops the blow and lights up your weapon.
- **Made for servers:** the server checks that you may control the character. In a clan you can drive each other's characters where squad control allows it.

## Keys

- **Shift+V**: take over the selected character, or let go
- **Shift+X**: walk, jog or run
- **Shift+O**: first person
- **U**: over the shoulder, **N**: other shoulder
- **Shift+C**: sneak, **G**: take over your character under the pointer
- **Z**: manual combat on or off, then **E** attack, **F** block, **Q** dodge

You can change the keys under Settings, Controls, and the combat keys on the mod's own settings page.

**If you use LEAF:** it already uses Shift+O, so first person has no key at the start. Pick one under Settings, Controls.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.52.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version. It works in single player too.
- Use only one mod of this kind. Turn off dxseba's Direct Control Port and Action RPG, and other WASD mods.

## Good to know

- Right after joining, your character stands still for up to half a minute while the server loads the area. That is Meitou, not this mod.
- In first person your shadow has no head.
- It changes nothing in your save, so you can remove it at any time.

## Credits

This is a fork of [Direct Control Port](https://steamcommunity.com/sharedfiles/filedetails/?id=3845650498) by dxseba, itself a port of [Direct Control](https://steamcommunity.com/sharedfiles/filedetails/?id=3737240806) by smokefoolius. The controls, views and combat are theirs; the multiplayer part is new. Licence: GPLv3. The source code is in the download (source.zip).

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.directcontrol-mp`.

### Keys

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Attack key | One press, one swing at the enemy you point at (a key name such as E). Only in the Direct Control scheme. | E | Text | You | `AttackKey` |
| Block key | Hold to guard; tap as a hit lands for a perfect block. Only in the Direct Control scheme. | F | Text | You | `BlockKey` |
| Dodge key | Press as an attack comes in. Only in the Direct Control scheme. | Q | Text | You | `DodgeKey` |

### Movement

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Cap WASD speed | Keep WASD speed under the character's real top speed (injuries, loads, shackles). | On | On, off | You | `SpeedCap` |
| WASD speed multiplier | Scales WASD movement speed. | 1 | 0.25 to 3 | You | `SpeedMult` |
| Camera faces character in inventory | The camera turns to face your character while its inventory is open (not in combat); off: keep moving with WASD. | On | On, off | You | `InventoryFaceCam` |

### Manual combat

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

### Third person

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Camera distance | Third-person camera: distance behind the shoulder. | 20 | 5 to 120 | You | `OtsDistance` |
| Camera height | Third-person camera: height of the look point over the feet. | 15 | 5 to 30 | You | `OtsHeight` |
| Camera side | Third-person camera: how far to the side of the character. | 4 | 0 to 15 | You | `OtsSide` |
| Third-person mouse sensitivity | Mouse-look speed in the third-person camera. | 1 | 0.1 to 5 | You | `OtsSensitivity` |

### First person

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

## All keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Direct control on or off | `Shift+V` |
| Cycle speed | `Shift+X` |
| Control the character under the cursor | `G` |
| First-person view | `Shift+O` |
| Third-person action camera | `U` |
| Swap camera shoulder | `N` |
| Toggle sneak | `Shift+C` |
| Manual combat on / off | `Z` |
| Run lock (Action RPG) | None: set your own |
| Lock attack direction | `Ctrl+L` |
| Squad follows you (Action RPG) | `Ctrl+F1` |
| Squad moves to the crosshair (Action RPG) | `Ctrl+F2` |

## Versions and other mods

- **Version:** 0.2.3, for Meitou 0.52.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.directcontrol-mp`
- **Can't run together with:** `dxseba.directcontrol`, `dxseba.actionrpg`
- **Changes the game's own code** (Harmony patches), so another mod that changes the same part can get in its way
- **For other mods:** it has no API

## Changes

### 0.2.3

2026-12-30

- **Fixed:** A double click on a clanmate you do not control now takes the camera there and turns direct control off. Before, the camera snapped straight back.

### 0.2.2

2026-12-29

- **Changed:** Also runs on Meitou 0.52.0 and newer. It needed 0.56.0 before.

### 0.2.1

2026-12-28

- **Fixed:** First person hides your own head again.
- **Fixed:** Your portrait keeps its head.
