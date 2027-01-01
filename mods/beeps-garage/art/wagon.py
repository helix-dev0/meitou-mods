"""The animal-drawn wagon: body, front and rear wheel, harness and the items.
Body and harness are in the vehicle's space (10 units a metre, x left, y up, z forward, the ground at
y = GROUND); a wheel's hub is its origin, its axle along x, +x its outer face (Mirrored on the -x side).
"""
import numpy as np

import kit
from kit import Mesh, box, coil, jitter, loft, nail, patch, plank, rect, ring, rnd, sheet, strap, tube, unit, v3
import textures

GROUND = -9.0
FLOOR = -1.5                          # top of the load bed's boards
BED_BACK, BED_FRONT, BED_HALF = -11.0, 8.5, 6.2
SIDE_TOP = 3.0
CUSHION_TOP = 3.5
REAR_MOUNT, FRONT_MOUNT = (9.2, -2.7, -10.0), (9.2, -3.7, 10.0)
REAR_R, FRONT_R = 5.5, 4.5
REAR_AXLE_Y, FRONT_AXLE_Y = -3.5, -4.5    # the wheels' centres at rest
MAX_STEER = 0.35
SHAFT_X, SHAFT_Y, SHAFT_FROM, SHAFT_TO = 10.65, 0.0, 13.0, 44.0
SHAFT_R0, SHAFT_R1 = 0.5, 0.35
CROSS_Z, CROSS_Y = 14.0, -0.5
BREAST_Z, TRACE_END_Z, BACK_Z, BACK_TOP = 42.0, 14.0, 34.0, 5.0
TRACE_X = 9.95

IRON = (0.92, 0.88, 0.84)
RUST = (1.0, 0.86, 0.74)
ROPE = (0.96, 0.9, 0.78)
HIDE = (0.96, 0.9, 0.84)
WOOD = [(1.0, 0.97, 0.92), (0.9, 0.86, 0.8), (1.0, 0.93, 0.84), (0.8, 0.75, 0.7), (0.94, 0.95, 0.94)]


def wood():
    return jitter(WOOD[kit.rng.integers(len(WOOD))], 0.06)


def flat(m, a, b, w, h=0.16, tint=IRON, region="iron", up=(0, 1, 0), detail=False):
    """A forged flat bar."""
    box(m, v3(*a), v3(*b), w, h, region, tint, up=up, detail=detail, cap="dark")


def along_x(m, y, z, x0, x1, h, d, region, tint, ch=0.0):
    """A bar across the vehicle, d deep (along z) and h high."""
    box(m, v3(x0, y, z), v3(x1, y, z), d, h, region, tint, ch=ch, cap="endgrain" if region == "beam" else "dark")


def cushion(m, x0, x1, z, depth):
    """A stuffed hide cushion across, its top at CUSHION_TOP, with two seams sunk round it."""
    h = 0.62
    loft(m, [(v3(x, CUSHION_TOP - h / 2, z), rect(depth * s, h * t, 0.22))
             for x, s, t in ((x0, 0.9, 0.7), (x0 + 0.35, 1.0, 1.0), (x1 - 0.35, 1.0, 1.0), (x1, 0.9, 0.7))],
         "leather", jitter((0.9, 0.82, 0.74), 0.06), cap_region="leather")
    for f in (0.32, 0.68):
        x = x0 + (x1 - x0) * f
        strap(m, [(x, CUSHION_TOP - h - 0.02, z - depth / 2 - 0.03), (x, CUSHION_TOP - 0.1, z - depth / 2 - 0.05),
                  (x, CUSHION_TOP - 0.04, z), (x, CUSHION_TOP - 0.1, z + depth / 2 + 0.05),
                  (x, CUSHION_TOP - h - 0.02, z + depth / 2 + 0.03)], 0.3, 0.12, (0.62, 0.55, 0.48), across=(1, 0, 0), detail=True)


# ---------------------------------------------------------------- body

