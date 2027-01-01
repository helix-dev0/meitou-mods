#!/usr/bin/env python3
"""Makes the hand cart's meshes, textures and material in ../assets. Everything is generated here; no game asset is read.

    python3 build.py            # needs numpy

Body mesh: vehicle space, 10 units a metre, x to the left, y up, z forward, the ground at y = GROUND, so the framework
places it with no offset. Wheel mesh: hub at the origin, axle along x, +x its outer face (Mirrored on the -x side).
"""
import os

import numpy as np

import ogre
import textures
from textures import PX_PER_UNIT as PPU, REGIONS, SIZE

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "assets")

GROUND = -7.0
FLOOR = -1.0                       # top of the load bed: 6 above the ground
BED_BACK, BED_FRONT = -10.0, 8.0   # 18 long
BED_HALF = 4.55
AXLE_Z = -1.5
WHEEL_R = 4.5
HUB_Y = GROUND + WHEEL_R
WHEEL_X = 6.15
WHEEL_HALF = 0.6                   # half the tyre's width
BAR_Z, BAR_Y = 18.6, GROUND + 10.0
PULLER_Z = 16.4                    # 8.4 ahead of the bed: a running arm swings back about 7
LOD_DISTANCE = 550.0               # units; past it nails, lashings and other small things go

MATERIAL = "handcart_scrap"

rng = np.random.default_rng(1)


def v3(*a):
    return np.array(a, np.float64)


def unit(a):
    return a / max(np.linalg.norm(a), 1e-9)


def rnd(a, b=None):
    return rng.uniform(-a, a) if b is None else rng.uniform(a, b)


class Mesh:
    def __init__(self):
        self.p, self.n, self.uv, self.tint, self.tris, self.detail = [], [], [], [], [], []

    def vertex(self, p, n, uv, tint):
        self.p.append(np.asarray(p, float))
        self.n.append(unit(np.asarray(n, float)))
        self.uv.append(uv)
        self.tint.append(tint)
        return len(self.p) - 1

    def tri(self, a, b, c, detail=False):
        pa, pb, pc = self.p[a], self.p[b], self.p[c]
        face = np.cross(pb - pa, pc - pa)
        if np.linalg.norm(face) < 1e-7:
            return
        # counter-clockwise seen from the side its normals point to
        if face @ (self.n[a] + self.n[b] + self.n[c]) < 0:
            b, c = c, b
        self.tris.append((a, b, c))
        self.detail.append(detail)

    def quad(self, a, b, c, d, detail=False):
        self.tri(a, b, c, detail)
        self.tri(a, c, d, detail)

    def arrays(self):
        out = np.zeros(len(self.p), ogre.VERTEX)
        p, n = np.array(self.p), np.array(self.n)
        uv = np.array(self.uv)
        idx = np.array(self.tris)
        tan = np.zeros((len(p), 3))
        bit = np.zeros((len(p), 3))
        e1, e2 = p[idx[:, 1]] - p[idx[:, 0]], p[idx[:, 2]] - p[idx[:, 0]]
        d1, d2 = uv[idx[:, 1]] - uv[idx[:, 0]], uv[idx[:, 2]] - uv[idx[:, 0]]
        det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
        inv = np.where(np.abs(det) > 1e-12, 1 / np.where(det == 0, 1, det), 0)
        t = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) * inv[:, None]
        b = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) * inv[:, None]
        for k in range(3):
            np.add.at(tan, idx[:, k], t)
            np.add.at(bit, idx[:, k], b)
        tan -= n * (tan * n).sum(1)[:, None]
        short = np.linalg.norm(tan, axis=1) < 1e-8
        tan[short] = np.cross(n[short], np.where(np.abs(n[short, 0:1]) < 0.9, [1, 0, 0], [0, 1, 0]))
        tan /= np.linalg.norm(tan, axis=1)[:, None]
        w = np.where((np.cross(n, tan) * bit).sum(1) < 0, -1.0, 1.0)
        out["p"], out["n"], out["uv"] = p, n, uv
        out["t"] = np.column_stack([tan, w])
        colour = np.clip(np.array(self.tint), 0, 1)
        out["c"] = np.column_stack([np.round(colour * 255), np.full(len(p), 255)]).astype(np.uint8)
        return out, idx.ravel()

    def lod_indices(self):
        return np.array([t for t, d in zip(self.tris, self.detail) if not d]).ravel()


def region_uv(region, u_px, v_px):
    x0, y0, x1, y1 = REGIONS[region]
    return ((x0 + u_px) / SIZE, (y0 + v_px) / SIZE)


def fit(region, lu, lv):
    """Pixel offset and scale for a patch lu x lv units inside a region."""
    x0, y0, x1, y1 = REGIONS[region]
    w, h = x1 - x0, y1 - y0
    wraps = w == SIZE
    su = PPU if wraps else min(PPU, (w - 6) / max(lu, 1e-6))
    sv = min(PPU, (h - 8) / max(lv, 1e-6))
    ou = rng.uniform(0, w) if wraps else rng.uniform(3, max(3.01, w - 3 - lu * su))
    ov = rng.uniform(4, max(4.01, h - 4 - lv * sv))
    return ou, ov, su, sv


