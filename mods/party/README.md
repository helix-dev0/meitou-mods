# Party

A movable window for a clan on a Meitou server: who is online, how their characters are doing, and who controls which squad.

- **The party window:** online clanmates with portrait, status and health (the worst body part). The strip with an arrow
  below one shows the rest of the squads whose list names them. Click: the character panel shows their health and stats. Double click: the camera goes there and follows; again, or moving the camera, stops
  it. **`>>` beside a clanmate:** the characters you have selected walk after them, the game's own Follow order. A move order, Stop or a fight ends it.
  Nothing in the window selects or orders a clanmate.
- **Move it** by its title, collapse it with the arrow (its title then shows who is in trouble), close it with X. **Ctrl+P** (Settings, Controls) toggles it.
- **The cog opens Squad settings:** each squad you control. **Private**: only you; it leaves the world when you log off. **Shared**: the whole clan;
  it stays while anyone is on. A tick per clanmate, and "Set as main" for the character your clanmates see for you. Giving control asks for a second
  click.
- **Clicking a clanmate anywhere shows their health and stats:** in the world, a portrait, a box around them or their squad's tab (its leader). Meitou
  tries to select them, is refused and shows your own character again. A click on your own portrait or the ground goes back.
- **The squad bar shows only the squads you control:** yours and the shared ones. "Squad bar: also show clanmates' private squads" in the mod's
  settings brings the others back.
- **The clan's owner obeys the lists too.** Without the mod, Meitou lets the owner control every squad. An owner-only squad stays the owner's.
  An owner who steps back from a squad in Meitou's own Squads tab (0.57.0 and newer) shows as off in the settings; a clanmate gives it back with their tick
  or Shared. The owner's ticks there for other players leave the owner's own control as it was.
- **Private stays private.** A Leader (0.61.0 and newer) can use Meitou's ticks only on a squad they control, and a private squad leaves the world with
  its player even when it holds one of the owner's own characters (0.58.0 and newer).

In the Meitou interface it is a dock of the HUD: it takes your theme, scale and bar colours, and Meitou's HUD editor moves, scales and hides it. In the
classic interface it is a Kenshi window, with the squad settings folded away at its bottom.

The server and every player need the same build; a player with another one is refused.

Console: `party` (state), `party private|shared <squad>`, `party allow|deny <squad> <seat>`, `party main|look|follow|after <slot.gen>` (follow: the camera; after: your selection), `party window|collapse`.
It patches eleven Meitou internals (who controls a squad five times, the portraits twice, the click three times, the squad tabs) and uses others by name, so test it on every Meitou release.