def chassis(m):
    with m.part("sill"):
        for s in (1, -1):
            box(m, v3(s * 4.4, -2.35, -11.5), v3(s * 4.4, -2.35, 13.0), 0.9, 0.8, "beam", (0.82, 0.75, 0.68), ch=0.16,
                cap="endgrain")
        for z in (-10.6, -3.6, 2.4, 7.6, 11.0):
            along_x(m, -2.3, z, -6.3 - rnd(0, 0.15), 6.3 + rnd(0, 0.15), 0.7, 0.9, "beam", (0.76, 0.7, 0.62))

    with m.part("axle.front"):
        box(m, v3(-9.2, FRONT_AXLE_Y, 10), v3(9.2, FRONT_AXLE_Y, 10), 0.6, 0.6, "iron", IRON, ch=0.14, cap="dark")
    with m.part("axle.rear"):
        box(m, v3(-9.2, REAR_AXLE_Y, -10), v3(9.2, REAR_AXLE_Y, -10), 0.72, 0.6, "iron", IRON, ch=0.14, cap="dark")

    with m.part("running"):
        # the front axle's bolster and the pins the stub axles swivel on
        box(m, v3(-5.7, -3.65, 10), v3(5.7, -3.65, 10), 1.3, 0.65, "beam", (0.72, 0.64, 0.56), ch=0.18, cap="endgrain")
        for s in (1, -1):
            tube(m, [v3(s * 6.4, -5.25, 10), v3(s * 6.4, -3.7, 10)], 0.34, "dark", IRON, 7, smooth=False)
            nail(m, (s * 6.4, -3.7, 10), (0, 1, 0), 0.3)
            box(m, v3(s * 4.4, -4.2, 10), v3(s * 4.4, -3.9, 10), 1.2, 0.9, "beam", (0.7, 0.62, 0.54), up=(0, 0, 1))
        for x in (-1.8, 1.8):   # the iron ties from the bolster back to the sills
            flat(m, (x, -3.75, 9.4), (x * 2.35, -2.75, 4.6), 0.35)

    with m.part("spring"):
        for s in (1, -1):
            for z0, zm, z1, low in ((7.2, 10.0, 12.8, -4.1), (-11.4, -10.0, -7.2, -3.16)):
                for leaf in range(2):
                    lift = leaf * 0.17
                    ends = 0.22 * leaf
                    pts = [(s * 4.4, -2.8 - lift * 0.2, z0 + ends * 3), (s * 4.4, (low - 2.8) / 2 + 0.05 + lift, (z0 + zm) / 2 + ends),
                           (s * 4.4, low + lift, zm), (s * 4.4, (low - 2.8) / 2 + 0.05 + lift, (z1 + zm) / 2 - ends),
                           (s * 4.4, -2.8 - lift * 0.2, z1 - ends * 3)]
                    strap(m, pts, 0.62, 0.15, jitter(IRON, 0.08), across=(1, 0, 0), region="dark", detail=leaf == 1)
                for z in (z0, z1):
                    box(m, v3(s * 4.4, -2.95, z), v3(s * 4.4, -2.55, z), 0.85, 0.5, "iron", RUST, up=(0, 0, 1), cap="dark",
                        detail=True)
                flat(m, (s * 4.4, low - 0.1, zm - 0.55), (s * 4.4, low - 0.1, zm + 0.55), 0.95, 0.2)


def bed(m):
    with m.part("floor"):
        widths = [1.72, 1.5, 1.95, 1.6, 2.05, 1.55, 1.75]
        scale = (2 * BED_HALF - 0.06 * (len(widths) - 1)) / sum(widths)
        x = -BED_HALF
        for i, w in enumerate(widths):
            w *= scale
            cx = x + w / 2
            x += w + 0.06
            y = FLOOR - 0.23 - (0.0, 0.05, 0.0, 0.03, 0.01, 0.06, 0.02)[i]
            plank(m, (cx, y, BED_BACK + rnd(0, 0.25)), (cx, y, BED_FRONT - rnd(0, 0.15)), w, 0.46, wood(), f"plank{i % 4}",
                  jag=0.07)
            with m.part("deck.nail"):
                for z in (-10.6, 7.6):
                    nail(m, (cx + rnd(0.2), y + 0.24, z + rnd(0.15)), (0, 1, 0), 0.17)
        with m.part("deck.patch"):
            patch(m, (0.3, FLOOR + 0.04, -8.6), (0, 0, 3.6), (3.4, 0, 0), RUST, bend=0.02, thick=0.08)

    with m.part("post"):
        for s in (1, -1):
            for i, z in enumerate((-10.3, -1.25, 7.8)):
                top = SIDE_TOP + (0.5, 0.25, 0.65)[i] - (0.2 if s < 0 else 0)
                plank(m, (s * 6.4, -2.75, z), (s * 6.42, top, z + rnd(0.08)), 0.75, 0.55, wood(), "beam", up=(0, 0, 1), jag=0.1)
                # the irons that hold it to the cross beam, and the band at its head
                box(m, v3(s * 6.4, -2.5, z), v3(s * 6.4, -1.7, z), 0.92, 0.72, "iron", IRON, up=(0, 0, 1), cap="dark")
                box(m, v3(s * 6.42, top - 0.75, z), v3(s * 6.42, top - 0.4, z), 0.9, 0.7, "iron", RUST, up=(0, 0, 1), cap="dark",
                    detail=True)
                for y in (-0.4, 1.2, 2.4):
                    nail(m, (s * 6.69, y + rnd(0.07), z + rnd(0.1)), (s, 0, 0), 0.17)

    with m.part("side"):
        def board(s, y, h, z0, z1, region, tint, jag=0.12):
            plank(m, (s * 5.93, y, z0), (s * 5.93, y + rnd(0.07), z1), 0.38, h, tint, region, jag=jag, segs=2, warp=0.04,
                  wobble=0.025)

        board(1, -0.44, 2.1, -10.9, 8.55, "plank1", (0.9, 0.84, 0.76))
        board(1, 1.93, 2.12, -10.7, 8.35, "plank2", (1.0, 0.97, 0.93))
        board(-1, -0.46, 2.06, -10.75, 8.6, "plank0", (0.84, 0.78, 0.72))
        # the right side's upper board snapped: scrap sheet closes the gap
        board(-1, 1.95, 2.1, -10.9, -3.4, "plank3", wood(), jag=0.65)
        board(-1, 1.9, 2.1, 2.9, 8.55, "plank3", wood(), jag=0.4)
        patch(m, (-6.16, 0.55, -4.9), (0, 0.1, 9.4), (0, 2.3, -0.2), (0.94, 0.88, 0.82), bend=0.07, nu=4, nv=2, size=0.2)
        # and the left has an iron plate over a split
        patch(m, (6.17, -1.1, 1.8), (0, 1.9, 0.15), (0, -0.1, 2.4), IRON, bend=0.03)
        for s in (1, -1):   # corner irons
            for z in (-10.8, 8.4):
                flat(m, (s * 6.17, -1.3, z), (s * 6.17, 2.7, z), 0.12, 0.7, up=(0, 0, 1))

    with m.part("headboard"):
        plank(m, (-6.15, -0.45, 8.7), (6.15, -0.45, 8.7), 0.34, 2.1, (0.86, 0.8, 0.72), "plank0", jag=0.1, segs=2)
        plank(m, (6.1, 1.85, 8.7), (-6.15, 1.9, 8.7), 0.34, 2.15, wood(), "plank2", jag=0.25, segs=2)
        for x in (-5.2, -1.7, 1.9, 5.1):
            for y in (-0.6, 1.9):
                nail(m, (x, y + rnd(0.15), 8.5), (0, 0, -1), 0.17)

    with m.part("tailboard"):
        plank(m, (-6.1, -0.45, -11.12), (6.15, -0.5, -11.12), 0.34, 2.05, (0.82, 0.76, 0.68), "plank3", jag=0.15, segs=2)
        plank(m, (6.0, 1.86, -11.12), (-6.1, 1.9, -11.12), 0.34, 2.15, wood(), "plank1", jag=0.2, segs=2)
        for x in (-4.9, 4.9):
            flat(m, (x, -1.5, -11.34), (x, 2.85, -11.34), 0.65, 0.12, up=(1, 0, 0))
            for y in (-1.1, 0.4, 2.3):
                nail(m, (x, y, -11.4), (0, 0, -1), 0.18)