def loft(m, stations, region, tint, *, smooth=False, caps=True, closed=False, cap_region=None, detail=False, up=(0, 1, 0)):
    """A solid along a path. stations: (centre, [(side, up) outline points]); every outline has the same count."""
    centres = [np.asarray(c, float) for c, _ in stations]
    n_st, n_o = len(stations), len(stations[0][1])
    rings = []
    hint = unit(np.asarray(up, float))
    for i, (c, outline) in enumerate(stations):
        if closed:
            d = centres[(i + 1) % n_st] - centres[i - 1]
        else:
            d = centres[min(i + 1, n_st - 1)] - centres[max(i - 1, 0)]
        d = unit(d)
        h = hint if abs(d @ hint) < 0.95 else v3(0, 0, 1)
        side = unit(np.cross(h, d))
        upv = np.cross(d, side)
        rings.append([centres[i] + side * a + upv * b for a, b in outline])
    seq = list(range(n_st)) + ([0] if closed else [])
    along = [0.0]
    for i in range(1, len(seq)):
        along.append(along[-1] + np.linalg.norm(centres[seq[i]] - centres[seq[i - 1]]))
    widths = [np.linalg.norm(rings[0][(k + 1) % n_o] - rings[0][k]) for k in range(n_o)]

    def outward(i, k):
        """Outline normal of edge k at station i."""
        a, b = rings[i][k], rings[i][(k + 1) % n_o]
        d = (centres[(i + 1) % n_st] - centres[i]) if i + 1 < n_st or closed else (centres[i] - centres[i - 1])
        nrm = unit(np.cross(b - a, d))
        mid = (a + b) / 2
        return nrm if nrm @ (mid - centres[i]) >= 0 else -nrm

    if smooth:
        perim = sum(widths)
        ou, ov, su, sv = fit(region, along[-1], perim)
        grid = []
        for j, i in enumerate(seq):
            row, run = [], 0.0
            for k in range(n_o + 1):
                p = rings[i][k % n_o]
                row.append(m.vertex(p, p - centres[i], region_uv(region, ou + along[j] * su, ov + run * sv), tint))
                run += widths[k % n_o]
            grid.append(row)
        for j in range(len(seq) - 1):
            for k in range(n_o):
                m.quad(grid[j][k], grid[j + 1][k], grid[j + 1][k + 1], grid[j][k + 1], detail)
    else:
        for k in range(n_o):
            ou, ov, su, sv = fit(region, along[-1], widths[k])
            prev = None
            for j in range(len(seq) - 1):
                i0, i1 = seq[j], seq[j + 1]
                corners = [rings[i0][k], rings[i1][k], rings[i1][(k + 1) % n_o], rings[i0][(k + 1) % n_o]]
                nrm = unit(np.cross(corners[2] - corners[0], corners[3] - corners[1]))
                if nrm @ (sum(corners) / 4 - (centres[i0] + centres[i1]) / 2) < 0:
                    nrm = -nrm
                uvs = [(along[j], 0), (along[j + 1], 0), (along[j + 1], widths[k]), (along[j], widths[k])]
                ids = [m.vertex(p, nrm, region_uv(region, ou + a * su, ov + b * sv), tint)
                       for p, (a, b) in zip(corners, uvs)]
                m.quad(*ids, detail)
    if caps and not closed:
        for i, sign in ((0, -1), (n_st - 1, 1)):
            d = unit(centres[min(i + 1, n_st - 1)] - centres[max(i - 1, 0)]) * sign
            ring = np.array(rings[i])
            a = unit(ring[0] - ring.mean(0))
            b = np.cross(d, a)
            flat = np.array([[(p - centres[i]) @ a, (p - centres[i]) @ b] for p in ring])
            lo, size = flat.min(0), flat.max(0) - flat.min(0)
            reg = cap_region or region
            ou, ov, su, sv = fit(reg, max(size[0], 0.01), max(size[1], 0.01))
            ids = [m.vertex(p, d, region_uv(reg, ou + (f[0] - lo[0]) * su, ov + (f[1] - lo[1]) * sv), tint)
                   for p, f in zip(ring, flat)]
            for k in range(1, n_o - 1):
                m.tri(ids[0], ids[k], ids[k + 1], detail)


def rect(w, h, ch=0.0, jit=0.0):
    """Outline of a w x h section with chamfer ch."""
    a, b = w / 2, h / 2
    if ch <= 0:
        pts = [(-a, -b), (a, -b), (a, b), (-a, b)]
    else:
        pts = [(-a + ch, -b), (a - ch, -b), (a, -b + ch), (a, b - ch), (a - ch, b), (-a + ch, b), (-a, b - ch), (-a, -b + ch)]
    return [(x + rnd(jit), y + rnd(jit)) for x, y in pts] if jit else pts


def circle(r, sides, jit=0.0, phase=0.0):
    return [((r + rnd(jit) if jit else r) * np.cos(phase + 2 * np.pi * k / sides),
             (r + rnd(jit) if jit else r) * np.sin(phase + 2 * np.pi * k / sides)) for k in range(sides)]


