"""The cart's one texture atlas, made from noise: colour (alpha = shine) and a normal map.

REGIONS are pixel boxes (x0, y0, x1, y1) in the 1024 x 1024 atlas; build.py maps faces into them.
"""
import numpy as np

SIZE = 1024
PX_PER_UNIT = 48.0  # texel density along and across every mapped face

REGIONS = {
    # full width, so their u may wrap: long planks and poles
    "plank0": (0, 0, 1024, 128),
    "plank1": (0, 128, 1024, 256),
    "plank2": (0, 256, 1024, 384),
    "plank3": (0, 384, 1024, 512),
    "beam": (0, 512, 1024, 640),
    "iron": (0, 640, 1024, 768),      # rusty iron strip, wraps
    "plate": (0, 768, 512, 1024),     # sheet scrap with old paint
    "endgrain": (512, 768, 640, 896),
    "rope": (512, 896, 1024, 960),    # twisted rope, wraps over half width
    "cloth": (640, 768, 1024, 896),
    "dark": (512, 960, 1024, 1024),   # forged dark iron
}

WOOD_SHADE = 0.69  # the game's sun is bright: darker than it looks right flat

rng = np.random.default_rng(20261225)


def noise(h, w, cy, cx):
    """Value noise of cells cy x cx pixels over h x w, tiling."""
    gh, gw = max(1, int(round(h / cy))), max(1, int(round(w / cx)))
    g = rng.random((gh, gw)).astype(np.float32)
    ys = np.arange(h) * gh / h
    xs = np.arange(w) * gw / w
    y0, x0 = ys.astype(int), xs.astype(int)
    ty, tx = ys - y0, xs - x0
    ty, tx = ty * ty * (3 - 2 * ty), tx * tx * (3 - 2 * tx)
    y1, x1 = (y0 + 1) % gh, (x0 + 1) % gw
    a = g[y0][:, x0] * (1 - tx) + g[y0][:, x1] * tx
    b = g[y1][:, x0] * (1 - tx) + g[y1][:, x1] * tx
    return a * (1 - ty[:, None]) + b * ty[:, None]


def fbm(h, w, cy, cx, octaves=4, gain=0.55):
    out, amp, total = np.zeros((h, w), np.float32), 1.0, 0.0
    for _ in range(octaves):
        out += amp * noise(h, w, max(cy, 1), max(cx, 1))
        total += amp
        amp *= gain
        cy, cx = cy / 2, cx / 2
    return out / total


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a + (np.asarray(b, np.float32) - a) * t[..., None]


def solid(h, w, c):
    return np.ones((h, w, 3), np.float32) * np.asarray(c, np.float32)


def line(mask, x0, y0, x1, y1, width):
    """Adds a soft wrapped-in-x line into mask."""
    h, w = mask.shape
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for t in np.linspace(0, 1, n):
        x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        r = width * (1 - 0.8 * abs(2 * t - 1) ** 2)
        for yy in range(int(y - r - 1), int(y + r + 2)):
            if 0 <= yy < h:
                for xx in range(int(x - r - 1), int(x + r + 2)):
                    d = np.hypot(xx - x, yy - y)
                    mask[yy, xx % w] = max(mask[yy, xx % w], np.clip(r - d + 0.5, 0, 1))


def disc(mask, x, y, r, soft=1.0):
    h, w = mask.shape
    yy, xx = np.mgrid[0:h, 0:w]
    dx = np.minimum(np.abs(xx - x), w - np.abs(xx - x))
    d = np.hypot(dx, yy - y)
    np.maximum(mask, np.clip((r - d) / soft + 0.5, 0, 1), out=mask)