def front_bench(m):
    with m.part("frontbench"):
        for s in (1, -1):   # side panels on the front cross beam, and the posts of the backrest
            plank(m, (s * 5.95, 0.45, 9.5), (s * 5.95, 0.45, 12.9), 0.4, 4.55, wood(), "plank1", up=(0, 1, 0), jag=0.08)
            plank(m, (s * 5.85, -1.9, 9.25), (s * 5.85, 6.85, 9.1), 0.6, 0.55, (0.8, 0.72, 0.64), "beam", up=(0, 0, 1), jag=0.1)
            # an iron arm rail
            tube(m, [v3(s * 6.05, 2.9, 12.7), v3(s * 6.05, 4.7, 12.5), v3(s * 6.0, 5.1, 11.6), v3(s * 5.95, 5.15, 9.3)], 0.17,
                 "dark", IRON, 5)
        along_x(m, 2.8, 11.25, -6.2, 6.2, 0.3, 3.5, "beam", (0.84, 0.76, 0.66))
        plank(m, (-5.9, -0.55, 12.6), (5.9, -0.6, 12.6), 0.3, 2.3, (0.8, 0.72, 0.64), "plank3", jag=0.12, segs=2)
        patch(m, (-4.9, -1.5, 12.8), (3.1, 0.1, 0), (-0.1, 2.0, 0.02), RUST, bend=0.04)
        plank(m, (-6.2, 5.7, 9.28), (6.2, 5.75, 9.28), 0.3, 1.5, wood(), "plank2", jag=0.22, segs=2)
        plank(m, (6.0, 4.15, 9.3), (-6.05, 4.1, 9.3), 0.28, 0.75, wood(), "plank0", jag=0.15, segs=2)
        for x in (-5.85, 5.85):
            for y in (4.15, 5.4, 6.05):
                nail(m, (x, y, 9.46), (0, 0, 1), 0.17)
    with m.part("cushion.front"):
        cushion(m, -6.0, -0.2, 11.25, 3.5)
        cushion(m, 0.2, 6.0, 11.25, 3.5)

    with m.part("footboard"):
        for s in (1, -1):
            box(m, v3(s * 4.4, -1.6, 12.4), v3(s * 4.4, -1.6, 17.0), 0.7, 0.6, "beam", (0.78, 0.7, 0.62), ch=0.14, cap="endgrain")
        for i, z in enumerate((14.5, 15.5, 16.5)):
            plank(m, (-6.2 + rnd(0, 0.15), -1.16, z), (6.2 - rnd(0, 0.2), -1.17, z), 0.96, 0.32, wood(), f"plank{i}", jag=0.12,
                  segs=2, warp=0.02)
            for x in (-4.4, 4.4):
                nail(m, (x + rnd(0.15), -1.0, z), (0, 1, 0), 0.16)
        plank(m, (-6.0, -0.45, 17.15), (6.0, -0.5, 17.2), 0.28, 1.15, (0.78, 0.72, 0.64), "plank3", up=(0, 1, 0.2), jag=0.2,
              segs=2)
        for x in (-3.4, 3.4):
            flat(m, (x, -1.35, 17.38), (x, 0.0, 17.38), 0.5, 0.12, up=(1, 0, 0), detail=True)