def plank(m, a, b, w, h, tint, region=None, *, ch=0.09, segs=2, warp=0.07, jag=0.0, up=(0, 1, 0), detail=False,
          cap="endgrain"):
    """A rough board from a to b, w wide (across) and h thick (along up). jag: how far the end corners are splintered."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    region = region or f"plank{rng.integers(4)}"
    stations = []
    outline = rect(w, h, ch, 0.025)
    for i in range(segs + 1):
        t = i / segs
        c = a + (b - a) * t
        if 0 < i < segs:
            c = c + v3(rnd(warp), rnd(warp), rnd(warp))
        wob = 1 + rnd(0.05)
        stations.append((c, [(x * wob + rnd(0.02), y + rnd(0.02)) for x, y in outline]))
    start = len(m.p)
    loft(m, stations, region, tint, up=up, cap_region=cap, detail=detail)
    if jag:
        # pull the corners of the far end back and forth along the board, the same amount for coincident vertices
        d = unit(b - a)
        offsets = {}
        for i in range(start, len(m.p)):
            if (m.p[i] - b) @ d > -0.25:
                key = tuple(np.round(m.p[i], 3))
                offsets.setdefault(key, rnd(-jag, jag * 0.25))
                m.p[i] = m.p[i] + d * offsets[key]


def tube(m, pts, r, region, tint, sides=6, *, smooth=True, caps=True, closed=False, detail=False, jit=0.0, cap=None):
    radii = r if isinstance(r, (list, tuple)) else [r] * len(pts)
    loft(m, [(p, circle(rr, sides, jit, np.pi / sides)) for p, rr in zip(pts, radii)], region, tint, smooth=smooth,
         caps=caps, closed=closed, detail=detail, cap_region=cap)


def nail(m, p, normal, size=0.17, tint=(0.8, 0.76, 0.72)):
    n = unit(np.asarray(normal, float))
    a = unit(np.cross(n, [0, 1, 0] if abs(n[1]) < 0.9 else [1, 0, 0]))
    b = np.cross(n, a)
    base = [p + a * size, p + b * size, p - a * size, p - b * size]
    tip = p + n * size * 0.7
    ou, ov, su, sv = fit("dark", 2 * size, 2 * size)
    for k in range(4):
        q, r = base[k], base[(k + 1) % 4]
        nrm = unit(np.cross(r - q, tip - q))
        if nrm @ n < 0:
            nrm = -nrm
        ids = [m.vertex(x, nrm, region_uv("dark", ou + i * size * su, ov + j * size * sv), tint)
               for x, i, j in ((q, 0, 0), (r, 2, 0), (tip, 1, 2))]
        m.tri(*ids, detail=True)


def sheet(m, grid, thick, region, tint, *, detail=False, tint_back=None):
    """A thin bent sheet through a grid[i][j] of points: both faces and the rim."""
    g = np.array(grid, float)
    ni, nj, _ = g.shape
    di = np.gradient(g, axis=0)
    dj = np.gradient(g, axis=1)
    nrm = np.cross(di, dj)
    nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    lu = np.linalg.norm(np.diff(g, axis=0), axis=2).sum(0).max()
    lv = np.linalg.norm(np.diff(g, axis=1), axis=2).sum(1).max()
    ou, ov, su, sv = fit(region, lu, lv)
    faces = []
    for side, colour in ((0.5, tint), (-0.5, tint_back or tint)):
        ids = [[m.vertex(g[i, j] + nrm[i, j] * thick * side, nrm[i, j] * np.sign(side),
                         region_uv(region, ou + lu * su * i / (ni - 1), ov + lv * sv * j / (nj - 1)), colour)
                for j in range(nj)] for i in range(ni)]
        for i in range(ni - 1):
            for j in range(nj - 1):
                m.quad(ids[i][j], ids[i + 1][j], ids[i + 1][j + 1], ids[i][j + 1], detail)
        faces.append(ids)
    rim = [(i, 0) for i in range(ni)] + [(ni - 1, j) for j in range(1, nj)] \
        + [(i, nj - 1) for i in range(ni - 2, -1, -1)] + [(0, j) for j in range(nj - 2, 0, -1)]
    centre = g.reshape(-1, 3).mean(0)
    for k in range(len(rim)):
        (i0, j0), (i1, j1) = rim[k], rim[(k + 1) % len(rim)]
        p = [m.p[faces[0][i0][j0]], m.p[faces[0][i1][j1]], m.p[faces[1][i1][j1]], m.p[faces[1][i0][j0]]]
        side = unit(np.cross(p[1] - p[0], p[3] - p[0]))
        if side @ ((p[0] + p[1]) / 2 - centre) < 0:
            side = -side
        ids = [m.vertex(q, side, region_uv(region, ou + a, ov + b), tint) for q, a, b in zip(p, (0, 20, 20, 0), (0, 0, 4, 4))]
        m.quad(*ids, detail)


def patch(m, corner, du, dv, tint, *, bend=0.06, nu=3, nv=3, thick=0.1, region="plate", nails=True, detail=False):
    """A nailed-on rectangle of scrap sheet: corner plus the two edge vectors, bent a little, edges ragged."""
    corner, du, dv = v3(*corner), v3(*du), v3(*dv)
    n = unit(np.cross(du, dv))
    grid = []
    for i in range(nu + 1):
        row = []
        for j in range(nv + 1):
            u, v = i / nu, j / nv
            edge_u = rnd(0.05) if i in (0, nu) else 0
            edge_v = rnd(0.05) if j in (0, nv) else 0
            inner = 0 < i < nu or 0 < j < nv
            row.append(corner + du * (u + edge_u) + dv * (v + edge_v) + n * (rnd(bend) if inner else 0))
        grid.append(row)
    sheet(m, grid, thick, region, tint, detail=detail)
    if nails:
        for u, v in ((0.1, 0.12), (0.9, 0.12), (0.1, 0.88), (0.9, 0.88), (0.5, 0.9), (0.5, 0.1)):
            nail(m, corner + du * u + dv * v + n * (thick / 2 + 0.02), n)


def coil(m, centre, axis, radius, turns, thick, tint, steps=8, sides=4, drift=0.0, detail=True, region="rope"):
    """Rope wound round axis."""
    centre, axis = v3(*centre), unit(v3(*axis))
    a = unit(np.cross(axis, [0, 1, 0] if abs(axis[1]) < 0.9 else [1, 0, 0]))
    b = np.cross(axis, a)
    total = max(3, int(steps * turns))
    pts = []
    for i in range(total + 1):
        t = i / total
        ang = 2 * np.pi * turns * t
        r = radius * (1 + rnd(0.05))
        pts.append(centre + a * np.cos(ang) * r + b * np.sin(ang) * r + axis * drift * (t - 0.5))
    tube(m, pts, thick, region, tint, sides, detail=detail)


# ---------------------------------------------------------------- body

WOOD = [(1.0, 0.97, 0.92), (0.9, 0.86, 0.8), (1.0, 0.93, 0.84), (0.8, 0.75, 0.7), (0.94, 0.95, 0.94)]
IRON = (0.92, 0.88, 0.84)
RUST = (1.0, 0.86, 0.74)
ROPE = (0.96, 0.9, 0.78)


def wood_tint():
    k = rng.uniform(0.92, 1.04)
    return tuple(np.clip(np.array(WOOD[rng.integers(len(WOOD))]) * k, 0, 1))


def side_path(s):
    """One shaft, which is also the bed's side rail: s = +1 left, -1 right."""
    pts = [(3.95, -1.98, -10.7), (3.98, -2.0, -5.0), (3.95, -2.02, 2.0), (4.0, -1.96, 7.6),
           (4.1, -1.45, 10.2), (4.35, 0.35, 13.1), (4.5, 2.05, 16.0), (4.55, BAR_Y - 0.05, BAR_Z), (4.62, BAR_Y + 0.12, BAR_Z + 1.1)]
    return [v3(s * x + rnd(0.05), y + rnd(0.04), z) for x, y, z in pts]


