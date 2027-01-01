"""The hover speeder: its own frame (spine, cowl, saddle, handlebar, pegs, four nozzles, two skids), the hover unit under it, the
speeder core in it, and the frame as an item.

The frame is in the vehicle's space (10 units a metre, x left, y up, z forward; the ground at y = -9 at full lift, -5.5 settled).
The hover unit and the core have their origin at the middle of their underside, as an engine on the ground does: the vehicle
places them at HOVER_MOUNT and CORE_MOUNT.
"""
import numpy as np

import kit
import textures
from kit import Mesh, box, coil, jitter, loft, nail, patch, plank, rect, ring, rnd, sheet, strap, tube, unit, v3

GRIP = (2.4, 6.3, 2.3)
PEG = (2.65, -1.8, -2.1)
SEAT = (0.0, -1.0, -3.0)
SADDLE_TOP = 3.5
NOZZLE = (3.5, -3.0, 9.0)
NOZZLE_TOP, NOZZLE_MOUTH = -2.0, -4.0
SKID_X, SKID_BOTTOM, SKID_FROM, SKID_TO = 3.0, -5.5, -9.0, 9.0
SKID_R = 0.36
SPINE = [(1.45, -13.0), (1.45, -10.0), (1.15, -7.0), (0.1, -3.5), (-1.25, 0.0), (-1.35, 3.0), (-0.3, 5.8), (1.35, 8.0), (1.0, 10.8),
         (-0.5, 13.0)]
HOVER_MOUNT = (0.0, -4.5, 0.0)
CORE_MOUNT = (0.0, -0.65, 2.9)

PIPE = (0.95, 0.9, 0.84)
IRON = (0.9, 0.86, 0.82)
RUST = (1.0, 0.86, 0.74)
PAINT = (0.98, 0.94, 0.9)
HIDE = (0.96, 0.9, 0.84)
WRAP = (0.94, 0.86, 0.72)
GLOW = (1.0, 1.0, 1.0)


def mirrored(points, s):
    return [v3(s * x, y, z) for x, y, z in points]


def pipe(m, pts, r, tint=PIPE, sides=6, region="tube", detail=False, caps=True):
    tube(m, [v3(*p) for p in pts], r, region, tint, sides, detail=detail, caps=caps, cap="dark")


def clamp(m, centre, axis, r, long=0.3, tint=IRON, detail=False, sides=8):
    c, a = v3(*centre), unit(v3(*axis))
    tube(m, [c - a * long / 2, c + a * long / 2], r, "dark", tint, sides, smooth=False, detail=detail, cap="dark")


def spine_y(z):
    return float(np.interp(z, [p[1] for p in SPINE], [p[0] for p in SPINE]))


def spine(m):
    with m.part("spine"):
        pipe(m, [(0, y, z) for y, z in SPINE], 0.55, sides=8)
        for y, z in (SPINE[0], SPINE[-1]):
            clamp(m, (0, y, z), (0, 0, 1), 0.68, 0.5, RUST)
    with m.part("rail"):
        for s in (1, -1):   # the side rails that carry the core, the pegs and the skids' struts
            pipe(m, mirrored([(0.4, 0.85, -7.6), (1.55, -0.9, -4.6), (1.65, -1.2, -2.1), (1.65, -0.9, 0.5), (1.6, -0.9, 5.2),
                              (0.4, 0.4, 7.4)], s), 0.26)
        for z in (-4.4, 0.7, 5.0):  # cross ties
            pipe(m, [(-1.7, -1.0, z), (1.7, -1.0, z)], 0.23)
        for z, r in ((-7.2, 0.72), (6.4, 0.72)):
            clamp(m, (0, spine_y(z), z), (0, 0.5 if z > 0 else -0.35, 1), r, 0.55)