def tail_bench(m):
    with m.part("tailbench"):
        along_x(m, 2.8, -13.1, -4.0, 4.0, 0.3, 3.85, "beam", (0.82, 0.74, 0.64))
        for s in (1, -1):
            # irons from the sills out and up under the seat
            flat(m, (s * 3.6, -2.3, -11.2), (s * 3.6, -2.3, -13.0), 0.45, 0.4)
            flat(m, (s * 3.6, -2.4, -12.8), (s * 3.6, 2.7, -13.9), 0.45, 0.24)
            flat(m, (s * 3.6, 0.1, -11.25), (s * 3.6, 2.65, -14.5), 0.35, 0.2)
            plank(m, (s * 3.45, 2.4, -11.15), (s * 3.45, 6.4, -11.15), 0.55, 0.4, (0.8, 0.72, 0.64), "beam", up=(0, 0, 1), jag=0.1)
        plank(m, (4.0, 5.5, -11.16), (-4.0, 5.45, -11.16), 0.3, 1.4, wood(), "plank2", jag=0.25, segs=2)
        for x in (-3.45, 3.45):
            for y in (5.15, 5.85):
                nail(m, (x, y, -11.35), (0, 0, -1), 0.17)
    with m.part("cushion.tail"):
        cushion(m, -4.0, 4.0, -13.5, 3.0)
    with m.part("footbar"):
        tube(m, [v3(-4.4, -1.32, -16.5), v3(0, -1.34, -16.5), v3(4.4, -1.32, -16.5)], 0.33, "beam", (0.86, 0.78, 0.68), 8,
             cap="endgrain")
    with m.part("footiron"):
        for s in (1, -1):
            flat(m, (s * 3.8, -2.4, -11.0), (s * 3.8, -1.62, -16.55), 0.4, 0.22)
            coil(m, (s * 3.8, -1.32, -16.5), (1, 0, 0), 0.4, 2.0, 0.09, ROPE, drift=0.55, steps=6, sides=3)


def shafts(m):
    zs = [SHAFT_FROM, 21.0, 29.0, 37.0, SHAFT_TO]
    for s in (1, -1):
        radius = [SHAFT_R0 + (SHAFT_R1 - SHAFT_R0) * (z - SHAFT_FROM) / (SHAFT_TO - SHAFT_FROM) for z in zs]
        with m.part("shaft.pole.left" if s > 0 else "shaft.pole.right"):
            tube(m, [v3(s * SHAFT_X, SHAFT_Y, z) for z in zs], radius, "beam", jitter((0.9, 0.83, 0.74), 0.05), 8, cap="endgrain")
        with m.part("shaft.iron"):
            for z, r, long in ((43.5, 0.43, 0.8), (32.0, 0.47, 0.35)):
                tube(m, [v3(s * SHAFT_X, SHAFT_Y, z - long / 2), v3(s * SHAFT_X, SHAFT_Y, z + long / 2)], r, "iron", RUST, 8,
                     smooth=False)
            ring(m, (s * (SHAFT_X + 0.5), SHAFT_Y, 41.0), (1, 0, 0), 0.34, 0.09, "dark", IRON, 6, 3, detail=True)
        with m.part("shaft.lashing"):
            coil(m, (s * SHAFT_X, -0.15, CROSS_Z), (0, 0, 1), 0.66, 2.4, 0.12, ROPE, drift=1.0, steps=6, sides=3, detail=False)
            coil(m, (s * SHAFT_X, SHAFT_Y, 24.5), (0, 0, 1), 0.53, 2.5, 0.1, ROPE, drift=0.85, steps=6, sides=3)
    with m.part("shaft.cross"):
        tube(m, [v3(x, CROSS_Y + (0.0 if abs(x) > 10 else rnd(0.04)), CROSS_Z) for x in (-11.4, -6.5, 0.0, 6.5, 11.4)],
             [0.38, 0.42, 0.44, 0.42, 0.38], "beam", (0.84, 0.76, 0.66), 7, cap="endgrain")
        for x in (-4.4, 4.4):
            box(m, v3(x - 0.3, CROSS_Y, CROSS_Z), v3(x + 0.3, CROSS_Y, CROSS_Z), 0.98, 0.94, "iron", IRON, cap="dark")
    with m.part("brace"):
        for s in (1, -1):
            flat(m, (s * 5.6, -0.87, 15.7), (s * 8.4, -0.6, 14.15), 0.4, 0.22)


