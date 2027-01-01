# Hand cart (Meitou code mod, 0.2.0)

A two-wheeled cart that one character pulls: a load bed that holds about 80 raw iron, and room for one passenger lying in it.
The stronger the puller, the faster a loaded cart goes. It rolls over sand more easily than other vehicles.
Loaded, it creeps up hills and goes round what its puller can't push it up: a weak starter with a full load keeps to
gentle ground (some 8 degrees; half a load, 20), a strong one crosses over 20. On broken ground a weak starter's full
cart gets stuck and says so: carry less. A pack animal is faster, holds more and climbs more.

Needs the **VehicleFrameworkMP** mod (a modified version of deseven's Vehicle Framework). Needs Meitou 0.61.0 or newer.

## Getting one

- **Buy it** (about 1,000 cats before the shop's markup). Adventure shops, travel and boot shops, general trade shops and
  animal sellers stock it now and then, not at every restock.
- **Make it.** Research **Hand Cart** (tech level 1, one book, after Basic Weapon Smithing), then make it at a **Weapon
  Smith** from 4 iron plates.

The hand cart is an item (8 by 6 cells, 25 kg).

## Setting it down

Right-click the hand cart in a character's inventory. The cart appears in front of them, facing the same way, and the item
is used up. The item stays where it is, and you are told why, when:

- there is no room: a wall, a drop, steep or uneven ground or another vehicle;
- the spot or the character is in water, or indoors;
- the character is down, carried, locked up, sitting, in a bed or on a vehicle.

On a server the cart belongs to your clan. Another clan, or bandits with the Beep's Garage mod, can take it while nobody of yours
is in it or within 50 m; you are told, and can take it back. While your whole clan is offline it is safe at your own outpost. The
server's settings change this, or switch theft off.

## Picking it up

With one of your characters selected, right-click the cart and choose **Pick up**. The nearest one walks over, the cart
goes, and the hand cart item is back in their inventory. The cart must be empty, undamaged, with nobody pulling it or
lying in it, and the character needs 8 by 6 free cells.

A destroyed cart drops everything it held, and its wreck can be picked up as 2 iron plates.

## Install

1. Close the game. Unzip `VehicleFrameworkMP` and `HandCart` into `Kenshi/mods/`.
2. Tick both in the Meitou launcher's Mods page, the framework above the cart.
3. Multiplayer: the server and every player need both, in the same versions.

## Licence and source

GNU Affero General Public License 3.0 (`LICENSE`), as it is built on the framework. The source is in `source.zip`.

## Build

Build the framework fork first (`./build.sh build` there), then `tools/package.sh hand-cart`. From
`source.zip`: `dotnet build src/HandCart.csproj -c Release -p:VehicleFrameworkDll=<path to VehicleFramework.dll>`. The
meshes and textures are made by `art/build.py`, the inventory icon by `art/icon.py`.