def body():
    m = Mesh()

    # the two shafts
    for s in (1, -1):
        path = side_path(s)
        sections = [rect(0.9, 0.9, 0.24, 0.035) for _ in path]
        for k in (5, 6, 7, 8):
            sections[k] = rect(0.72, 0.74, 0.22, 0.02)
        loft(m, list(zip(path, sections)), "beam", (0.92, 0.86, 0.8), cap_region="endgrain")

    # the right shaft has been broken once: an iron splint bound on with rope
    plank(m, (-4.72, -0.55, 11.3), (-4.95, 1.65, 15.1), 0.18, 0.5, IRON, "iron", ch=0, segs=1, warp=0.0, cap="dark")
    for x, y, z in ((-4.3, -0.05, 12.2), (-4.45, 1.2, 14.4)):
        coil(m, (x, y, z), (-0.1, 0.55, 0.83), 0.66, 3.0, 0.11, ROPE, drift=0.7, steps=7, detail=False)

    # cross beams under the floor
    for z, over in ((-9.2, 0.2), (AXLE_Z, 0.35), (7.0, 0.15)):
        plank(m, (-BED_HALF - over, -1.93, z + rnd(0.1)), (BED_HALF + over, -1.93, z + rnd(0.1)), 0.9, 0.72,
              (0.72, 0.66, 0.6), "beam", segs=2, warp=0.03)

    # floor: uneven boards along the cart
    widths = [1.72, 1.38, 1.92, 1.5, 1.95]
    gap = (2 * 4.45 - sum(widths)) / (len(widths) - 1)
    x = -4.45
    ends = [(-10.35, 8.2), (-9.9, 8.05), (-10.15, 8.15), (-8.6, 8.1), (-10.05, 8.25)]
    nail_rows = (-9.2, AXLE_Z, 7.0)
    for i, (w, (z0, z1)) in enumerate(zip(widths, ends)):
        cx = x + w / 2
        x += w + gap
        y = FLOOR - 0.27 + (0.0, -0.05, 0.02, -0.02, -0.04)[i]
        broken = i == 3
        if broken:
            plank(m, (cx + rnd(0.04), y, z1), (cx + rnd(0.04), y, z0), w, 0.52, (0.8, 0.74, 0.68), "plank3", jag=0.75)
        else:
            plank(m, (cx + rnd(0.04), y, z0), (cx + rnd(0.04), y, z1), w, 0.52, wood_tint(), f"plank{i % 4}", jag=0.08)
        for z in nail_rows:
            if z > z0 + 0.3:
                nail(m, v3(cx + rnd(0.2), y + 0.27, z + rnd(0.15)), (0, 1, 0), 0.16)
    # a short off-cut wedged in where the broken board ends
    plank(m, (1.62, FLOOR - 0.34, -10.2), (1.7, FLOOR - 0.34, -8.9), 1.2, 0.36, (0.68, 0.6, 0.52), "plank1", segs=1, jag=0.2)
    # sheet patched over the floor, and two flat irons across it
    patch(m, (-0.4, FLOOR + 0.06, -9.6), (0, 0, 3.4), (3.1, 0, 0), RUST, bend=0.03, thick=0.09)
    for z, x0, x1 in ((3.6, -4.2, 4.2), (-5.4, -4.2, 0.4)):
        plank(m, (x0, FLOOR + 0.04, z), (x1, FLOOR + 0.04, z + rnd(0.2)), 0.55, 0.12, IRON, "iron", ch=0, segs=2, warp=0.02,
              cap="iron")
        for xx in np.arange(x0 + 0.35, x1, 1.7):
            nail(m, v3(xx, FLOOR + 0.1, z), (0, 1, 0), 0.15)

    # side stakes
    posts = [(-9.5, 2.55, 1.95), (-1.5, 1.95, 2.45), (7.45, 3.55, 3.0)]
    for s in (1, -1):
        for z, top_l, top_r in posts:
            top = top_l if s > 0 else top_r
            lean = rnd(0.22)
            plank(m, (s * 4.62, -2.45, z), (s * (4.66 + lean), top + rnd(0.1), z + rnd(0.12)), 0.72, 0.62, wood_tint(), "beam",
                  ch=0.14, segs=1, warp=0.04, up=(0, 0, 1), jag=0.14)
            plank(m, (s * 4.6, -2.2, z), (s * 4.6, -1.5, z), 0.95, 0.85, IRON, "iron", ch=0, segs=1, up=(0, 0, 1), cap="dark", detail=True)

    def board(x, y, z0, z1, h, tint=None, jag=0.1, region=None, tilt=0.0):
        plank(m, (x, y, z0), (x + rnd(0.04), y + tilt, z1), 0.34, h, tint or wood_tint(), region, ch=0.07, jag=jag, warp=0.06)

    def stud(x, y, z, s):
        nail(m, v3(x + s * 0.19, y, z), (s, 0, 0), 0.17)

    # left side: two boards, the upper one a different age
    board(4.12, -0.32, -10.25, 8.15, 1.32, (0.9, 0.84, 0.76), region="plank1")
    board(4.14, 1.2, -9.95, 7.8, 1.12, (1.0, 0.97, 0.93), region="plank2", tilt=0.12)
    # right side: the upper board snapped and the gap closed with scrap sheet
    board(-4.12, -0.34, -10.05, 8.25, 1.34, (0.82, 0.76, 0.7), region="plank0")
    board(-4.13, 1.18, -10.2, -4.1, 1.14, region="plank3", jag=0.7)
    tube(m, [v3(-4.2, 1.3, -1.9), v3(-4.12, 1.52, 2.8), v3(-4.22, 1.45, 8.5)], 0.3, "iron", IRON, 6, smooth=False, cap="dark")
    for z, y in ((-1.5, 1.33), (7.45, 1.46)):
        coil(m, (-4.3, y, z), (0, 0, 1), 0.44, 2.6, 0.11, ROPE, drift=0.55, steps=7, detail=False)
    plank(m, (-4.13, 0.62, 7.95), (-4.14, 0.78, 2.3), 0.3, 0.55, (0.78, 0.72, 0.66), "plank3", ch=0.06, jag=0.5)
    patch(m, (-4.4, -0.1, -5.6), (0, 0.15, 6.0), (0, 1.9, -0.25), (0.96, 0.88, 0.8), bend=0.07, nails=False)
    for z, y in ((-5.2, 0.2), (-5.25, 1.5), (-0.1, 0.35), (-0.15, 1.7), (-2.6, 1.6)):
        nail(m, v3(-4.5, y, z), (-1, 0, 0), 0.18)
    for s in (1, -1):
        for z, *_ in posts:
            for y in (-0.6, -0.05, 1.25):
                stud(s * 4.12, y + rnd(0.06), z + rnd(0.12), s)
    # an iron plate over a split on the left
    patch(m, (4.34, -0.75, 4.1), (0, 1.75, 0.2), (0, -0.1, 1.9), IRON, bend=0.03, nu=2, nv=2)

    # front board, higher, and the low tail board tipped out on its ropes
    plank(m, (-4.6, -0.2, 8.05), (4.6, -0.22, 8.05), 0.36, 1.5, (0.9, 0.84, 0.76), "plank0", ch=0.07, jag=0.15, up=(0, 1, 0))
    plank(m, (4.45, 1.55, 8.06), (-4.35, 1.62, 8.06), 0.36, 1.6, wood_tint(), "plank2", ch=0.07, jag=0.45, up=(0, 1, 0))
    for x in (-3.3, -1.0, 2.2):
        nail(m, v3(x, -0.2, 8.26), (0, 0, 1))
        nail(m, v3(x + 0.3, 1.5, 8.26), (0, 0, 1))
    patch(m, (0.35, -0.75, 8.28), (3.45, 0.18, 0.02), (-0.2, 2.6, 0.03), (0.9, 0.86, 0.8), bend=0.06, nu=3, nv=2)
    plank(m, (-3.9, -0.1, -10.25), (3.95, -0.22, -10.3), 0.36, 1.5, (0.86, 0.8, 0.74), "plank3", ch=0.07, jag=0.15,
          up=(0, 1, -0.16))
    plank(m, (-3.4, -0.12, -10.52), (-2.9, 0.0, -10.5), 0.14, 1.7, IRON, "iron", ch=0, segs=1, cap="dark")
    plank(m, (2.7, -0.16, -10.55), (3.2, -0.12, -10.55), 0.14, 1.7, IRON, "iron", ch=0, segs=1, cap="dark")

    # iron bands round the stakes
    for s in (1, -1):
        for z, top_l, top_r in posts:
            y = (top_l if s > 0 else top_r) - 0.75
            plank(m, (s * 4.63, y, z), (s * 4.64, y + 0.34, z), 0.86, 0.76, IRON, "iron", ch=0, segs=1, warp=0.0,
                  up=(0, 0, 1), cap="dark", detail=True)
            nail(m, v3(s * 5.07, y + 0.17, z), (s, 0, 0), 0.16)

    # rope holding the tail board, and a coil hung on the left side
    for s in (1, -1):
        coil(m, (s * 4.62, 0.75, -9.5), (0, 1, 0), 0.62, 2.2, 0.13, ROPE, drift=0.45)
        tube(m, [v3(s * 4.62, 0.75, -10.0), v3(s * 3.9, 0.55, -10.6), v3(s * 3.4, 0.2, -10.62)], 0.12, "rope", ROPE, 5,
             detail=True)
    for k in range(3):
        loop = [v3(4.44 + 0.11 * k + rnd(0.04), 0.15 - 0.15 * k + (1.35 + rnd(0.08)) * np.cos(a),
                   -7.6 + 0.1 * k + (0.95 + rnd(0.08)) * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 11)[:-1]]
        tube(m, loop, 0.14, "rope", ROPE, 4, closed=True, caps=False, detail=k == 1)
    tube(m, [v3(3.9, 1.8, -7.6), v3(4.2, 2.0, -7.6), v3(4.6, 1.55, -7.55), v3(4.7, 1.0, -7.5)], 0.14, "rope", ROPE, 5, detail=True)

    # a torn sack cloth thrown over the front board
    profile = [(7.5, 0.4), (7.7, 1.5), (7.76, 2.55), (8.08, 2.62), (8.38, 2.4), (8.5, 1.55), (8.48, 0.7), (8.56, -0.2)]
    tatters = [-0.2, 0.75, -0.55, 0.3, -0.85, 0.5, -0.1, 0.9]
    xs = np.linspace(-3.95, -0.75, len(tatters))
    grid = []
    for i, x in enumerate(xs):
        row = []
        for j, (z, y) in enumerate(profile):
            crease = np.sin(i * 2.4 + j * 0.45)
            fold = (0.2 if j not in (2, 3, 4) else 0.04) * crease
            ragged = tatters[i] * (1.0 if j == len(profile) - 1 else 0.3 if j == len(profile) - 2 else 0)
            if j == 0:
                ragged = rnd(0.5)
            droop = 0.12 * crease if j in (2, 3, 4) else 0
            narrow = (j / (len(profile) - 1)) ** 2 * (-2.35 - x) * 0.22
            row.append((x + narrow + rnd(0.1), y + ragged + droop + (0.09 if j in (2, 3, 4) else 0),
                        z + abs(fold) * (1 if z > 8 else -1)))
        grid.append(row)
    sheet(m, grid, 0.07, "cloth", (0.9, 0.84, 0.74))

    # axle: forged bar through both hubs, on wooden blocks strapped under the shafts
    plank(m, (-WHEEL_X - 0.2, HUB_Y, AXLE_Z), (WHEEL_X + 0.2, HUB_Y, AXLE_Z), 0.55, 0.55, IRON, "iron", ch=0.14, segs=2,
          warp=0.0, cap="dark")
    for s in (1, -1):
        plank(m, (s * 4.0, -2.42, AXLE_Z - 1.7), (s * 4.0, -2.42, AXLE_Z + 1.7), 1.15, 0.62, (0.7, 0.63, 0.55), "beam", segs=1,
              ch=0.16)
        for dz in (-1.15, 1.15):
            plank(m, (s * 4.0, -2.8, AXLE_Z + dz), (s * 4.0, -1.45, AXLE_Z + dz), 1.32, 0.22, IRON, "dark", ch=0, segs=1,
                  up=(0, 0, 1), cap="dark")
        plank(m, (s * 4.9, HUB_Y, AXLE_Z), (s * 5.35, HUB_Y, AXLE_Z), 0.95, 0.95, IRON, "dark", ch=0.28, segs=1, cap="dark")

    # rest legs under the front, iron shod, each braced
    for s in (1, -1):
        # The shoe ends 0.2 under GROUND: the empty cart rides half a unit higher than its design load's height on the
        # framework's springs, so a shorter leg hangs visibly in the air when parked.
        foot = v3(s * 4.05, GROUND - 0.08, 7.7 + rnd(0.15))
        plank(m, (s * 3.85, -2.1, 6.75), foot, 0.74, 0.74, (0.82, 0.75, 0.68), "beam", segs=2, ch=0.16, up=(0, 0, 1))
        plank(m, foot + v3(0, 0.55, -0.07), foot + v3(0, -0.12, 0.03), 0.9, 0.9, IRON, "iron", segs=1, ch=0.18, up=(0, 0, 1),
              cap="dark")
        plank(m, (s * 4.0, -4.6, 7.35), (s * 3.95, -2.3, 4.5), 0.34, 0.14, IRON, "iron", ch=0, segs=1, up=(1, 0, 0), cap="dark")

    # crossbar, the grip wound with rag, lashed to the shafts
    xs = [-6.1, -4.5, -2.0, 0.6, 2.8, 4.5, 6.0]
    bar = [v3(x, BAR_Y + 0.02 + rnd(0.07), BAR_Z + rnd(0.09)) for x in xs]
    tube(m, bar, [0.38, 0.45, 0.43, 0.42, 0.44, 0.45, 0.36], "beam", (0.9, 0.82, 0.74), 7, smooth=True, cap="endgrain")
    grip = [v3(x, BAR_Y + 0.02, BAR_Z) for x in np.linspace(-2.7, 2.7, 13)]
    tube(m, grip, [0.56 + (0.07 if k % 2 else -0.02) + rnd(0.03) for k in range(13)], "cloth", (0.85, 0.74, 0.62), 8)
    for x in (-2.75, 2.75):
        coil(m, (x, BAR_Y + 0.02, BAR_Z), (1, 0, 0), 0.58, 2.0, 0.11, ROPE, drift=0.4)
    for s in (1, -1):
        for axis, drift in (((1, 0.1, 0.25), 0.9), ((0.25, 0.3, 1), 0.7)):
            coil(m, (s * 4.55, BAR_Y, BAR_Z), axis, 0.62, 2.2, 0.13, ROPE, drift=drift, steps=7, detail=axis[2] == 1)

    return m