def trimmings(m):
    with m.part("trim"):
        # a coil of rope hung over the left side
        for k in range(3):
            loop = [v3(6.38 + 0.16 * k, 1.35 - 0.14 * k + (1.75 + rnd(0.07)) * np.cos(a),
                       -6.0 + 0.1 * k + (1.25 + rnd(0.07)) * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 11)[:-1]]
            tube(m, loop, 0.15, "rope", ROPE, 3, closed=True, caps=False, detail=k == 1, up=(1, 0, 0))
        nail(m, (6.14, 3.0, -6.0), (1, 0, 0), 0.45)
        # a torn sack cloth thrown over the right side
        profile = [(-5.45, 1.5), (-5.62, 2.7), (-5.78, 3.16), (-6.06, 3.2), (-6.3, 2.95), (-6.32, 1.6), (-6.36, 0.5), (-6.46, -0.6)]
        tatters = [-0.3, 0.8, -0.6, 0.4, -0.8, 0.6]
        grid = []
        for i, z in enumerate(np.linspace(3.4, 7.0, len(tatters))):
            row = []
            for j, (x, y) in enumerate(profile):
                crease = np.sin(i * 2.3 + j * 0.5)
                fold = (0.14 if j > 4 else 0.02) * crease
                ragged = tatters[i] * (1.0 if j == len(profile) - 1 else 0.3 if j == len(profile) - 2 else 0)
                if j == 0:
                    ragged = rnd(0.3)
                lift = 0.08 + 0.05 * crease if j in (2, 3) else 0
                row.append((x - abs(fold), y + ragged + lift, z + rnd(0.08)))
            grid.append(row)
        sheet(m, grid, 0.08, "cloth", (0.92, 0.86, 0.76))
        # a spare spoke tied under the bed
        plank(m, (1.4, -2.85, -6.2), (2.0, -2.8, -1.0), 0.5, 0.4, wood(), "beam", jag=0.1)


def weather(m, ground=GROUND):
    """Sun on top, shade below, road dust near the ground."""
    dust = np.array((1.0, 0.86, 0.66))
    for i, (p, n) in enumerate(zip(m.p, m.n)):
        light = 0.86 + 0.14 * max(n[1], 0) - 0.16 * max(-n[1], 0)
        under = 0.82 if p[1] < -2.0 and abs(p[0]) < 5.8 else 1.0
        c = np.array(m.tint[i]) * light * under
        near = np.clip((ground + 6.0 - p[1]) / 4.5, 0, 1) * 0.6
        m.tint[i] = tuple(c * (1 - near) + dust * near * light)


def raw_body():
    kit.seed(11)
    m = Mesh(textures.wagon_atlas())
    chassis(m)
    bed(m)
    front_bench(m)
    tail_bench(m)
    shafts(m)
    trimmings(m)
    return m


def body():
    m = raw_body()
    weather(m)
    return m


# ---------------------------------------------------------------- wheels

