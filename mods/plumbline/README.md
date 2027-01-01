# Glizzmo

Put things down and move them without fiddling with height and tilt, for Meitou.

- **New pieces** sit on the ground or floor under the cursor. Buildings, and tall or walkable things (wind generators, silos, towers, statues, lamp posts,
  torches and torch posts, walkways, platforms), stand level and lean only as far as the game needs to accept a steep spot (at most 20% of the way to the slope).
  Everything else, low and wide or small, lies flush with the slope. The ground no longer leaves a piece raised after you move on. Height you add with the up
  arrow or the height keys is kept, and starts over when the new piece comes onto a floor or walkway, so it never sinks into one. As in the game,
  furniture that can also go indoors still rests on the ground while it is new on the cursor outdoors.
- **A piece placed earlier** comes down onto its surface the first time you drag its centre or a flat arrow: a height is only kept when you raised it,
  and only until you leave the world (a loaded save or another server starts over).
- **Moving** (the gizmo): drag the centre or a flat arrow and the piece stays on the ground or floor, at its tilt. PageUp/PageDown while you hold the centre
  takes it to another floor. Furniture can be dragged out of a building, or into another one. A piece you raised stays raised from floor to floor; one
  you lowered stands on the surface once you bring it onto another floor or walkway.
- **Shift + mouse wheel** turns the piece by 15 degrees a notch: a new one, a selected one or one you are dragging. The camera does not zoom meanwhile.
  Shift no longer slows the centre handle; the Precision button still does.
- **Level or flush**: the button left of the Confirm plate, or Shift+L, switches the piece in hand until you take another kind or close the build
  window. A piece on a floor always lies flush with it.

The gizmo and the button are part of Meitou's own interface; with the Faithful interface you have the new-piece help, Shift+wheel and Shift+L.

Walls are left alone (Wallwright's business), as are turrets and pieces that snap onto others. The F10 level editor is untouched.

One setting turns it off (Settings, Mods). The key can be changed under Settings, Controls. The console command `glizzmo-classes` lists every buildable
piece with how it stands.

The server and every player need the same build. It patches Meitou's build mode by name, so test it on every Meitou release; if a part is missing it
switches itself off and says so in the log.