# ---------------------------------------------------------------- wheel

def wheel():
    m = Mesh()

    def on(r, a, x=0.0):
        return v3(x, r * np.cos(a), r * np.sin(a))

    def ring(r_in, r_out, a0, a1, half, steps, region, tint, ch, caps, closed=False, jit=0.0, detail=False):
        """An arc of rim: its section is (across the axle, out from the hub)."""
        angles = np.linspace(a0, a1, steps + 1)[:-1 if closed else steps + 1]
        mid = (r_in + r_out) / 2
        stations = []
        for a in angles:
            sect = rect(2 * half, r_out - r_in, ch, jit)
            stations.append((on(mid, a), sect))
        # the loft's "up" is the outline's second axis: radial, so build it per station
        rings = [[c + v3(1, 0, 0) * s + unit(c) * u for s, u in sect] for c, sect in stations]
        n_o = len(rings[0])
        seq = list(range(len(rings))) + ([0] if closed else [])
        widths = [np.linalg.norm(rings[0][(k + 1) % n_o] - rings[0][k]) for k in range(n_o)]
        step_len = mid * (a1 - a0) / steps
        for k in range(n_o):
            ou, ov, su, sv = fit(region, step_len * steps, widths[k])
            for j in range(len(seq) - 1):
                i0, i1 = seq[j], seq[j + 1]
                quad = [rings[i0][k], rings[i1][k], rings[i1][(k + 1) % n_o], rings[i0][(k + 1) % n_o]]
                c0, c1 = stations[i0][0], stations[i1][0]
                nrm = unit(np.cross(quad[2] - quad[0], quad[3] - quad[1]))
                if nrm @ (sum(quad) / 4 - (c0 + c1) / 2) < 0:
                    nrm = -nrm
                uvs = [(j, 0), (j + 1, 0), (j + 1, widths[k]), (j, widths[k])]
                ids = [m.vertex(p, nrm, region_uv(region, ou + a * step_len * su, ov + b * sv), tint)
                       for p, (a, b) in zip(quad, uvs)]
                m.quad(*ids, detail)
        if caps:
            for i, sign in ((0, -1), (len(rings) - 1, 1)):
                a = angles[i]
                d = v3(0, -np.sin(a), np.cos(a)) * sign
                ou, ov, su, sv = fit("endgrain", 2 * half, r_out - r_in)
                c = stations[i][0]
                ids = [m.vertex(p, d, region_uv("endgrain", ou + ((p - c)[0] + half) * su,
                                                ov + (np.linalg.norm(p[1:]) - r_in) * sv), tint) for p in rings[i]]
                for k in range(1, n_o - 1):
                    m.tri(ids[0], ids[k], ids[k + 1], detail)

    # iron tyre, dusty
    ring(4.14, WHEEL_R, 0, 2 * np.pi, WHEEL_HALF, 24, "iron", (0.98, 0.9, 0.8), 0.0, False, closed=True)
    # wooden rim in six unequal pieces
    joints = [0.0, 1.02, 2.12, 3.1, 4.2, 5.2, 2 * np.pi]
    for i in range(6):
        ring(3.3 + rnd(0.07), 4.17, joints[i] + 0.012, joints[i + 1] - 0.012, 0.46 + rnd(0.04), 3,
             f"plank{(i + 1) % 4}", wood_tint(), 0.09, True)

    # spokes: seven wooden ones at uneven angles and an iron bar where one broke
    angles = [2 * np.pi * i / 8 + 0.2 + rnd(0.07) for i in range(8)]
    for i, a in enumerate(angles):
        if i == 5:
            tube(m, [on(0.9, a - 0.04, 0.12), on(2.2, a, 0.16), on(3.45, a + 0.05, 0.1)], 0.2, "iron", IRON, 6)
            continue
        tint = wood_tint()
        loft(m, [(on(0.9, a), rect(0.56, 0.74, 0.17, 0.02)), (on(2.0, a + rnd(0.015)), rect(0.46, 0.6, 0.14, 0.02)),
                 (on(3.42, a + rnd(0.02)), rect(0.42, 0.52, 0.12, 0.02))], "beam", tint, caps=False, up=(1, 0, 0))
        if i == 2:
            d = unit(on(1, a))
            coil(m, on(2.15, a), d, 0.37, 4.5, 0.11, ROPE, drift=1.0, steps=6, sides=3)

    # hub: a fat drum turned from one log, iron banded, the axle's end pinned through
    def along_x(profile, sides, region, tint, smooth=True, cap="endgrain"):
        loft(m, [(v3(x, 0, 0), circle(r, sides)) for x, r in profile], region, tint, smooth=smooth, cap_region=cap, up=(0, 1, 0))

    along_x([(-1.12, 0.78), (-0.62, 1.12), (0.0, 1.18), (0.62, 1.12), (1.12, 0.78)], 10, "beam", (0.84, 0.76, 0.68))
    for x in (-0.78, 0.78):
        along_x([(x - 0.17, 1.14), (x + 0.17, 1.14)], 10, "iron", IRON, smooth=False, cap="dark")
    along_x([(-1.38, 0.42), (1.38, 0.42)], 8, "dark", IRON, smooth=False, cap="dark")
    for s in (1, -1):
        plank(m, (s * 1.3, -0.62, 0), (s * 1.3, 0.62, 0), 0.16, 0.16, IRON, "dark", ch=0, segs=1, up=(1, 0, 0), cap="dark",
              detail=True)

    # strap bolted over one rim joint, on both faces
    for s in (1, -1):
        ring(3.45, 4.05, joints[2] - 0.3, joints[2] + 0.3, 0.06, 3, "plate", RUST, 0.0, False)
        shift = s * 0.52
        for i in range(len(m.p) - 3 * 4 * 4, len(m.p)):
            m.p[i] = m.p[i] + v3(shift, 0, 0)
        for da in (-0.2, 0.2):
            nail(m, on(3.75, joints[2] + da, s * 0.58), (s, 0, 0), 0.19)
        for i, j in enumerate(joints[:-1]):
            if i != 2:
                nail(m, on(3.75, j + 0.16, s * 0.49), (s, 0, 0), 0.17)
    return m


