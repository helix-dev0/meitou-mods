"""The wagon's and the speeder's texture atlases, made from noise: colour (alpha = shine) and a normal map. The noise, wood, rust
and rope makers are the hand cart's (mods/hand-cart/art/textures.py).

An atlas names its regions as pixel boxes (x0, y0, x1, y1) in 1024 x 1024; kit.py maps faces into them. A region as wide as the
atlas wraps, so long planks, straps and tubes keep their texel density.
"""
import numpy as np

SIZE = 1024
PX_PER_UNIT = 48.0  # texel density along and across every mapped face


def noise(rng, h, w, cy, cx):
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


class Maker:
    """The material makers over one random stream; each returns (colour, shine, height)."""

    def __init__(self, seed):
        self.rng = np.random.default_rng(seed)

    def noise(self, h, w, cy, cx):
        return noise(self.rng, h, w, cy, cx)

    def fbm(self, h, w, cy, cx, octaves=4, gain=0.55):
        out, amp, total = np.zeros((h, w), np.float32), 1.0, 0.0
        for _ in range(octaves):
            out += amp * self.noise(h, w, max(cy, 1), max(cx, 1))
            total += amp
            amp *= gain
            cy, cx = cy / 2, cx / 2
        return out / total

    def scratches(self, h, w, count, length=30, lift=9):
        mask = np.zeros((h, w), np.float32)
        for _ in range(count):
            x, y = self.rng.uniform(0, w), self.rng.uniform(1, h - 1)
            line(mask, x, y, x + self.rng.uniform(-length, length), y + self.rng.uniform(-lift, lift), self.rng.uniform(0.5, 1.0))
        return mask

    def wood(self, h, w, base, pale, bleach, knots=3, cracks=14):
        """Weathered sawn plank, grain along x."""
        rng, fbm = self.rng, self.fbm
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
        rings = self.noise(4 * h + 1, 8, 5.5, 8)[:, 0][gy.astype(int)]
        rings2 = self.noise(4 * h + 1, 8, 2.0, 8)[:, 0][gy.astype(int)]
        streak = fbm(h, w, 2.5, 90, 3)
        grain = smooth(0.40, 0.72, rings * 0.45 + streak * 0.55)
        col = mix(solid(h, w, base), np.asarray(base, np.float32) * 0.73, grain)
        col *= (0.93 + 0.14 * rings2[..., None])
        col *= (0.90 + 0.20 * streak[..., None])
        sun = smooth(0.38, 0.72, fbm(h, w, 70, 220, 4)) * bleach
        col = mix(col, pale, sun * (1 - 0.55 * grain))
        col = mix(col, (52, 36, 24), knot_mask * 0.85)
        crack = np.zeros((h, w), np.float32)
        for _ in range(cracks):
            x, y = rng.uniform(0, w), rng.uniform(3, h - 3)
            length = rng.uniform(25, 190)
            line(crack, x, y, x + length, y + rng.uniform(-5, 5), rng.uniform(0.7, 1.9))
        col = mix(col, (38, 28, 20), crack * 0.9)
        dirt = smooth(0.52, 0.78, fbm(h, w, 44, 70, 5))
        col = mix(col, (96, 70, 46), dirt * 0.45)
        col *= (0.90 + 0.20 * self.noise(h, w, 2, 2)[..., None])
        col *= (0.84 + 0.32 * fbm(h, w, 40, 40, 4)[..., None])
        col = mix(col, col.mean(-1, keepdims=True) * (1.04, 1.0, 0.93), np.full((h, w), 0.18, np.float32))
        edge = smooth(10, 0, np.minimum(yy, h - 1 - yy) + (fbm(h, w, 8, 24, 3) - 0.5) * 10)
        col = mix(col, (60, 46, 33), edge * 0.55)
        height = -grain * 0.9 - crack * 3.0 + streak * 0.6 - edge * 1.6 + knot_mask * 0.5
        gloss = np.full((h, w), 8.0, np.float32) + sun * 4
        return col, gloss, height

    def rust(self, h, w, metal, amount=0.5, gloss_metal=60.0):
        fbm = self.fbm
        col = solid(h, w, metal) * (0.8 + 0.4 * fbm(h, w, 30, 40, 4)[..., None])
        blotch = fbm(h, w, 46, 60, 5, 0.65)
        r = smooth(0.62 - amount * 0.35, 0.72 - amount * 0.25, blotch)
        tone = fbm(h, w, 14, 18, 4, 0.7)
        rc = mix(solid(h, w, (84, 52, 36)), (132, 82, 50), smooth(0.35, 0.7, tone))
        rc = mix(rc, (60, 36, 27), smooth(0.55, 0.75, fbm(h, w, 24, 30, 4)))
        col = mix(col, rc, r * 0.95)
        col *= (0.86 + 0.28 * self.noise(h, w, 2, 2)[..., None])
        pits = smooth(0.7, 0.86, fbm(h, w, 5, 5, 2)) * r
        col = mix(col, (36, 24, 18), pits)
        scratch = self.scratches(h, w, int(h * w / 2600))
        col = mix(col, (172, 160, 142), scratch * (1 - r) * 0.6)
        height = -pits * 2.0 + r * 0.8 + tone * r * 1.2 - scratch * 0.6
        gloss = gloss_metal * (1 - r) + 10 * r
        return col, gloss, height

    def painted(self, h, w, paint_colour, cover=0.5, rivets=True):
        """Sheet scrap: rusty metal under flaking old paint, a row of rivets near each long edge."""
        col, gloss, height = self.rust(h, w, (106, 101, 92), 0.45, 55)
        paint = smooth(cover, cover + 0.05, self.fbm(h, w, 60, 90, 5, 0.68)) * smooth(0.2, 0.55, self.fbm(h, w, 130, 160, 2))
        tone = 0.82 + 0.36 * self.fbm(h, w, 30, 50, 4)[..., None]
        col = mix(col, np.asarray(paint_colour, np.float32) * tone, paint * 0.9)
        height += paint * 0.9
        if rivets:
            holes = np.zeros((h, w), np.float32)
            for x in range(20, w, 62):
                for y in (14, h - 16):
                    disc(holes, x + self.rng.uniform(-5, 5), y + self.rng.uniform(-3, 3), 4.5)
            col = mix(col, (40, 28, 22), holes)
            height += holes * 2.0
        return col, gloss, height

    def rope(self, h, w):
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        phase = (xx * 48 / w + yy * 3 / h) % 1.0
        ridge = np.sin(phase * np.pi)
        col = mix(solid(h, w, (78, 64, 48)), (148, 130, 100), ridge ** 0.8)
        col *= (0.8 + 0.4 * self.fbm(h, w, 3, 14, 3)[..., None])
        col *= (0.85 + 0.3 * self.fbm(h, w, 30, 60, 3)[..., None])
        return col, np.full((h, w), 6.0, np.float32), ridge * 4.0

    def cloth(self, h, w, base=(128, 110, 86)):
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        weave = 0.5 + 0.25 * np.sin(xx * 1.9) + 0.25 * np.sin(yy * 1.9)
        col = solid(h, w, base) * (0.82 + 0.28 * weave[..., None])
        col = mix(col, np.asarray(base, np.float32) * 1.38, smooth(0.45, 0.75, self.fbm(h, w, 50, 60, 4)) * 0.7)
        col = mix(col, (84, 58, 40), smooth(0.55, 0.78, self.fbm(h, w, 30, 36, 5)) * 0.65)
        col *= (0.85 + 0.3 * self.fbm(h, w, 8, 8, 3)[..., None])
        height = weave * 0.8 + self.fbm(h, w, 20, 14, 3) * 3
        return col, np.full((h, w), 5.0, np.float32), height

    def leather(self, h, w, base=(82, 60, 45), stitched=True):
        """Old tanned hide: creases, worn pale patches, a row of stitches along each long edge."""
        fbm = self.fbm
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        grain = fbm(h, w, 4, 5, 3)
        col = solid(h, w, base) * (0.8 + 0.4 * grain[..., None])
        col = mix(col, np.asarray(base, np.float32) * 1.5, smooth(0.52, 0.75, fbm(h, w, 40, 90, 4)) * 0.65)
        col = mix(col, (40, 26, 18), smooth(0.56, 0.8, fbm(h, w, 34, 50, 5)) * 0.7)
        crease = self.scratches(h, w, int(h * w / 1500), 26, 14)
        col = mix(col, (50, 32, 22), crease * 0.75)
        height = grain * 1.2 - crease * 1.6
        if stitched:
            thread = np.zeros((h, w), np.float32)
            for y in (11, h - 12):
                for x in range(4, w, 22):
                    line(thread, x, y, x + 12, y + self.rng.uniform(-1, 1), 2.0)
            col = mix(col, (178, 158, 120), thread * 0.8)
            height += thread * 1.6
        return col, np.full((h, w), 18.0, np.float32), height

    def endgrain(self, h, w):
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        d = np.hypot(xx - w * 0.42, yy - h * 0.6) + (self.fbm(h, w, 20, 20, 3) - 0.5) * 14
        rings = smooth(0.1, 0.9, 0.5 + 0.5 * np.sin(d * 0.75))
        col = mix(solid(h, w, (132, 104, 74)), (78, 56, 38), rings * 0.8)
        col *= (0.8 + 0.4 * self.fbm(h, w, 5, 5, 3)[..., None])
        crack = np.zeros((h, w), np.float32)
        for a in self.rng.uniform(0, 2 * np.pi, 7):
            line(crack, w * 0.42, h * 0.6, w * 0.42 + np.cos(a) * 60, h * 0.6 + np.sin(a) * 60, 1.4)
        col = mix(col, (36, 26, 18), crack)
        return col, np.full((h, w), 6.0, np.float32), -crack * 3 - rings

    def ancient(self, h, w):
        """The old world's alloy: pale, smooth, panel seams, little rust."""
        col = solid(h, w, (146, 150, 138)) * (0.86 + 0.28 * self.fbm(h, w, 40, 60, 4)[..., None])
        stain = smooth(0.55, 0.75, self.fbm(h, w, 50, 70, 5, 0.65))
        col = mix(col, (112, 88, 62), stain * 0.7)
        seam = np.zeros((h, w), np.float32)
        for x in range(30, w, 128):
            line(seam, x, 0, x, h - 1, 2.2)
            line(seam, x + 24, h * 0.5, x + 104, h * 0.5, 1.6)
        for y in (18, h - 19):
            seam[y - 1:y + 2] = 1
        col = mix(col, (52, 52, 48), seam * 0.85)
        scratch = self.scratches(h, w, int(h * w / 2200))
        col = mix(col, (205, 205, 190), scratch * 0.55)
        return col, 90 - stain * 70, -seam * 2.5 - scratch * 0.5

    def glow(self, h, w):
        """The light in the old machines: a pale blue that the vertex colours leave bright."""
        yy = np.mgrid[0:h, 0:w][0].astype(np.float32)
        band = np.sin(np.pi * (yy + 0.5) / h)
        col = mix(solid(h, w, (48, 112, 128)), (196, 246, 252), band ** 1.5)
        col *= (0.86 + 0.28 * self.fbm(h, w, 10, 24, 3)[..., None])
        return col, np.full((h, w), 40.0, np.float32), np.zeros((h, w), np.float32)

    def scorched(self, h, w):
        """A nozzle's heat-stained steel: straw, blue and soot bands round it."""
        col, gloss, height = self.rust(h, w, (92, 84, 76), 0.35, 70)
        yy = np.mgrid[0:h, 0:w][0].astype(np.float32) / h + (self.fbm(h, w, 24, 60, 4) - 0.5) * 0.35
        col = mix(col, (150, 112, 62), np.exp(-((yy - 0.35) / 0.11) ** 2) * 0.6)
        col = mix(col, (78, 84, 124), np.exp(-((yy - 0.58) / 0.1) ** 2) * 0.6)
        col = mix(col, (28, 24, 22), smooth(0.68, 0.98, yy) * 0.85)
        return col, gloss, height