def nozzles(m):
    for i, (s, f) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
        x, z = s * NOZZLE[0], f * NOZZLE[2]
        with m.part(f"nozzle.{i}"):
            # a welded bell, its inside black with the old glow deep in it
            loft(m, [(v3(x, y, z), kit.circle(r, 12)) for y, r in ((NOZZLE_MOUTH, 1.35), (-3.3, 1.12), (NOZZLE_TOP, 0.78))],
                 "scorched", jitter((0.95, 0.92, 0.9), 0.04), smooth=True, caps=False)
            loft(m, [(v3(x, y, z), kit.circle(r, 12)) for y, r in ((-2.25, 0.5), (NOZZLE_MOUTH, 1.2))], "dark", (0.35, 0.32, 0.3),
                 smooth=True, caps=False)
            ring(m, (x, NOZZLE_MOUTH + 0.06, z), (0, 1, 0), 1.3, 0.14, "iron", RUST, 12, 4)
            tube(m, [v3(x, -2.4, z), v3(x, -2.2, z)], 0.52, "glow", GLOW, 10, smooth=False)
        with m.part(f"nozzlehead.{i}"):
            tube(m, [v3(x, -2.15, z), v3(x, -1.45, z)], 0.86, "iron", RUST, 10, smooth=False, cap="dark")
            for a in (0.4, 2.5, 4.6):
                d = v3(np.cos(a), 0, np.sin(a))
                strap(m, [v3(x, -1.9, z) + d * 0.9, v3(x, -2.9, z) + d * 1.12, v3(x, -3.75, z) + d * 1.36], 0.34, 0.12, (0.8, 0.74, 0.7),
                      across=(-d[2], 0, d[0]), region="iron", detail=True)
                nail(m, v3(x, -1.8, z) + d * 0.86, d, 0.17)
        with m.part(f"arm.{i}"):
            # struts from the spine down to the bell's head, and the feed pipe from under the middle
            pipe(m, [(s * 0.3, spine_y(f * 8.4), f * 8.4), (s * 2.3, 0.15, f * 8.9), (x, -1.45, z)], 0.3)
            pipe(m, [(s * 0.3, spine_y(f * 5.6), f * 5.6), (x - s * 0.2, -1.5, z - f * 0.5)], 0.19)
            pipe(m, [(s * 1.1, -2.65, f * 2.4), (s * 1.7, -2.55, f * 4.2), (s * 3.0, -1.3, f * 6.6), (x, -0.85, z - f * 0.9),
                     (x, -1.45, z)], 0.27, (0.86, 0.72, 0.6), region="iron")
            clamp(m, (s * 2.35, -1.93, f * 5.4), (s * 0.55, 0.55, f * 0.75), 0.4, 0.35)
    patch(m, (2.4, -1.38, 8.4), (0, 0, 1.3), (2.2, 0, 0), RUST, bend=0.03, thick=0.08, region="iron")   # one bell's head was patched
    patch(m, (-4.5, -1.4, -9.7), (0, 0, 1.4), (2.0, 0, 0), PAINT, bend=0.03, thick=0.08, region="ochre")


def skids(m):
    y = SKID_BOTTOM + SKID_R
    for s in (1, -1):
        with m.part("skid.tube"):
            pipe(m, [(s * SKID_X, y + 0.8, SKID_FROM), (s * SKID_X, y + 0.16, -8.2), (s * SKID_X, y, -7.0), (s * SKID_X, y, 6.6),
                     (s * SKID_X, y + 0.22, 7.9), (s * SKID_X, y + 1.0, SKID_TO)], SKID_R, IRON, 8, region="iron")
        with m.part("skid.strut"):
            for z, top_z in ((-4.8, -4.4), (4.6, 5.0)):
                pipe(m, [(s * SKID_X, y + 0.2, z), (s * 2.75, -2.6, (z + top_z) / 2), (s * 1.62, -1.05, top_z)], 0.24)
                clamp(m, (s * SKID_X, y, z), (0, 0, 1), SKID_R + 0.1, 0.55, detail=True)
            pipe(m, [(s * 2.96, -4.65, -4.77), (s * 1.64, -0.95, 1.6)], 0.13, RUST, 5, region="iron")   # skid strut to side rail


