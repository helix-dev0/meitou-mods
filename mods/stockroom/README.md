# Stockroom

One window that shows what each of your outposts has, where it is, and what its machines make and use. For **Meitou 0.53.0 or newer**; the server and every player need the same version.

Open it with the **Stock** button beside Base, or with `/` (change the key under Controls).

- **Items:** every item at the outpost with its total in storages and machines, sorted into tabs, with a search box. Click one to see which storages, machines and people hold it, and click a place to move the camera there. Tiles or a list, and whether to count what people carry, are behind the cog.
- **Greyed-out items** are what the outpost is set up for but has none of: things with their own storage, and things its machines use or make. A red 0 means an item with its own storage has run out.
- **Storages:** how full each one is and what it holds.
- **Production, Chain:** your machines as cards joined by lines, each with what it makes a day, the most it could make, and what holds it back.
- **Production, Rates:** made, used and net a day for every item.

You see your own clan's outposts only.

## Reading the numbers

- A day is a game day. Rates are averages over up to 24 game hours in which the machine could run; hours with nobody near, or with your clan offline, don't count. Under one hour it says "Measuring".
- A farm's rate is an average over its last whole crop, from planting to planting, so a farm shows no rate until it has grown one. Until every farm
  that grows something has one, that item has no total and no net; what the farms use of water is counted from the start.
- "The most" is every work spot filled around the clock by average workers (skill about 55, the game's base work speed) with supplies never short. Skilled people can beat it.
- The white mark on a bar is what its suppliers could feed it.
- Prices are the game's average price. Shops pay less.

## Known limits

- Items on the ground don't count.
- At an interface scale of 1.5 or more the window fills the screen, and other buttons can cover its close button. The key still closes it.
- Every clan's numbers are sent to every player's game, which shows only your own. Someone with a modified game could read the others.

## For developers

The server counts, because a joined player's game does not know what unopened storages hold, and publishes one snapshot extra (`src/Core/`). It changes nothing in the world; its averages are in the save and in the state hash. The window (`src/Window/`) reaches a few internals through the `MeitouPublicized` reference package (icons, search box, lines, camera), no Harmony, and each falls back when it is missing. Test it on every Meitou release.