def wheel(r, spokes, pieces, hub_r, seed):
    kit.seed(seed)
    m = Mesh(textures.wagon_atlas())
    half = 0.7

    def on(radius, a, x=0.0):
        return v3(x, radius * np.cos(a), radius * np.sin(a))

    def arc(r_in, r_out, a0, a1, wide, steps, region, tint, closed=False, detail=False, x=0.0):
        """An arc of rim: its section is (across the axle, out from the hub)."""
        angles = np.linspace(a0, a1, steps + 1)[:-1 if closed else steps + 1]
        mid = (r_in + r_out) / 2
        section = rect(2 * wide, r_out - r_in)
        centres = [on(mid, a, x) for a in angles]
        rings = [[on(mid + u, a, x + s) for s, u in section] for a in angles]
        seq = list(range(len(rings))) + ([0] if closed else [])
        widths = [np.linalg.norm(rings[0][(k + 1) % 4] - rings[0][k]) for k in range(4)]
        step_len = mid * (a1 - a0) / steps
        for k in range(4):
            ou, ov, su, sv = kit.fit(m, region, step_len * steps, widths[k])
            for j in range(len(seq) - 1):
                i0, i1 = seq[j], seq[j + 1]
                q = [rings[i0][k], rings[i1][k], rings[i1][(k + 1) % 4], rings[i0][(k + 1) % 4]]
                nrm = unit(np.cross(q[2] - q[0], q[3] - q[1]))
                if nrm @ (sum(q) / 4 - (centres[i0] + centres[i1]) / 2) < 0:
                    nrm = -nrm
                uvs = [(j, 0), (j + 1, 0), (j + 1, widths[k]), (j, widths[k])]
                ids = [m.vertex(p, nrm, kit.region_uv(m, region, ou + a * step_len * su, ov + b * sv), tint)
                       for p, (a, b) in zip(q, uvs)]
                m.quad(*ids, detail)
        if not closed:
            for i, sign in ((0, -1), (len(rings) - 1, 1)):
                a = angles[i]
                d = v3(0, -np.sin(a), np.cos(a)) * sign
                ou, ov, su, sv = kit.fit(m, "endgrain", 2 * wide, r_out - r_in)
                ids = [m.vertex(p, d, kit.region_uv(m, "endgrain", ou + (s + wide) * su, ov + (u + (r_out - r_in) / 2) * sv), tint)
                       for p, (s, u) in zip(rings[i], section)]
                m.tri(ids[0], ids[1], ids[2], detail)
                m.tri(ids[0], ids[2], ids[3], detail)

    with m.part("tyre"):
        arc(r - 0.34, r, 0, 2 * np.pi, half, 26, "iron", (0.98, 0.9, 0.8), closed=True)
    with m.part("felloe"):
        joints = [2 * np.pi * i / pieces + (rnd(0.08) if i not in (0, pieces) else 0) for i in range(pieces + 1)]
        for i in range(pieces):
            arc(r - 1.12 + rnd(0.05), r - 0.32, joints[i] + 0.008, joints[i + 1] - 0.008, 0.52 + rnd(0.03), 3 if pieces > 5 else 4,
                f"plank{(i + 1) % 4}", wood())
    angles = [2 * np.pi * i / spokes + 0.13 + rnd(0.04) for i in range(spokes)]
    with m.part("spoke"):
        broken = spokes // 2 + 1
        for i, a in enumerate(angles):
            if i == broken:     # one replaced with an iron bar
                tube(m, [on(hub_r - 0.2, a - 0.03, 0.1), on((r + hub_r) / 2, a, 0.14), on(r - 1.05, a + 0.03, 0.08)], 0.19, "iron",
                     IRON, 6, up=(1, 0, 0))
                continue
            loft(m, [(on(hub_r - 0.25, a), rect(0.54, 0.72, 0.0, 0.015)), (on(r - 1.02, a + rnd(0.012)), rect(0.38, 0.48, 0.0, 0.015))],
                 "beam", wood(), caps=False, up=(1, 0, 0))
        coil(m, on((r + hub_r) / 2 - 0.2, angles[2]), on(1, angles[2]), 0.38, 3.5, 0.1, ROPE, drift=0.9, steps=6, sides=3)
    with m.part("hub"):
        def drum(profile, sides, region, tint, smooth=True, cap="endgrain", detail=False):
            loft(m, [(v3(x, 0, 0), kit.circle(q, sides)) for x, q in profile], region, tint, smooth=smooth, cap_region=cap,
                 detail=detail)

        drum([(-1.0, hub_r * 0.68), (-0.6, hub_r * 0.95), (0.0, hub_r), (0.6, hub_r * 0.95), (1.1, hub_r * 0.68)], 10, "beam",
             (0.84, 0.76, 0.68))
        for x in (-0.76, 0.76):
            drum([(x - 0.17, hub_r * 0.97), (x + 0.17, hub_r * 0.97)], 10, "iron", IRON, smooth=False, cap="dark")
        drum([(-1.18, 0.4), (1.36, 0.4)], 7, "dark", IRON, smooth=False, cap="dark")
        plank(m, (1.25, -0.6, 0), (1.25, 0.6, 0), 0.15, 0.15, IRON, "dark", up=(1, 0, 0), cap="dark", detail=True, wobble=0)
    with m.part("stud"):
        for j in joints[:-1]:
            for s in (1, -1):
                nail(m, on(r - 0.72, j + 0.11, s * 0.53), (s, 0, 0), 0.17)
    # dust by the distance from the hub, as a wheel turns
    dust = np.array((1.0, 0.87, 0.68))
    for i, p in enumerate(m.p):
        d = np.hypot(p[1], p[2])
        c = np.array(m.tint[i]) * (0.8 + 0.2 * np.clip((d - hub_r) / 1.6, 0, 1))
        near = np.clip((d - r + 0.9) / 0.9, 0, 1) * 0.35
        m.tint[i] = tuple(c * (1 - near) + dust * near)
    return m


def wheel_rear():
    return wheel(REAR_R, 12, 6, 1.28, 12)


def wheel_front():
    return wheel(FRONT_R, 10, 5, 1.14, 13)


# ---------------------------------------------------------------- harness

SACK = (0.56, 0.47, 0.39)   # the pads: old sacking, darkened by sweat
LASH = (0.62, 0.5, 0.4)


