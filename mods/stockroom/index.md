# Stockroom

[Get it on the Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867525057) · [Source](https://github.com/helix-dev0/meitou-mods/tree/master/mods/stockroom)

**One window for everything your outposts have, and everything they make.** How much is left, which storage it is in, what your machines make a day, and what is holding them back.

## Items

- **Every item at an outpost with its total,** in storages and machines together, as tiles or as a list. Tabs for materials, food, medical, weapons and armour, and a search box.
- **Where is it?** Click an item to see which storages, machines and people have it. Click one of them and the camera goes there.
- **What is missing:** greyed-out items are what your storages and machines are there for but have none of. A red 0 means an item with its own storage has run out.

## Storages

- **How full each one is,** and what is in it. Storages of the same kind are added up; open the row to see them one by one.

## Production

- **Chain:** your farms, mines, machines and benches as cards, joined by lines from the raw ore to the finished goods. Each card shows what it makes a day and the most it could make.
- **Held back by:** every card says why it makes no more: no power, storage full, nobody working, out of iron, still growing.
- **Rates:** made, used and net a day for every item, and how many days your stock lasts.

## How to open it

Press the **STOCK** button above the Floor and speed buttons, or the **/** key. You can change the key under Controls. Layout and sorting are behind the cog.

## Requirements

- **[Meitou](https://github.com/VlcekM/MeitouClient) 0.53.0 or newer.** This is a code mod for Meitou, the open-source rebuild of Kenshi's engine. It does nothing in the original game.
- **Multiplayer:** the server and every player need it, in the same version. You see your own clan's outposts.
- The window needs the Meitou interface, not the Faithful one.

## Good to know

- It only shows things. It moves nothing, orders nobody around and changes nothing in the world.
- Rates are averages over up to one game day in which the machine could run. Hours with nobody near, or with your clan offline, do not count. For the first hour a machine says Measuring.
- Farms are measured by the whole crop, from planting to planting, so a farm has no rate until it has grown one. Harvests are partly luck, so its numbers go up and down.
- **The most** means every work spot filled day and night by average workers, with supplies never short. Skilled people can beat it.
- Items lying on the ground do not count.
- The numbers of all clans on a server are sent to every player's game, and the window shows only yours. Someone with a modified game could read the others.

## Settings

On the [Mods page of the settings](https://helix-dev0.github.io/meitou-mods/settings/#in-the-game). In the [settings file](https://helix-dev0.github.io/meitou-mods/settings/#in-the-settings-file) the mod's id is `helix.stockroom`.

| Setting | What it does | Default | Choices | Set by | Name in the file |
|---|---|---|---|---|---|
| Layout | Stockroom's item page: tiles or a list. | Tiles | Tiles, List | You | `Layout` |
| Sort by | The order of items on Stockroom's item page. | Most | Most, Name, Fullest | You | `Sort` |
| Count what people carry | Adds what your people at an outpost carry to its totals. | Off | On, off | You | `CountCarried` |

## Keys

Change them under **Settings > Controls**.

| What | Key |
|---|---|
| Open or close the window | `/` |

## Versions and other mods

- **Version:** 0.1.1, for Meitou 0.53.0 or newer
- **Install on:** the server and every player, all in the same version
- **Mod id:** `helix.stockroom`
- **For other mods:** it has no API

## Changes

### 0.1.1

2027-01-01. Only the description changed; your settings and numbers carry over.

- **Fixed:** The mod list showed the description of another mod for Stockroom.

### 0.1.0

2026-12-31. First version.

- **New:** One window with everything an outpost has in storage and what it produces.
