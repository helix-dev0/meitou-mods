#!/usr/bin/env python3
"""Makes the wagon's and the speeder's meshes, textures, materials and icons in ../assets. Everything is generated here; no game
asset and no other mod's asset is read. art/port.py leaves these files be.

    python3 build.py            # needs numpy and Pillow
"""
import os

import numpy as np

import broken
import icon
import ogre
import speeder
import textures
import tops
import wagon

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "..", "assets")
LOD_DISTANCE = 550.0    # units; past it nails, lashings and other small things go, as on the hand cart

MATERIALS = {"wagon": "BeepsGarageWagonScrap", "speeder": "BeepsGarageSpeederScrap"}

# file name -> (builder, atlas)
MESHES = {
    "beepsgarage_wagon_body.mesh": (wagon.body, "wagon"),
    "beepsgarage_wagon_wheel_front.mesh": (wagon.wheel_front, "wagon"),
    "beepsgarage_wagon_wheel_rear.mesh": (wagon.wheel_rear, "wagon"),
    "beepsgarage_harness_fitted.mesh": (wagon.harness, "wagon"),
    "beepsgarage_wagon_frame_item.mesh": (wagon.frame_item, "wagon"),
    "beepsgarage_wagon_wheels_item.mesh": (wagon.wheels_item, "wagon"),
    "beepsgarage_harness_item.mesh": (wagon.harness_item, "wagon"),
    "beepsgarage_speeder_body.mesh": (speeder.body, "speeder"),
    "beepsgarage_speeder_hover.mesh": (speeder.hover, "speeder"),
    "beepsgarage_speeder_core.mesh": (speeder.core, "speeder"),
    "beepsgarage_speeder_frame_item.mesh": (speeder.frame_item, "speeder"),
}


def texture_names(atlas):
    return f"beepsgarage_{atlas}_diffuse.dds", f"beepsgarage_{atlas}_normal.dds"


def material_script(atlas):
    diffuse, normal = texture_names(atlas)
    return f"""// The {atlas}'s one material: an atlas made by art/textures.py. Vertex colours carry the weathering.
material {MATERIALS[atlas]}
{{
\ttechnique
\t{{
\t\tpass
\t\t{{
\t\t\tdiffuse vertexcolour
\t\t\ttexture_unit diffuse
\t\t\t{{
\t\t\t\ttexture {diffuse}
\t\t\t}}
\t\t\ttexture_unit normal
\t\t\t{{
\t\t\t\ttexture {normal}
\t\t\t}}
\t\t}}
\t}}
}}
"""


def main():
    for folder in ("meshes", "materials", "textures", "icons"):
        os.makedirs(os.path.join(ASSETS, folder), exist_ok=True)
    for atlas, make in (("wagon", textures.wagon_atlas), ("speeder", textures.speeder_atlas)):
        for name, image in zip(texture_names(atlas), make().make()):
            ogre.write_dds(os.path.join(ASSETS, "textures", name), image)
        with open(os.path.join(ASSETS, "materials", f"beepsgarage_{atlas}_scrap.material"), "w") as f:
            f.write(material_script(atlas))
    for name, (make, atlas) in MESHES.items():
        m = make()
        vertices, indices = m.arrays()
        low = m.lod_indices()
        ogre.write_mesh(os.path.join(ASSETS, "meshes", name), vertices, indices, MATERIALS[atlas], lod=[(LOD_DISTANCE, low)])
        lo, hi = vertices["p"].min(0), vertices["p"].max(0)
        print(f"{name}: {len(vertices)} vertices, {len(indices) // 3} triangles ({len(low) // 3} distant), "
              f"bounds {np.round(lo, 2).tolist()} .. {np.round(hi, 2).tolist()}")
    icon.main()
    tops.main()
    broken.main()


if __name__ == "__main__":
    main()