def pegs(m):
    x, y, z = PEG
    for s in (1, -1):
        with m.part("peg.plate"):   # a footplate under the peg, for the front of the sole, with a turned-up toe
            box(m, v3(s * x, y - 0.33, z - 0.5), v3(s * x, y - 0.33, z + 1.35), 1.5, 0.16, "iron", RUST, cap="dark")
            box(m, v3(s * x, y - 0.33, z + 1.35), v3(s * x, y + 0.15, z + 1.75), 1.5, 0.16, "iron", RUST, cap="dark")
            pipe(m, [(s * 1.65, -0.95, z + 1.2), (s * 2.1, y - 0.4, z + 1.2)], 0.17, IRON, 5, region="iron")
        with m.part("peg.arm"):
            pipe(m, [(s * 1.55, -1.15, z - 0.35), (s * 1.75, y - 0.05, z - 0.15), (s * 2.0, y, z)], 0.24)
        with m.part("peg.left" if s > 0 else "peg.right"):
            pipe(m, [(s * (x - 0.75), y, z), (s * (x + 0.75), y, z)], 0.25, IRON, 8, region="iron")
        with m.part("peg.wrap"):
            coil(m, (s * x, y, z), (1, 0, 0), 0.27, 4.0, 0.08, WRAP, drift=1.1, steps=6, sides=3, region="wrap")
            clamp(m, (s * (x + 0.82), y, z), (1, 0, 0), 0.36, 0.16, detail=True)


def handlebar(m):
    x, y, z = GRIP
    with m.part("stem"):
        for s in (1, -1):   # two fork tubes up from the spine
            pipe(m, [(s * 0.55, -1.0, 5.0), (s * 0.5, 2.6, 4.3), (s * 0.42, 5.9, 3.3)], 0.27, IRON)
        for t in (0.25, 0.86):
            box(m, v3(-0.9, -1.0 + 6.9 * t, 5.0 - 1.7 * t), v3(0.9, -1.0 + 6.9 * t, 5.0 - 1.7 * t), 0.85, 0.42, "dark", IRON, ch=0.1,
                cap="dark")
        coil(m, (0, 1.0, 4.65), (0, 1, -0.25), 0.72, 4.0, 0.12, WRAP, drift=1.6, steps=7, sides=3, region="wrap")
    with m.part("bar"):
        pipe(m, [(-x + 0.6, y, z), (-1.15, y - 0.12, 2.75), (-0.5, 5.9, 3.3), (0.5, 5.9, 3.3), (1.15, y - 0.12, 2.75),
                 (x - 0.6, y, z)], 0.23, IRON)
    for s in (1, -1):
        with m.part("grip.left" if s > 0 else "grip.right"):
            tube(m, [v3(s * (x + d), y, z) for d in (-0.62, -0.2, 0.2, 0.62)], [0.31, 0.34, 0.34, 0.31], "leather", (0.72, 0.62, 0.52),
                 8, cap="dark")
        with m.part("lever"):
            clamp(m, (s * (x - 0.72), y, z), (1, 0, 0), 0.4, 0.2, RUST)
            clamp(m, (s * (x + 0.72), y, z), (1, 0, 0), 0.4, 0.2, RUST, detail=True)
            pipe(m, [(s * (x - 0.72), y, z + 0.2), (s * (x - 0.45), y - 0.1, z + 0.95), (s * (x + 0.45), y - 0.25, z + 0.85)], 0.11,
                 IRON, 5, region="iron", detail=True)
        with m.part("cable"):
            pipe(m, [(s * (x - 0.75), y - 0.1, z + 0.15), (s * 1.6, 5.0, 4.4), (s * 0.9, 2.2, 5.9), (s * 0.5, 0.2, 5.8)], 0.08,
                 (0.5, 0.46, 0.42), 3, region="dark", detail=True)
    with m.part("dial"):
        clamp(m, (0, 6.15, 3.5), (0, 0.8, -0.6), 0.62, 0.45, RUST, sides=10)
        tube(m, [v3(0, 6.35, 3.35), v3(0, 6.39, 3.32)], 0.4, "glow", (0.75, 0.8, 0.7), 10, smooth=False)


