# Credits: the wagon and the speeder

The meshes, textures and icons of the animal-drawn wagon and the hover speeder (`beepsgarage_wagon_*`, `beepsgarage_harness_*`,
`beepsgarage_speeder_*`) are made by the scripts in this folder. They hold no mesh or texture from Mad Beep, from the harness
mod below or from the base game.

Owed in the mod's README, credits and Workshop text:

- **mightybush3**, [Meitou-Client-Harness](https://github.com/mightybush3/Meitou-Client-Harness): the animals' widths and the
  21.3 units between the shafts. The author asks for a credit with this link when the ideas are used.
- **deseven**, [Mad Beep](https://github.com/deseven/MeitouMadBeep) (AGPL-3.0): where the speeder's rider sits, holds and puts
  their feet comes from the offsets of Mad Beep's Bones, and the riding pose the speeder uses is Mad Beep's handlebar pose.

The speeder's core is our own, not Mad Beep's six cylinder: that mesh has 7832 triangles, and the whole speeder has to stay
under 9000. `ogre.py` is copied from our hand cart (`mods/hand-cart/art`).

## Making the files

    python3 build.py             # textures, materials, meshes and icons into ../assets
    python3 check.py             # holds them against the design
    python3 check.py --selftest  # spoils copies and sees the checks fail
    python3 render.py            # pictures into pictures/

numpy and Pillow; no Blender. `port.py` only overwrites the files it copies from Mad Beep; these stay.
`tops.py` (part of `build.py`) draws the two pictures of the vehicle window.
`broken.py` (also part of it) makes the damaged and wrecked items' icons: each part's icon, dulled, with a crack.