def wood(h, w, base, pale, bleach, knots=3, cracks=14):
    """Weathered sawn plank, grain along x."""
    warp = (fbm(h, w, 64, 260, 3) - 0.5) * 34
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    knot_mask = np.zeros((h, w), np.float32)
    for _ in range(knots):
        kx, ky = rng.uniform(0, w), rng.uniform(h * 0.2, h * 0.8)
        dx = np.minimum(np.abs(xx - kx), w - np.abs(xx - kx)) / 3.2
        dy = yy - ky
        d = np.hypot(dx, dy)
        r = rng.uniform(5, 11)
        warp += np.sign(dy) * r * 1.8 * np.exp(-(d / (r * 1.9)) ** 2)
        knot_mask = np.maximum(knot_mask, smooth(r, r * 0.35, d))
    gy = np.clip(yy + warp + h, 0, 4 * h)
    rings = noise(4 * h + 1, 8, 5.5, 8)[:, 0][gy.astype(int)]
    rings2 = noise(4 * h + 1, 8, 2.0, 8)[:, 0][gy.astype(int)]
    streak = fbm(h, w, 2.5, 90, 3)
    grain = smooth(0.40, 0.72, rings * 0.45 + streak * 0.55)
    col = mix(solid(h, w, base), np.asarray(base, np.float32) * 0.73, grain)
    col *= (0.93 + 0.14 * rings2[..., None])
    col *= (0.90 + 0.20 * streak[..., None])
    # sun bleach: silver-grey patches that keep the grain
    sun = smooth(0.38, 0.72, fbm(h, w, 70, 220, 4)) * bleach
    col = mix(col, pale, sun * (1 - 0.55 * grain))
    col = mix(col, (52, 36, 24), knot_mask * 0.85)
    crack = np.zeros((h, w), np.float32)
    for _ in range(cracks):
        x, y = rng.uniform(0, w), rng.uniform(3, h - 3)
        length = rng.uniform(25, 190)
        line(crack, x, y, x + length, y + rng.uniform(-5, 5), rng.uniform(0.7, 1.9))
    col = mix(col, (38, 28, 20), crack * 0.9)
    # ingrained dirt and old stains
    dirt = smooth(0.52, 0.78, fbm(h, w, 44, 70, 5))
    col = mix(col, (96, 70, 46), dirt * 0.45)
    col *= (0.90 + 0.20 * noise(h, w, 2, 2)[..., None])
    col *= (0.84 + 0.32 * fbm(h, w, 40, 40, 4)[..., None])
    col = mix(col, col.mean(-1, keepdims=True) * (1.04, 1.0, 0.93), np.full((h, w), 0.18, np.float32))
    # worn, darkened long edges
    edge = smooth(10, 0, np.minimum(yy, h - 1 - yy) + (fbm(h, w, 8, 24, 3) - 0.5) * 10)
    col = mix(col, (60, 46, 33), edge * 0.55)
    height = -grain * 0.9 - crack * 3.0 + streak * 0.6 - edge * 1.6 + knot_mask * 0.5
    gloss = np.full((h, w), 8.0, np.float32) + sun * 4
    return col, gloss, height


def rust(h, w, metal, amount=0.5, gloss_metal=60.0):
    col = solid(h, w, metal) * (0.8 + 0.4 * fbm(h, w, 30, 40, 4)[..., None])
    blotch = fbm(h, w, 46, 60, 5, 0.65)
    r = smooth(0.62 - amount * 0.35, 0.72 - amount * 0.25, blotch)
    tone = fbm(h, w, 14, 18, 4, 0.7)
    rc = mix(solid(h, w, (84, 52, 36)), (132, 82, 50), smooth(0.35, 0.7, tone))
    rc = mix(rc, (60, 36, 27), smooth(0.55, 0.75, fbm(h, w, 24, 30, 4)))
    col = mix(col, rc, r * 0.95)
    col *= (0.86 + 0.28 * noise(h, w, 2, 2)[..., None])
    pits = smooth(0.7, 0.86, fbm(h, w, 5, 5, 2)) * r
    col = mix(col, (36, 24, 18), pits)
    scratch = np.zeros((h, w), np.float32)
    for _ in range(int(h * w / 2600)):
        x, y = rng.uniform(0, w), rng.uniform(1, h - 1)
        line(scratch, x, y, x + rng.uniform(-30, 30), y + rng.uniform(-9, 9), rng.uniform(0.5, 1.0))
    col = mix(col, (172, 160, 142), scratch * (1 - r) * 0.6)
    height = -pits * 2.0 + r * 0.8 + tone * r * 1.2 - scratch * 0.6
    gloss = gloss_metal * (1 - r) + 10 * r
    return col, gloss, height