def saddle(m):
    top = SADDLE_TOP
    with m.part("saddle.seat"):
        # a long narrow seat: the leather over its tree
        stations = [(-5.55, 1.35, 0.9), (-5.0, 1.6, 0.9), (-3.0, 1.45, 0.75), (-1.2, 1.15, 0.75), (0.3, 0.7, 0.7)]
        loft(m, [(v3(0, top - h / 2 - (0.35 if z > -0.5 else 0.0), z), rect(2 * w, h, 0.32)) for z, w, h in stations], "leather", HIDE,
             cap_region="leather")
    with m.part("saddle.cantle"):
        tube(m, [v3(x, y, -5.75 + 0.35 * abs(x) / 1.5) for x, y in ((-1.5, 3.0), (-1.1, 4.0), (-0.4, 4.35), (0.4, 4.35), (1.1, 4.0),
                                                                    (1.5, 3.0))], 0.38, "leather", (0.78, 0.68, 0.58), 8, cap="dark")
        for x in (-1.1, 0.0, 1.1):
            nail(m, (x, 3.9 + (0.45 if x == 0 else 0.0), -6.1 + 0.3 * abs(x)), (0, 0.3, -1), 0.19)
    with m.part("saddle.tree"):
        box(m, v3(0, 2.5, -5.8), v3(0, 2.5, 0.2), 2.5, 0.36, "iron", RUST, ch=0.08, cap="dark")
        for s in (1, -1):
            patch(m, (s * 1.3, 1.5, -4.9), (0, 0, 2.9), (s * 0.12, 1.15, 0), (0.86, 0.76, 0.66), bend=0.03, region="leather",
                  nails=False, thick=0.1)
            nail(m, (s * 1.46, 2.35, -4.5), (s, 0, 0), 0.17)
            nail(m, (s * 1.46, 2.35, -2.5), (s, 0, 0), 0.17)
    with m.part("saddle.skirt"):    # scrap plate boxing in what lies between the seat and the spine
        for s in (1, -1):
            grid = [[(s * w, low + (2.35 - low) * k, z) for k in (0.0, 0.5, 1.0)] for z, w, low in
                    ((-5.3, 0.95, 1.05), (-3.6, 1.05, 0.25), (-2.0, 1.0, -0.4), (-0.4, 0.8, -0.3))]
            sheet(m, grid, 0.12, "red" if s < 0 else "ochre", PAINT)
            for z, y in ((-5.0, 1.35), (-3.6, 0.6), (-2.0, 0.0), (-0.7, 0.1), (-4.6, 2.05), (-1.2, 2.05)):
                nail(m, (s * 1.1, y, z), (s, 0, 0), 0.17)
    with m.part("saddle.post"):
        for z in (-5.0, -1.0):
            pipe(m, [(0, spine_y(z), z), (0, 2.45, z + 0.15)], 0.3)
        pipe(m, [(0, spine_y(-3.0), -3.0), (0, 2.45, -1.2)], 0.17)
        coil(m, (0, 1.6, -4.95), (0, 1, 0), 0.4, 4.0, 0.09, RUST, drift=1.3, steps=7, sides=3, region="dark")   # a spring


def tail(m):
    with m.part("rack"):
        for s in (1, -1):
            pipe(m, [(s * 0.35, 1.8, -6.4), (s * 1.6, 2.35, -7.6), (s * 1.6, 2.35, -11.4), (s * 0.35, 1.6, -12.6)], 0.2, IRON)
        for z in (-8.0, -9.6, -11.2):
            pipe(m, [(-1.65, 2.35, z), (1.65, 2.35, z)], 0.15, IRON, 5)
    with m.part("bedroll"):
        tube(m, [v3(x, 3.22 + rnd(0.05), -9.3) for x in (-2.35, -1.2, 0.0, 1.2, 2.35)], [0.72, 0.8, 0.78, 0.82, 0.72], "wrap",
             (0.78, 0.74, 0.62), 10, cap="endgrain")
        for x in (-1.4, 1.35):
            ring(m, (x, 3.2, -9.3), (1, 0, 0), 0.84, 0.14, "leather", (0.75, 0.62, 0.5), 10, 3)
    with m.part("pack"):    # a scrap box slung at the left of the tail
        box(m, v3(1.35, 0.7, -10.6), v3(1.35, 0.7, -7.8), 0.9, 1.7, "ochre", PAINT, ch=0.15, cap="ochre")
        for z in (-10.0, -8.4):
            box(m, v3(1.35, 0.7, z - 0.16), v3(1.35, 0.7, z + 0.16), 1.02, 1.82, "dark", IRON, ch=0.15, cap="dark", detail=True)
    with m.part("fin"):     # a torn tail plate with a red rag
        patch(m, (0, 1.9, -12.9), (0, 0.1, 1.7), (0, 2.3, -0.5), PAINT, bend=0.02, region="red", nails=False, thick=0.14)
        for y, z in ((2.3, -12.2), (3.5, -12.5)):
            nail(m, (0.1, y, z), (1, 0, 0), 0.2)
        grid = [[(0.12 + 0.18 * np.sin(j * 1.9 + i), 4.15 - 0.65 * i - 0.12 * j * j * (0.6 + 0.4 * i), -13.1 - 0.75 * j)
                 for j in range(4)] for i in range(2)]
        sheet(m, grid, 0.07, "wrap", (0.72, 0.26, 0.2))