# ---------------------------------------------------------------- shading baked into the vertex colours

def weather_body(m):
    """Sun on top, shade below, road dust near the ground."""
    dust = np.array((1.0, 0.86, 0.66))
    for i, (p, n) in enumerate(zip(m.p, m.n)):
        light = 0.86 + 0.14 * max(n[1], 0) - 0.16 * max(-n[1], 0)
        under = 1.0 if p[1] > -1.6 or abs(p[0]) > 4.4 or p[2] > 8.2 or p[2] < -10.2 else 0.82
        c = np.array(m.tint[i]) * light * under
        near = np.clip((-2.6 - p[1]) / 3.5, 0, 1) * 0.6
        m.tint[i] = tuple(c * (1 - near) + dust * near * light)


def weather_wheel(m):
    """A wheel turns, so dust goes by distance from the hub."""
    dust = np.array((1.0, 0.87, 0.68))
    for i, p in enumerate(m.p):
        r = np.hypot(p[1], p[2])
        c = np.array(m.tint[i]) * (0.8 + 0.2 * np.clip((r - 0.9) / 1.6, 0, 1))
        near = np.clip((r - 3.6) / 0.9, 0, 1) * 0.35
        m.tint[i] = tuple(c * (1 - near) + dust * near)


# ---------------------------------------------------------------- the carried item