def plate(h, w):
    col, gloss, height = rust(h, w, (106, 101, 92), 0.45, 55)
    # flaking old paint, a faded ochre, over part of the sheet
    paint = smooth(0.5, 0.55, fbm(h, w, 60, 90, 5, 0.68)) * smooth(0.25, 0.6, fbm(h, w, 130, 160, 2))
    col = mix(col, (150, 112, 62), paint * 0.8)
    height += paint * 0.9
    holes = np.zeros((h, w), np.float32)
    for x in range(20, w, 62):
        for y in (14, h // 2 + 6, h - 16):
            disc(holes, x + rng.uniform(-5, 5), y + rng.uniform(-3, 3), 4.5)
    col = mix(col, (40, 28, 22), holes)
    height += holes * 2.0
    return col, gloss, height


def rope(h, w):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    # 16 twists across the region's width, strands around the whole circumference (v)
    phase = (xx * 24 / w + yy * 3 / h) % 1.0
    ridge = np.sin(phase * np.pi)
    col = mix(solid(h, w, (78, 64, 48)), (148, 130, 100), ridge ** 0.8)
    col *= (0.8 + 0.4 * fbm(h, w, 3, 14, 3)[..., None])
    col *= (0.85 + 0.3 * fbm(h, w, 30, 60, 3)[..., None])
    return col, np.full((h, w), 6.0, np.float32), ridge * 4.0


def cloth(h, w):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    weave = 0.5 + 0.25 * np.sin(xx * 1.9) + 0.25 * np.sin(yy * 1.9)
    col = solid(h, w, (128, 110, 86)) * (0.82 + 0.28 * weave[..., None])
    col = mix(col, (178, 158, 124), smooth(0.45, 0.75, fbm(h, w, 50, 60, 4)) * 0.7)
    col = mix(col, (84, 58, 40), smooth(0.55, 0.78, fbm(h, w, 30, 36, 5)) * 0.65)
    col *= (0.85 + 0.3 * fbm(h, w, 8, 8, 3)[..., None])
    height = weave * 0.8 + fbm(h, w, 20, 14, 3) * 3
    return col, np.full((h, w), 5.0, np.float32), height


def endgrain(h, w):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.hypot(xx - w * 0.42, yy - h * 0.6) + (fbm(h, w, 20, 20, 3) - 0.5) * 14
    rings = smooth(0.1, 0.9, 0.5 + 0.5 * np.sin(d * 0.75))
    col = mix(solid(h, w, (132, 104, 74)), (78, 56, 38), rings * 0.8)
    col *= (0.8 + 0.4 * fbm(h, w, 5, 5, 3)[..., None])
    crack = np.zeros((h, w), np.float32)
    for a in rng.uniform(0, 2 * np.pi, 7):
        line(crack, w * 0.42, h * 0.6, w * 0.42 + np.cos(a) * 60, h * 0.6 + np.sin(a) * 60, 1.4)
    col = mix(col, (36, 26, 18), crack)
    return col, np.full((h, w), 6.0, np.float32), -crack * 3 - rings


def make_atlas():
    """(colour RGBA with shine in alpha, normal map as DXT5nm-style RGBA: y in RGB, x in alpha)."""
    col = np.zeros((SIZE, SIZE, 3), np.float32)
    gloss = np.zeros((SIZE, SIZE), np.float32)
    height = np.zeros((SIZE, SIZE), np.float32)

    def put(name, made, shade=1.0):
        x0, y0, x1, y1 = REGIONS[name]
        col[y0:y1, x0:x1], gloss[y0:y1, x0:x1], height[y0:y1, x0:x1] = made
        col[y0:y1, x0:x1] *= shade

    put("plank0", wood(128, 1024, (146, 120, 90), (178, 167, 146), 0.9), WOOD_SHADE)
    put("plank1", wood(128, 1024, (128, 96, 66), (164, 150, 128), 0.75, knots=4), WOOD_SHADE)
    put("plank2", wood(128, 1024, (158, 130, 96), (188, 174, 150), 0.95, knots=2, cracks=20), WOOD_SHADE)
    put("plank3", wood(128, 1024, (112, 82, 56), (150, 134, 112), 0.6, knots=3, cracks=18), WOOD_SHADE)
    put("beam", wood(128, 1024, (110, 80, 54), (148, 130, 106), 0.55, knots=5, cracks=20), WOOD_SHADE)
    put("iron", rust(128, 1024, (94, 88, 80), 0.46))
    put("plate", plate(256, 512))
    put("endgrain", endgrain(128, 128), 0.58)
    put("rope", rope(64, 512), 0.68)
    put("cloth", cloth(128, 384), 0.86)
    put("dark", rust(64, 512, (70, 66, 62), 0.3, 80))

    diffuse = np.dstack([np.clip(col, 0, 255), np.clip(gloss, 0, 255)]).round().astype(np.uint8)

    # Tangent-space normal: x along +u, y along +v (down the image), as build.py's tangents are made.
    du = np.zeros_like(height)
    dv = np.zeros_like(height)
    for x0, y0, x1, y1 in REGIONS.values():
        h = height[y0:y1, x0:x1]
        dvr, dur = np.gradient(h)
        du[y0:y1, x0:x1], dv[y0:y1, x0:x1] = dur, dvr
    n = np.dstack([-du * 0.55, -dv * 0.55, np.ones_like(du)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    x = np.clip((n[..., 0] * 0.5 + 0.5) * 255, 0, 255).round().astype(np.uint8)
    y = np.clip((n[..., 1] * 0.5 + 0.5) * 255, 0, 255).round().astype(np.uint8)
    normal = np.dstack([y, y, y, x])
    return diffuse, normal