def cowl(m):
    """Bent scrap plate round the nose: two side plates meeting ahead of the bars, a deflector above and a lamp."""
    with m.part("cowl.side"):
        for s in (1, -1):
            rows = [(6.1, 2.75, -1.35, 3.1), (8.0, 2.65, -1.15, 3.45), (10.0, 2.05, -1.0, 2.8), (12.0, 1.15, -1.0, 1.75),
                    (13.0, 0.68, -0.95, 1.05)]
            grid = []
            for z, w, low, high in rows:
                grid.append([(s * (w * k), y, z + (0.0 if z > 6.2 else 0.5 * (y - low) / 5)) for y, k in
                             ((low, 0.82), (low + (high - low) * 0.34, 1.0), (low + (high - low) * 0.68, 0.96), (high, 0.62))])
            sheet(m, grid, 0.16, "red" if s > 0 else "ochre", PAINT if s > 0 else (0.9, 0.86, 0.8))
            for z, w, low, high in rows[:-1]:
                nail(m, (s * (w * 0.84 + 0.09), low + 0.12, z + 0.15), (s, -0.3, 0), 0.17)
                nail(m, (s * (w * 1.0 + 0.09), low + (high - low) * 0.34, z + 0.15), (s, 0, 0), 0.17)
    with m.part("cowl.patch"):
        patch(m, (2.82, -0.2, 7.1), (-0.32, 0, 1.9), (0.02, 1.7, 0), IRON, bend=0.02, region="iron")
        patch(m, (-2.2, 0.6, 9.8), (0.72, -0.05, -1.9), (-0.06, 1.5, 0), PAINT, bend=0.02, region="red")
    with m.part("cowl.top"):
        grid = [[(x * w, y - 0.3 * x * x, z) for x in (-1, -0.5, 0, 0.5, 1)] for z, y, w in
                ((12.9, 1.25, 0.65), (11.2, 2.5, 1.35), (9.0, 3.6, 1.95), (7.3, 4.55, 1.9), (6.4, 5.35, 1.5))]
        sheet(m, [list(reversed(row)) for row in grid], 0.16, "ochre", PAINT)
        strap(m, [(0, 1.34, 12.9), (0, 2.6, 11.2), (0, 3.72, 9.0), (0, 4.68, 7.3), (0, 5.48, 6.4)], 0.5, 0.12, IRON, across=(1, 0, 0),
              region="iron")
        for y, z in ((2.74, 11.0), (3.85, 8.9), (4.8, 7.3)):
            nail(m, (0, y, z), (0, 1, 0.5), 0.2)
    with m.part("cowl.mount"):
        for s in (1, -1):
            pipe(m, [(s * 1.68, 2.95, 6.35), (s * 1.38, 4.72, 6.55)], 0.13, IRON, 5, region="iron")   # stays of the deflector
            pipe(m, [(s * 0.3, spine_y(7.4), 7.4), (s * 2.5, 2.0, 7.2)], 0.17, IRON, 5)
            pipe(m, [(s * 0.3, spine_y(11.0), 11.0), (s * 1.45, 0.6, 11.0)], 0.15, IRON, 5)
        box(m, v3(0, -0.15, 12.7), v3(0, -0.15, 13.35), 1.7, 1.35, "iron", RUST, ch=0.3, cap="dark")
    with m.part("lamp"):    # an old lamp on the nose
        tube(m, [v3(0, 0.95, 12.7), v3(0, 0.95, 13.25), v3(0, 0.95, 13.65)], [0.42, 0.66, 0.72], "dark", IRON, 10, cap="dark")
        tube(m, [v3(0, 0.95, 13.62), v3(0, 0.95, 13.74)], 0.54, "glow", (1.0, 0.86, 0.55), 10, smooth=False)
        ring(m, (0, 0.95, 13.7), (0, 0, 1), 0.62, 0.1, "iron", RUST, 10, 3)