def harness():
    """The harness as it hangs between the shafts, in the vehicle's space: a breast strap, two traces and a back strap."""
    kit.seed(14)
    m = Mesh(textures.wagon_atlas())
    xs = np.linspace(-1, 1, 13)
    with m.part("breast"):
        pts = [(x * SHAFT_X, -0.22 * (1 - x * x), BREAST_Z + 0.24 * (1 - x * x)) for x in xs]
        strap(m, pts, 1.45, 0.32, HIDE, across=(0, 1, 0))
        # a second, padded layer over the chest, bound at its ends
        pad = [(x * 6.0, -0.22 * (1 - (x * 6.0 / SHAFT_X) ** 2), BREAST_Z + 0.24 * (1 - (x * 6.0 / SHAFT_X) ** 2)) for x in xs[::2]]
        tube(m, pad, [0.24, 0.42, 0.5, 0.52, 0.5, 0.42, 0.24], "cloth", SACK, 6, up=(0, 1, 0))
        for x in (-4.2, -1.5, 1.5, 4.2):   # the lashings that hold the pad to the strap
            y = -0.22 * (1 - (x / SHAFT_X) ** 2)
            z = BREAST_Z + 0.24 * (1 - (x / SHAFT_X) ** 2)
            box(m, v3(x, y - 0.8, z), v3(x, y + 0.8, z), 0.34, 1.16, "leather", LASH, up=(1, 0, 0), cap="dark")
        for x in (-6.4, 6.4):
            ring(m, (x, -0.12, BREAST_Z + 0.15), (1, 0, 0), 0.74, 0.11, "dark", IRON, 8, 3)
    with m.part("trace"):
        for s in (1, -1):
            pts = [(s * TRACE_X, y, z) for y, z in ((0.0, BREAST_Z), (-0.4, 36.0), (-0.55, 27.0), (-0.45, 19.0), (-0.45, TRACE_END_Z))]
            tube(m, pts, 0.19, "rope", ROPE, 5)
            for z in (BREAST_Z, TRACE_END_Z):
                ring(m, (s * TRACE_X, -0.1 if z > 20 else -0.45, z), (1, 0, 0), 0.36, 0.1, "dark", IRON, 6, 3)
    with m.part("back"):
        pts = [(x * SHAFT_X, BACK_TOP * (1 - abs(x) ** 3) - 0.15 * (1 - abs(x) ** 3), BACK_Z) for x in xs]
        strap(m, pts, 1.7, 0.3, jitter(HIDE, 0.05), across=(0, 0, 1))
        pad = [(x * 5.4, BACK_TOP * (1 - abs(x * 5.4 / SHAFT_X) ** 3) - 0.22, BACK_Z) for x in xs[::2]]
        loft(m, [(v3(*p), rect(w, 0.44, 0.16)) for p, w in zip(pad, (1.5, 2.3, 2.6, 2.7, 2.6, 2.3, 1.5))], "cloth",
             SACK, up=(0, 1, 0), cap_region="cloth")
        for x in (-3.2, 3.2):
            ring(m, (x, BACK_TOP * (1 - abs(x / SHAFT_X) ** 3), BACK_Z), (0, 0, 1), 0.34, 0.09, "dark", IRON, 6, 3, detail=True)
    with m.part("loop"):    # where the straps go round the shafts
        for s in (1, -1):
            for z in (BREAST_Z, BACK_Z):
                coil(m, (s * SHAFT_X, 0, z), (0, 0, 1), 0.56, 2.0, 0.15, (0.72, 0.6, 0.48), drift=0.9, steps=6, sides=3,
                     detail=False, region="leather")
                box(m, v3(s * (SHAFT_X + 0.66), -0.3, z), v3(s * (SHAFT_X + 0.66), 0.3, z), 0.7, 0.2, "iron", RUST, up=(1, 0, 0),
                    cap="dark", detail=True)
    for i, n in enumerate(m.n):
        m.tint[i] = tuple(np.array(m.tint[i]) * (0.86 + 0.14 * max(n[1], 0) - 0.14 * max(-n[1], 0)))
    return m


# ---------------------------------------------------------------- the items, each lying on y = 0

def lift(m, factor=1.25):
    """Items are lighter than the vehicle: the icon renderer's light is dim. Also stands the mesh on y = 0, centred."""
    p = np.array(m.p)
    lo, hi = p.min(0), p.max(0)
    shift = v3(-(lo[0] + hi[0]) / 2, -lo[1], -(lo[2] + hi[2]) / 2)
    m.p = [q + shift for q in m.p]
    m.tint = [tuple(np.array(c) * factor) for c in m.tint]
    return m


def frame_item():
    """The wagon's frame knocked down: the bed's boards stacked, the shafts and axles alongside, the benches on top, all roped."""
    kit.seed(15)
    m = Mesh(textures.wagon_atlas())
    for layer in range(3):
        x = -5.2
        for i in range(5):
            w = 1.9 + rnd(0.2)
            plank(m, (x + w / 2, 0.25 + layer * 0.55, -10 + rnd(0.5)), (x + w / 2, 0.25 + layer * 0.55, 10 + rnd(0.5)), w, 0.5,
                  wood(), f"plank{(i + layer) % 4}", jag=0.1, wobble=0.03)
            x += w + 0.1
    for x, z in ((-6.0, 0.4), (6.0, -0.6)):     # the shafts
        tube(m, [v3(x, 0.5, z - 15.5), v3(x, 0.5, z + 15.5)], [SHAFT_R0, SHAFT_R1], "beam", (0.9, 0.82, 0.74), 8, cap="endgrain")
        tube(m, [v3(x, 0.5, z + 14.6), v3(x, 0.5, z + 15.4)], 0.44, "iron", RUST, 8, smooth=False)
    for z, y in ((-7.5, 1.88), (-5.9, 1.88)):   # the axles
        box(m, v3(-9.2, y, z), v3(9.2, y, z), 0.65, 0.6, "iron", IRON, ch=0.14, cap="dark")
        for s in (1, -1):
            tube(m, [v3(s * 8.2, y, z), v3(s * 8.5, y, z)], 0.55, "dark", IRON, 8, smooth=False)
    for x in (-3.0, -1.4, 1.5, 3.1):            # sills and posts
        box(m, v3(x, 1.86, -3.5 + rnd(0.6)), v3(x + rnd(0.3), 1.86, 10.2 + rnd(0.5)), 0.85, 0.55, "beam", (0.8, 0.72, 0.64), ch=0.14,
            cap="endgrain")
    part = Mesh(m.atlas)
    cushion(part, -4.6, 4.6, 0, 3.0)
    m.append(part, move=(0, -0.74, 3.6))
    for a, b in (((-4.4, 2.25, -2.2), (4.2, 2.27, -0.4)), ((4.5, 2.3, -2.8), (-3.9, 2.35, -3.4))):
        plank(m, a, b, 1.3, 0.35, wood(), "plank2", jag=0.4)   # laid across them
    for z in (-7.0, 6.5):                       # lashings round the stack
        loop = [(-6.7, 0.05, z), (6.7, 0.05, z), (6.7, 1.3, z), (3.6, 2.4, z), (2.9, 3.05, z), (-2.7, 3.05, z), (-3.8, 2.3, z),
                (-6.7, 1.3, z)]
        tube(m, [v3(*p) for p in loop], 0.2, "rope", ROPE, 5, closed=True, caps=False, up=(0, 0, 1))
    return lift(m)