class Atlas:
    def __init__(self, name, layout):
        """layout: region name -> ((x0, y0, x1, y1), shade, maker(h, w))."""
        self.name = name
        self.layout = layout
        self.regions = {k: v[0] for k, v in layout.items()}

    def make(self):
        """(colour RGBA with shine in alpha, normal map as DXT5nm-style RGBA: y in RGB, x in alpha)."""
        col = np.zeros((SIZE, SIZE, 3), np.float32)
        gloss = np.zeros((SIZE, SIZE), np.float32)
        height = np.zeros((SIZE, SIZE), np.float32)
        for (x0, y0, x1, y1), shade, maker in self.layout.values():
            made = maker(y1 - y0, x1 - x0)
            col[y0:y1, x0:x1], gloss[y0:y1, x0:x1], height[y0:y1, x0:x1] = made
            col[y0:y1, x0:x1] *= shade
        diffuse = np.dstack([np.clip(col, 0, 255), np.clip(gloss, 0, 255)]).round().astype(np.uint8)
        # Tangent-space normal: x along +u, y along +v (down the image), as kit.py's tangents are made.
        du = np.zeros_like(height)
        dv = np.zeros_like(height)
        for x0, y0, x1, y1 in self.regions.values():
            dv[y0:y1, x0:x1], du[y0:y1, x0:x1] = np.gradient(height[y0:y1, x0:x1])
        n = np.dstack([-du * 0.55, -dv * 0.55, np.ones_like(du)])
        n /= np.linalg.norm(n, axis=2, keepdims=True)
        x = np.clip((n[..., 0] * 0.5 + 0.5) * 255, 0, 255).round().astype(np.uint8)
        y = np.clip((n[..., 1] * 0.5 + 0.5) * 255, 0, 255).round().astype(np.uint8)
        return diffuse, np.dstack([y, y, y, x])


