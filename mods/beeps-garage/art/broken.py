#!/usr/bin/env python3
"""The icons of the damaged and wrecked items: each part's icon in ../assets/icons, dulled and with a red crack across it, named by the
broken item's id (src/Parts.cs BrokenId). Run it after port.py and build.py, which make the icons it starts from.

    python3 broken.py            # needs Pillow
"""
import glob
import os
import random

from PIL import Image, ImageDraw, ImageEnhance

ICONS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "icons")
BROKEN = ("-damaged", "-wrecked")


def crack(size, seed):
    """A jagged line from one corner towards the other, with two short branches, drawn large and scaled down."""
    big = (size[0] * 4, size[1] * 4)
    layer = Image.new("RGBA", big, (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    rng = random.Random(seed)
    unit = min(big)
    points = [(big[0] * (0.12 + 0.76 * i / 7) + rng.uniform(-0.07, 0.07) * unit,
               big[1] * (0.86 - 0.72 * i / 7) + rng.uniform(-0.09, 0.09) * unit) for i in range(8)]
    lines = [points] + [[points[i], (points[i][0] + rng.uniform(0.08, 0.2) * unit, points[i][1] + rng.uniform(0.05, 0.18) * unit)]
                        for i in (2, 5)]
    for width, colour in ((max(20, unit // 20), (20, 8, 6, 255)), (max(10, unit // 40), (215, 52, 36, 255))):
        for line in lines:
            draw.line(line, fill=colour, width=width, joint="curve")
    return layer.resize(size, Image.LANCZOS)


def main():
    for path in sorted(glob.glob(os.path.join(ICONS, "beepsgarage-*.png"))):
        name = os.path.splitext(os.path.basename(path))[0]
        if name.endswith(BROKEN):
            continue
        icon = Image.open(path).convert("RGBA")
        dull = ImageEnhance.Brightness(ImageEnhance.Color(icon).enhance(0.45)).enhance(0.8)
        dull.putalpha(icon.getchannel("A"))
        dull.alpha_composite(crack(icon.size, name))
        suffix = "-wrecked" if name.startswith("beepsgarage-frame-") else "-damaged"
        dull.save(os.path.join(ICONS, name + suffix + ".png"), optimize=True)


if __name__ == "__main__":
    main()