def manifold(m):
    """Where the four feed pipes come together under the spine: what the hover unit closes round."""
    with m.part("manifold"):
        box(m, v3(0, -2.65, -2.5), v3(0, -2.65, 2.5), 2.3, 0.7, "dark", IRON, ch=0.18, cap="dark")
        for z in (-1.6, 1.6):
            pipe(m, [(0, -2.5, z), (0, spine_y(z), z)], 0.4, IRON, 7, region="iron")


def weather(m, dust_from):
    dust = np.array((1.0, 0.86, 0.66))
    for i, (p, n) in enumerate(zip(m.p, m.n)):
        if m.atlas.regions["glow"][1] / textures.SIZE - 0.001 <= m.uv[i][1] <= m.atlas.regions["glow"][3] / textures.SIZE \
                and m.uv[i][0] <= m.atlas.regions["glow"][2] / textures.SIZE:
            continue    # the lights stay bright
        light = 0.87 + 0.13 * max(n[1], 0) - 0.16 * max(-n[1], 0)
        c = np.array(m.tint[i]) * light
        near = np.clip((dust_from - p[1]) / 2.5, 0, 1) * 0.45
        m.tint[i] = tuple(c * (1 - near) + dust * near * light)


def raw_frame():
    kit.seed(21)
    m = Mesh(textures.speeder_atlas())
    spine(m)
    nozzles(m)
    skids(m)
    pegs(m)
    handlebar(m)
    saddle(m)
    tail(m)
    cowl(m)
    manifold(m)
    return m


def body():
    m = raw_frame()
    weather(m, -2.8)
    return m


# ---------------------------------------------------------------- the hover unit, origin at the middle of its underside

def hover():
    """The old world's lift: a flat eight-sided pod with a ring of light under it, caged in scrap iron."""
    kit.seed(22)
    m = Mesh(textures.speeder_atlas())

    def disc(levels, region, tint, sides=8, smooth=False, caps=True, stretch=1.35, detail=False):
        loft(m, [(v3(0, y, 0), [(a, b * stretch) for a, b in kit.circle(r, sides, 0.0, np.pi / sides)]) for y, r in levels], region,
             tint, smooth=smooth, caps=caps, cap_region=region, up=(0, 0, 1), detail=detail)

    with m.part("pod"):
        disc([(0.3, 1.75), (0.75, 2.4), (1.6, 2.4), (2.1, 1.65)], "ancient", (0.96, 0.96, 0.94))
    with m.part("light"):
        disc([(0.06, 1.5), (0.34, 1.62)], "glow", GLOW, 16, smooth=True, caps=False)
        disc([(0.0, 0.62), (0.32, 0.72)], "glow", GLOW, 10, smooth=True)
    with m.part("band"):
        disc([(1.05, 2.48), (1.32, 2.48)], "iron", RUST)
        disc([(0.0, 1.36), (0.3, 1.42)], "dark", IRON, 16, smooth=True, caps=False)
    with m.part("cap"):
        disc([(2.08, 1.15), (2.42, 1.0)], "dark", IRON, 10)
        tube(m, [v3(0, 2.4, -0.55), v3(0, 2.4, 0.55)], 0.34, "glow", GLOW, 8, smooth=False)
        for z in (-0.62, 0.62):
            clamp(m, (0, 2.4, z), (0, 0, 1), 0.46, 0.22)
    with m.part("cage"):
        for a in (np.pi / 4, 3 * np.pi / 4, 5 * np.pi / 4, 7 * np.pi / 4):
            d = v3(np.cos(a), 0, np.sin(a) * 1.35)
            strap(m, [d * 1.72 + v3(0, 0.25, 0), d * 2.42 + v3(0, 0.75, 0), d * 2.46 + v3(0, 1.65, 0), d * 1.6 + v3(0, 2.2, 0)], 0.55,
                  0.16, jitter(RUST, 0.08), across=(-np.sin(a), 0, np.cos(a)), region="iron")
            for y in (0.9, 1.55):
                nail(m, d * 2.5 + v3(0, y, 0), unit(d), 0.17)
    with m.part("stub"):    # the four feeds to the frame's pipes
        for s in (1, -1):
            for f in (1, -1):
                pipe(m, [(s * 0.9, 1.5, f * 2.4), (s * 1.1, 1.85, f * 2.9)], 0.4, IRON, 8, region="iron")
                clamp(m, (s * 1.1, 1.87, f * 2.95), (s * 0.2, 0.5, f * 0.8), 0.55, 0.24, RUST)
    weather(m, 0.4)
    return m


