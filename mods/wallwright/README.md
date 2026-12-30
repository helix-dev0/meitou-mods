# Wallwright

Building walls without the fiddling, for Meitou. In build mode, with any wall in hand:

- **Level** (Shift+G, on at the start): the wall keeps one flat top over uneven ground. It stands at the highest ground along the line; where the ground falls
  away, a row of the same wall goes in underneath; for a gap of up to 2 m the whole wall goes down instead. The height keys raise and lower it. Between two ends at different heights it is one even slope.
  Gates and towers stand upright instead of leaning with the ground.
- **Curve** (Shift+U): click the start, click the end, bow the wall out with the mouse, click again. A right click takes back one step.
- **Join** (Shift+N, on at the start): the ends snap to walls and gates nearby, whichever way those were drawn, and close without a gap.
  Point at the end itself, or at the side of a tower or house: the wall ends in that building. A wall can start there too.
- **Other end** (Shift+K): the pointer holds the wall by its other end. Once a line is started, it faces the other way.
- **Ramps and stairs** made for a wall go onto it wherever the pointer is, flush with its walkway, on short pieces and curves too where there is room. Where
  the wall stands high over the ground, further flights are added down to it; one click queues them all. With Join off they snap as in the game.

The four are also buttons beside Confirm; the first three are settings of the mod. The line over the plate shows what the wall costs, foundation included. Place a gate
first, at the height you want: a wall joined to it takes its height. Keys can be changed under Settings, Controls; one that
another mod already uses is left out, so pick your own there.

It works with the game's walls and with walls of other mods, and only for walls you draw from now on. The walls are ordinary buildings: they stay when the
mod is removed. An order of more than 64 buildings, which a server would drop, is sent in parts.

The server and every player need the same build. It patches Meitou's wall tool by name (ten methods of `BuildMode`, one of `MeitouBuildWindow`), so test
it on every Meitou release; if one is missing it switches itself off and says so in the log.