def item():
    """The cart knocked down for carrying, as the item in an inventory or on the ground: the body with both wheels off,
    laid flat on the bed. Lighter than the vehicle: the icon renderer's light is dim."""
    m = body()
    weather_body(m)
    for z in (-5.6, 3.4):
        w = wheel()
        weather_wheel(w)
        base = len(m.p)
        # turned about z: the axle upright, the wheel's outer face up
        m.p += [v3(-p[1], p[0], p[2]) + (0, 2.55, z) for p in w.p]
        m.n += [v3(-n[1], n[0], n[2]) for n in w.n]
        m.uv += w.uv
        m.tint += w.tint
        m.tris += [(a + base, b + base, c + base) for a, b, c in w.tris]
        m.detail += w.detail
    m.tint = [tuple(np.array(c) * 1.3) for c in m.tint]
    # Without its wheels it rests on its legs and the tail of the bed: tipped back on its feet until the tail is down too.
    foot = min(m.p, key=lambda p: p[1])
    tip = min(np.arctan2(p[1] - foot[1], foot[2] - p[2]) for p in m.p if p[2] < foot[2] - 1)
    turn = np.array(((1, 0, 0), (0, np.cos(tip), np.sin(tip)), (0, -np.sin(tip), np.cos(tip))))
    m.p = [turn @ (p - foot) + foot for p in m.p]
    m.n = [turn @ n for n in m.n]
    # The game puts a dropped item's origin on the ground, so its lowest point is there.
    low = min(p[1] for p in m.p)
    m.p = [p - v3(0, low, 0) for p in m.p]
    return m