# ---------------------------------------------------------------- the speeder core, origin at the middle of its underside

def core():
    """A drum of ancient alloy with cooling rings and a lit seam, on a scrap cradle, with its cables."""
    kit.seed(23)
    m = Mesh(textures.speeder_atlas())
    axis_y = 1.6

    def drum(profile, region, tint, sides=12, smooth=True, cap="dark", detail=False):
        loft(m, [(v3(0, axis_y, z), kit.circle(r, sides, 0.0, np.pi / sides)) for z, r in profile], region, tint, smooth=smooth,
             cap_region=cap, detail=detail)

    with m.part("drum"):
        drum([(-2.1, 0.72), (-1.75, 1.12), (-0.28, 1.15)], "ancient", (0.94, 0.94, 0.92), cap="ancient")
        drum([(0.28, 1.15), (1.75, 1.12), (2.1, 0.72)], "ancient", (0.94, 0.94, 0.92), cap="ancient")
    with m.part("seam"):
        drum([(-0.36, 0.98), (0.36, 0.98)], "glow", GLOW, smooth=False)
    with m.part("fins"):
        for z in (-1.35, -0.95, -0.55, 0.55, 0.95, 1.35):
            drum([(z - 0.09, 1.38), (z + 0.09, 1.38)], "dark", IRON, smooth=False)
    with m.part("ends"):
        for s in (1, -1):
            drum([(s * 2.05, 0.6), (s * 2.35, 0.5)], "iron", RUST, 8, smooth=False)
            for k in range(5):
                a = 2 * np.pi * k / 5
                nail(m, (0.72 * np.cos(a), axis_y + 0.72 * np.sin(a), s * 2.08), (0, 0, s), 0.15)
    with m.part("ribs"):
        for k in range(4):  # rods along the top and sides, through the seam
            a = (0.5, 2.64, 3.9, 5.5)[k]
            pipe(m, [(1.28 * np.cos(a), axis_y + 1.28 * np.sin(a), -1.6), (1.28 * np.cos(a), axis_y + 1.28 * np.sin(a), 1.6)], 0.1,
                 RUST, 5, region="iron")
    with m.part("cradle"):
        for z in (-1.55, 1.55):
            box(m, v3(-1.4, 0.18, z), v3(1.4, 0.18, z), 0.55, 0.36, "iron", RUST, ch=0.08, cap="dark")
            for s in (1, -1):
                box(m, v3(s * 0.92, 0.25, z), v3(s * 0.88, 0.95, z), 0.5, 0.34, "dark", IRON, up=(0, 0, 1), cap="dark")
        for s in (1, -1):
            box(m, v3(s * 1.1, 0.12, -1.7), v3(s * 1.1, 0.12, 1.7), 0.3, 0.24, "iron", IRON, cap="dark")
    with m.part("cables"):
        pipe(m, [(0.35, 2.4, 1.95), (0.5, 3.1, 1.2), (0.45, 3.05, -0.9), (0.3, 2.5, -2.0)], 0.17, (0.62, 0.3, 0.24), 5, region="wrap")
        pipe(m, [(-0.4, 2.3, 1.95), (-0.75, 2.95, 0.8), (-1.25, 2.35, -0.6), (-0.9, 1.2, -2.2)], 0.14, (0.5, 0.46, 0.42), 5,
             region="dark")
        for z in (-2.0, 2.0):
            clamp(m, (0.34, 2.46, z), (0, 0.6, 0.4 if z < 0 else -0.4), 0.28, 0.4)
    weather(m, 0.3)
    return m


# ---------------------------------------------------------------- the frame as an item

def frame_item():
    """The bare frame as it lies on the ground, on its skids; lighter for the icon's dim light."""
    m = body()
    lo = np.array(m.p).min(0)
    m.p = [p - v3(0, lo[1], 0) for p in m.p]
    m.tint = [tuple(np.clip(np.array(c) * 1.15, 0, 1)) for c in m.tint]
    return m
