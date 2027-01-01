#!/usr/bin/env python3
"""The wagon's and the speeder's pictures in the vehicle window (../assets/pictures): each seen straight from above, nose up, as a
flat shape with its edges drawn, in the colours of the other vehicles' pictures. The picture is `width` by `length` vehicle units
with its middle `middle` ahead of the vehicle's origin; src/Common.cs (Tops) and src/Wagon.cs (WagonMiddle) hold the same figures.

    python3 tops.py             # needs numpy and Pillow
"""
import os

import numpy as np
from PIL import Image

import render

OUT = os.path.join(render.ASSETS, "pictures")
HIGH = 512
FILL, LINE = (107, 97, 84, 115), (227, 219, 206, 255)

# file -> (the scene, width, length, middle)
TOPS = {
    "beepsgarage_wagon_top.png": (render.wagon_scene, 24, 64, 14),
    "beepsgarage_speeder_top.png": (render.speeder_scene, 11, 31, 0),
}


def top(scene, width, length, middle):
    ss = 2
    H = HIGH * ss
    W = round(HIGH * width / length) * ss
    objects = scene()
    P = np.concatenate([o["p"] for o in objects])
    base, tris = 0, []
    for o in objects:
        tris.append(o["i"] + base)
        base += len(o["p"])
    tris = np.concatenate(tris)
    unit = H / length
    # Seen from above: +x (its left) to the picture's left, +z (forward) up.
    screen = np.stack([W / 2 - P[:, 0] * unit, H / 2 - (P[:, 2] - middle) * unit], 1)
    zbuf = np.zeros((H, W))
    ids = np.full((H, W), -1)
    render.raster(W, H, screen, P[:, 1] + 100, tris, zbuf, ids, np.zeros((H, W, 3)))
    hit = ids >= 0
    # An edge: where the shape ends, or the height steps by more than a third of a unit.
    edge = np.zeros_like(hit)
    for axis in (0, 1):
        for shift in (1, 2, -1, -2):
            other_hit, other = np.roll(hit, shift, axis), np.roll(zbuf, shift, axis)
            edge |= hit & (~other_hit | (zbuf - other > 0.35))
    image = np.zeros((H, W, 4), np.uint8)
    image[hit] = FILL
    image[edge] = LINE
    return Image.fromarray(image, "RGBA").resize((W // ss, HIGH), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, spec in TOPS.items():
        top(*spec).save(os.path.join(OUT, name))
        print(f"pictures/{name}")


if __name__ == "__main__":
    main()