MATERIAL_SCRIPT = f"""// The hand cart's one material: an atlas made by art/textures.py. Vertex colours carry the weathering.
material {MATERIAL}
{{
\ttechnique
\t{{
\t\tpass
\t\t{{
\t\t\tdiffuse vertexcolour
\t\t\ttexture_unit diffuse
\t\t\t{{
\t\t\t\ttexture handcart_diffuse.dds
\t\t\t}}
\t\t\ttexture_unit normal
\t\t\t{{
\t\t\t\ttexture handcart_normal.dds
\t\t\t}}
\t\t}}
\t}}
}}
"""


def main():
    os.makedirs(OUT, exist_ok=True)
    diffuse, normal = textures.make_atlas()
    ogre.write_dds(os.path.join(OUT, "handcart_diffuse.dds"), diffuse)
    ogre.write_dds(os.path.join(OUT, "handcart_normal.dds"), normal)
    with open(os.path.join(OUT, "handcart.material"), "w") as f:
        f.write(MATERIAL_SCRIPT)
    for name, make, weather in (("handcart_body.mesh", body, weather_body), ("handcart_wheel.mesh", wheel, weather_wheel),
                                ("handcart_item.mesh", item, None)):
        m = make()
        if weather:
            weather(m)
        vertices, indices = m.arrays()
        low = m.lod_indices()
        ogre.write_mesh(os.path.join(OUT, name), vertices, indices, MATERIAL, lod=[(LOD_DISTANCE, low)])
        lo, hi = vertices["p"].min(0), vertices["p"].max(0)
        print(f"{name}: {len(vertices)} vertices, {len(indices) // 3} triangles ({len(low) // 3} distant), "
              f"bounds {np.round(lo, 2).tolist()} .. {np.round(hi, 2).tolist()}")
    for name in sorted(os.listdir(OUT)):
        print(f"  {name}: {os.path.getsize(os.path.join(OUT, name))} bytes")


if __name__ == "__main__":
    main()
