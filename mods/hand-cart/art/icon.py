#!/usr/bin/env python3
"""The inventory icon, ../assets/icons/handcart_icon.png (in the package: icons/, where the game looks for icons): the cart
standing on its wheels, seen from above its left front, on a clear background, as the game's own item pictures are. Drawn from ../assets by render.py's rasteriser.

    python3 icon.py             # needs numpy and Pillow
"""
import os

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

import render

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(render.ASSETS, "icons", "handcart_icon.png")
SIZE = (400, 300)                    # 8 x 6 cells at 50 pixels
MARGIN = 8


def main():
    # Blurred a little: the atlas's grain is noise once a unit of the cart is a few pixels.
    textures = tuple(np.array(Image.fromarray(t).filter(ImageFilter.GaussianBlur(2.5))) for t in render.textures())
    body, wheel = render.load("handcart_body.mesh"), render.load("handcart_wheel.mesh")
    build = render.build
    cart = [body,
            render.placed(wheel, (build.WHEEL_X, build.HUB_Y, build.AXLE_Z), pitch=0.35),
            render.placed(wheel, (-build.WHEEL_X, build.HUB_Y, build.AXLE_Z), yaw=np.pi, pitch=1.3)]
    for part in cart:
        part["c"] = np.clip(part["c"] * 1.4, 0, 1)
    target = np.array((0.0, -2.5, 3.5))
    towards = build.unit(np.array((0.82, 0.55, 0.45)))
    big = render.render(cart, target + towards * 160, target, size=(1600, 1200), fov=14, textures=textures, ss=1, stage=False)
    big = big.crop(big.getchannel("A").getbbox())
    scale = min((SIZE[0] - 2 * MARGIN) / big.width, (SIZE[1] - 2 * MARGIN) / big.height)
    small = big.convert("RGBa").resize((round(big.width * scale), round(big.height * scale)), Image.LANCZOS).convert("RGBA")
    small = ImageEnhance.Contrast(small).enhance(1.12).filter(ImageFilter.UnsharpMask(1.2, 80, 2))
    icon = Image.new("RGBA", SIZE, (0, 0, 0, 0))
    icon.paste(small, ((SIZE[0] - small.width) // 2, (SIZE[1] - small.height) // 2))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    icon.save(OUT)
    print(OUT, small.size)


if __name__ == "__main__":
    main()