WOOD_SHADE = 0.69  # the game's sun is bright: darker than it looks right flat


def wagon_atlas():
    m = Maker(20261231)
    return Atlas("wagon", {
        "plank0": ((0, 0, 1024, 112), WOOD_SHADE, lambda h, w: m.wood(h, w, (146, 120, 90), (178, 167, 146), 0.9)),
        "plank1": ((0, 112, 1024, 224), WOOD_SHADE, lambda h, w: m.wood(h, w, (128, 96, 66), (164, 150, 128), 0.75, knots=4)),
        "plank2": ((0, 224, 1024, 336), WOOD_SHADE, lambda h, w: m.wood(h, w, (158, 130, 96), (188, 174, 150), 0.95, 2, 20)),
        "plank3": ((0, 336, 1024, 448), WOOD_SHADE, lambda h, w: m.wood(h, w, (112, 82, 56), (150, 134, 112), 0.6, 3, 18)),
        "beam": ((0, 448, 1024, 560), WOOD_SHADE, lambda h, w: m.wood(h, w, (110, 80, 54), (148, 130, 106), 0.55, 5, 20)),
        "iron": ((0, 560, 1024, 672), 1.0, lambda h, w: m.rust(h, w, (94, 88, 80), 0.46)),
        "leather": ((0, 672, 1024, 784), 0.86, lambda h, w: m.leather(h, w)),
        "rope": ((0, 784, 1024, 832), 0.68, m.rope),
        "dark": ((0, 832, 1024, 880), 1.0, lambda h, w: m.rust(h, w, (70, 66, 62), 0.3, 80)),
        "plate": ((0, 880, 512, 1024), 1.0, lambda h, w: m.painted(h, w, (150, 112, 62))),
        "cloth": ((512, 880, 896, 1024), 0.86, m.cloth),
        "endgrain": ((896, 880, 1024, 1008), 0.58, m.endgrain),
    })