def wheels_item():
    """The set of four wheels stacked flat, the big ones below, and roped."""
    m = Mesh(textures.wagon_atlas())
    stack = [wheel_rear(), wheel_rear(), wheel_front(), wheel_front()]
    kit.seed(16)
    upright = [[0, -1, 0], [1, 0, 0], [0, 0, 1]]    # the axle (x) up
    for i, w in enumerate(stack):
        a = (0.0, 0.5, -0.35, 0.8)[i]
        spin = [[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]
        m.append(w, turn=np.array(upright) @ np.array(spin), move=(rnd(0.35), 1.2 + i * 2.05, rnd(0.35)))
    top = 1.2 + 3 * 2.05 + 1.4
    for a in (0.5, 0.5 + 2 * np.pi / 3, 0.5 + 4 * np.pi / 3):
        d = v3(np.sin(a), 0, np.cos(a))
        # from the hub out over the top wheel's rim, down past the small wheels and out round the big ones
        path = ((0.3, top), (2.4, 8.4), (4.2, 8.22), (4.66, 7.8), (4.68, 4.6), (5.66, 3.75), (5.68, 0.6))
        tube(m, [d * r + v3(0, y, 0) for r, y in path], 0.18, "rope", ROPE, 5)
    return lift(m, 1.2)


def harness_item():
    """The harness coiled up: the straps in loops, the traces wound, the two pads and the rings on top."""
    kit.seed(17)
    m = Mesh(textures.wagon_atlas())

    def loop(cx, cz, rx, rz, y, wide, turn=0.0):
        pts = [v3(cx + rx * np.cos(a + turn), y + rnd(0.05), cz + rz * np.sin(a + turn)) for a in np.linspace(0, 2 * np.pi, 17)[:-1]]
        loft(m, [(p, rect(0.3, wide)) for p in pts], "leather", jitter(HIDE, 0.08), closed=True, caps=False)

    loop(-1.0, 0.0, 3.4, 2.7, 0.75, 1.5)
    loop(-0.7, 0.15, 3.0, 2.3, 0.9, 1.45, 0.4)
    loop(-1.2, -0.1, 2.5, 1.9, 1.05, 1.4, 0.9)
    for k in range(3):
        pts = [v3(2.2 + (2.1 - 0.12 * k) * np.cos(a), 0.25 + 0.34 * k, 1.0 + (2.0 - 0.1 * k) * np.sin(a))
               for a in np.linspace(0, 2 * np.pi, 15)[:-1]]
        tube(m, pts, 0.22, "rope", ROPE, 6, closed=True, caps=False)
    tube(m, [v3(-4.2, 2.0, -0.6), v3(-2.4, 2.25, 0.3), v3(0, 2.4, 0.5), v3(2.4, 2.25, 0.2), v3(3.9, 1.6, -0.8)],
         [0.3, 0.55, 0.62, 0.55, 0.3], "cloth", SACK, 8)
    for x, y, z, r in ((-2.4, 2.25, 0.3, 0.6), (0.0, 2.4, 0.5, 0.67), (2.4, 2.25, 0.2, 0.6)):
        ring(m, (x, y, z), (1, 0, 0), r, 0.13, "leather", LASH, 8, 4)
    loft(m, [(v3(x, 2.05 - x * x * 0.03, -1.9), rect(w, 0.5, 0.18)) for x, w in ((-3.0, 1.2), (-1.5, 2.0), (0.0, 2.1), (1.5, 2.0), (3.0, 1.2))],
         "cloth", SACK, cap_region="cloth")
    for x, z, y in ((-2.6, 2.1, 1.75), (2.9, -2.0, 0.9), (3.6, 0.8, 1.3), (-3.9, -1.7, 1.6)):
        ring(m, (x, y, z), (rnd(0.25), 1, rnd(0.25)), 0.72, 0.14, "dark", IRON, 10, 5)
    strap(m, [(0.9, 0.2, -3.4), (0.9, 1.9, -2.6), (1.0, 2.6, -0.8), (1.0, 2.9, 0.6), (1.0, 2.4, 2.4), (1.1, 0.4, 3.4)], 0.7, 0.2,
          (0.8, 0.68, 0.56), across=(1, 0, 0))
    return lift(m, 1.3)
