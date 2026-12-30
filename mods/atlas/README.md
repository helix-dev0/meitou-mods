# Atlas

The world map zooms in 5 times closer than in the plain game (Settings, Mods, "Map zoom", 1 to 6), glides from one zoom step to the next, and
stays sharp all the way in. The picture and the glide are for the Meitou interface; in the Faithful interface only the zoom limit changes.

Zoomed in, the map also shows buildings, town walls and ruins where they stand, in their own shape and direction.

**Fog of war:** only the buildings in places someone of your faction has been to are shown. Everyone in a faction shares one explored map; it is
kept in the save (on a server: the server's), so it is there again after a restart and for a player who joins the faction later. Another
faction's map is its own. The terrain itself is never hidden, as in the plain game.

Settings, Mods: "Map zoom" (1 to 6), "Buildings on the map", "Fog of war" (on; off shows every building of the world). Each player sets their own.

Status: 0.1.1, for Meitou 0.52.0 and newer. Tested in single-player and on a private server with a copy of a played world and 22 other mods: three
players in two factions, joining a faction, a server restart. A player's game there knew all 7847 buildings of the world. Not tried at 4K or on
a graphics card that is not Nvidia. As a code mod it has to be on the server and on every player's game.

## What is drawn

- Map up to 8192 pixels across (the plain game's whole range at 1440p): the game's own `GUI_Map.dds`, with the mipmaps that file already
  holds. The game uploads its top level only, which is why its map crawls when it is shown small. Read half a mipmap level sharper than the
  rule: down to 71 % of its size (the plain game's closest zoom shows it at 90 %) these are the same texels through the same filter as in
  the plain game, and smaller than that it is a little softer and much calmer. One difference in place: the game's renderer rounds a
  picture's edges to whole pixels, so the plain map sits up to half a pixel off its own markers and roads; Atlas draws it exactly under them.
- Closer than that: tiles of 256 pixels at 16384 and 32768 across (65536 where the interface scale makes 5x wider than 49,000 pixels), made in
  the background for the part in view and kept in a small cache. A tile is the game's map colours, smoothly enlarged, times fine detail from two
  game files: hill shading of the height data (`fullmap.tif`, 18 units a sample, lit as the game's map is, read through the mod API so it has
  the engine's hole and needle repairs and any terrain patches) and the brightness of the ground tint (`overlaymaps/colour.X.Y.png`, also 18
  units a pixel). Both are high-passed (about 100 units), so they add what the game's map lacks and leave its colours and large shapes alone.
- Each tile texture holds two levels, its own and the level below it for the same ground, read with a trilinear sampler. So detail blends in
  with the zoom instead of switching on, and the change from one tile level to the next happens at the zoom where both show the same pixels.
  A tile that is not made yet shows what is under it (the game's map, or the neighbouring level) and fades in over 0.2 s.
- Nothing is invented. The data ends at 18 units a sample, which is 2.25 screen pixels at 5x; closer than 16384 across, the heights and
  colours are interpolated (Catmull-Rom) and shaded again, which keeps edges clean but adds no information. The heights are smoothed by one
  sample ([1 2 1] / 4) before shading, as their single-sample steps and pits otherwise show as dotted lines. Markers, roads and labels are the
  game's own, drawn over the picture and the buildings as before.

The look is five numbers at the top of `src/TileMaker.cs` (strength of relief and of tint detail, the shading's floor and soft limits, the
smoothing); `tools/ref.py` has the same and is the quick way to try others.

## Fog of war

- The world is a grid of 512 x 512 squares, 576 units (58 m) each: one bit a square and faction. Once a second (30 ticks) every living player
  character marks the squares within 2500 units (250 m) of its own. Only where the world runs: the server, or a game of one's own.
- A faction the mod sees for the first time starts with the towns it has explored (4500 units round their middle), the camps and nests it has
  explored, and its own outposts. So an old world does not start blank.
- A building shows as a whole once the middle of its outline is in a marked square; nothing is cut in half.
- Packed, a faction's map is 0.3 to 3 KB. The server publishes the maps as a snapshot extra ("explored"), a new one every two seconds at most,
  and Meitou sends it to the players only when it changed. Every player's game receives every faction's map and shows its own faction's.
- It changes nothing in the world and is part of the state hash; `meitou-tools mod-check` agrees run to run.
- Changing faction means having that faction's map; what one explored for the old faction stays with the old one, as with the game's own towns.

## Buildings, walls and ruins

- What is drawn is what the client has in its own world (`Scene.Objects`): the level's placements with faction swaps and resident ruins
  applied, plus the running game's changes (player buildings, towns destroyed or replaced), and the map features that are man-made (wrecks and
  the like). Each is the outline of its meshes seen from above, without what lies under the ground, traced once on a background thread after
  the world loads.
- Kinds: walls and gates (darkest, joined into one band), buildings, ruins and wrecks (faint), farm fields (fainter still).
- Left out: things without a mesh of their own (ore nodes), things shorter than 30 units (furniture: 60), natural map features (rocks, bones,
  plants) and loose items.
- A destroyed town shows as ruins, a replaced one as what replaced it, a removed building not at all. On a multiplayer client, a ruined house
  someone repaired far away keeps the look of a ruin until you or your squads are near it: the server sends that only for the surroundings.
  Player-built buildings show wherever they are.
- Its own transparent tiles (levels of 4096 to 65536 across, 256 pixels each, empty ones take no memory), so it works from the zoom where the
  map is about 3000 pixels wide (fully there at 5500), and is redrawn where the world or the explored map changes.
- Limits: only the Meitou interface and only while Atlas draws the map; the ground under a very large half-buried ruin is taken at its middle,
  so its outline can reach into the hillside; a mod's map feature whose mesh is outside `Assets/Things` and `Assets/Buildings` is not drawn.

If Meitou's map code changes (a patched method gone, a field renamed) or `GUI_Map.dds` is not the game's 8192 BC1 picture, the plain map shows
and `log.txt` has one line from `helix.atlas` saying why.

## Cost

Graphics memory at 2560x1440: 43 MB for the map with its mipmaps (the game's own 32 MB copy is not loaded while Atlas draws), plus tiles
(0.33 MB each): none until the map is first zoomed past the plain range, then 21 to 72 MB at rest (most just past 1x and 2.2x, where a new
tile level starts; 21 MB at 5x) and about 80 MB while zooming fast; all tiles are given back 20 s after the map closes. It grows with the
map's size on screen.
The buildings' layer adds its own tiles, each texture only as large as what is drawn on it: 1 to 3 MB over one town, about 31 MB at most
in a run of fast zooming and panning over the whole map, given back the same way. Their outlines are traced once per world load on one
background thread (about 4 to 6 s of one core; 9 to 17 s while the game is still loading beside it) and keep about 64 MB of main memory;
a change in the world redoes it in about 15 ms.
Main memory: the map file (45 MB, kept), and while the map is open up to 24 MB of heights and 48 MB of tint. A tile takes 3 to 5 ms of one
background thread (2 to 4 threads, by CPU count); a ground tint file takes 0.1 to 0.25 s to read the first time, and the ones around the view
are read ahead.

## Files

- `src/AtlasMod.cs`: settings, the two Harmony prefixes (WorldMap.MapScaleAt, OverviewMapTab.DrawMapSurface), the zoom glide, the console command.
- `src/MapPicture.cs`: the textures, the tile cache, the worker threads, the drawing; the caches of heights and tint.
- `src/TileMaker.cs`: the picture of one tile; no engine types, so it runs outside the game.
- `src/TintPng.cs`: reads a ground tint PNG a row at a time straight to its brightness.
- `src/Fog.cs`: the explored maps: the system that fills and saves them, and how they cross to the players.
- `src/StructureSet.cs`: which placements and features are drawn, as what kind; `src/Silhouette.cs`: the outline of a mesh from above.
- `src/StructureTiles.cs`: the pixels of one tile of the layer and its colours; `src/StructureLayer.cs`: the background
  thread, the textures and the drawing.

## Build and test

`tools/package.sh atlas` builds `dist/`.

Dev console, `atlas ...`: `stats` (tiles, graphics memory, tile and draw times, longest frame since the last call), `view <x> <z> <times>`
(centre on a world point at so many times the plain game's closest zoom), `at <px> <py>` (world point under a screen pixel), `wheel <px> <py>
<notches>`, `pan <dx> <dy>`, `picture on|off` (the game's own picture, for comparing), `bias <levels>` (the mipmap bias of the game's map,
-0.5 as built), `dump <level> <tx> <ty> <prefix>` (a tile as two PNGs),
`structures on|off`, `fog on|off`, `fog` (how much is explored), `structures near <x> <z> <radius>`, `structures dump <x> <z> <radius> <file>` (outlines as JSON).
