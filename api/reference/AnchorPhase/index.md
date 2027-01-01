# AnchorPhase

Enum in `VehicleFramework.Vehicles`

Where one of a hull's anchors is (`VehicleAnchors`).

## Values

| Value | Meaning |
|---|---|
| `Stowed = 0` | In its place on the hull ([`AnchorPlace.Stowed`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorPlace/)). |
| `Waiting = 1` | Still in its place, about to be let go (each anchor waits its own while after the order). |
| `Falling = 2` | Falling to the bed. |
| `Down = 3` | On the bed, dug in: its chain holds the hull. |
| `Hauling = 4` | Being hauled up to its place: hanging under the hawse on the line still out, then running into its place. |
| `Heaving = 5` | Still on the bed while its line is hauled in, until it breaks out (and is `Hauling`): the hull is free to go, and one that lies still is drawn over the anchor by the shortening line. |
