#!/usr/bin/env python3
"""The inventory icons in ../assets/icons, drawn from the built meshes by render.py's rasteriser: each item seen from above its
front left on a clear background, as the hand cart's icon is. 50 pixels an inventory cell.

    python3 icon.py             # needs numpy and Pillow
"""
import os

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

import render

OUT = os.path.join(render.ASSETS, "icons")
MARGIN = 6

# icon file -> (mesh, cells across, cells down, the direction it is seen from)
ICONS = {
    "beepsgarage-frame-wagon.png": ("beepsgarage_wagon_frame_item.mesh", 8, 6, (0.8, 0.75, 0.45)),
    "beepsgarage-wagon-wheels.png": ("beepsgarage_wagon_wheels_item.mesh", 4, 4, (0.8, 0.6, 0.55)),
    "beepsgarage-harness.png": ("beepsgarage_harness_item.mesh", 4, 3, (0.5, 0.8, 0.6)),
    "beepsgarage-frame-speeder.png": ("beepsgarage_speeder_frame_item.mesh", 8, 6, (0.95, 0.42, 0.42)),
    "beepsgarage-hover-unit.png": ("beepsgarage_speeder_hover.mesh", 4, 4, (0.7, 0.62, 0.6)),
    "beepsgarage-engine-speeder.png": ("beepsgarage_speeder_core.mesh", 5, 4, (0.85, 0.55, 0.55)),
}


def icon(mesh, width, height, towards):
    size = (width * 50, height * 50)
    part = render.load(mesh)
    # Blurred a little: the atlas's grain is noise once a unit of the item is a few pixels.
    part["tex"] = tuple(np.array(Image.fromarray(t).filter(ImageFilter.GaussianBlur(2.0))) for t in part["tex"])
    part["c"] = np.clip(part["c"] * 1.3, 0, 1)
    big = render.render([part], towards, size=(1200, 1200), fov=14, ss=1)
    big = big.crop(big.getchannel("A").getbbox())
    scale = min((size[0] - 2 * MARGIN) / big.width, (size[1] - 2 * MARGIN) / big.height)
    small = big.convert("RGBa").resize((max(1, round(big.width * scale)), max(1, round(big.height * scale))),
                                       Image.LANCZOS).convert("RGBA")
    small = ImageEnhance.Contrast(small).enhance(1.12).filter(ImageFilter.UnsharpMask(1.2, 80, 2))
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.paste(small, ((size[0] - small.width) // 2, (size[1] - small.height) // 2))
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, spec in ICONS.items():
        icon(*spec).save(os.path.join(OUT, name))
        print(f"icons/{name}: {spec[1]} x {spec[2]} cells")


if __name__ == "__main__":
    main()