def speeder_atlas():
    m = Maker(20270101)
    return Atlas("speeder", {
        "red": ((0, 0, 1024, 192), 0.92, lambda h, w: m.painted(h, w, (132, 58, 38), 0.43)),
        "ochre": ((0, 192, 1024, 384), 0.92, lambda h, w: m.painted(h, w, (168, 128, 66), 0.47)),
        "tube": ((0, 384, 1024, 496), 1.0, lambda h, w: m.rust(h, w, (116, 110, 100), 0.34, 75)),
        "iron": ((0, 496, 1024, 592), 1.0, lambda h, w: m.rust(h, w, (94, 88, 80), 0.55)),
        "dark": ((0, 592, 1024, 672), 1.0, lambda h, w: m.rust(h, w, (62, 60, 58), 0.25, 85)),
        "leather": ((0, 672, 1024, 768), 0.9, lambda h, w: m.leather(h, w, (72, 52, 40))),
        "wrap": ((0, 768, 1024, 816), 0.8, lambda h, w: m.cloth(h, w, (134, 112, 84))),
        "rope": ((0, 816, 1024, 864), 0.68, m.rope),
        "glow": ((0, 864, 512, 896), 1.0, m.glow),
        "endgrain": ((512, 864, 640, 896), 0.6, m.endgrain),
        "ancient": ((0, 896, 640, 1024), 0.92, m.ancient),
        "scorched": ((640, 864, 1024, 1024), 1.0, m.scorched),
    })
