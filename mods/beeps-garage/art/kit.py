"""Geometry for the builds: a mesh with tagged parts, and the primitives the hand cart is built with
(mods/hand-cart/art/build.py): lofts, boards, tubes, nails, bent sheet, patches, rope.

Vehicle space: 10 units a metre, x to the left, y up, z forward.
"""
from contextlib import contextmanager

import numpy as np

import ogre
from textures import PX_PER_UNIT as PPU, SIZE

rng = np.random.default_rng(1)


def seed(n):
    """Each mesh starts its own stream, so that one mesh's change leaves the others as they were."""
    global rng
    rng = np.random.default_rng(n)


def v3(*a):
    return np.array(a, np.float64)


def unit(a):
    return a / max(np.linalg.norm(a), 1e-9)


def rnd(a, b=None):
    return rng.uniform(-a, a) if b is None else rng.uniform(a, b)


def jitter(tint, spread=0.06):
    return tuple(np.clip(np.array(tint) * rng.uniform(1 - spread, 1 + spread), 0, 1))


class Mesh:
    def __init__(self, atlas):
        self.atlas = atlas
        self.p, self.n, self.uv, self.tint, self.tris, self.detail, self.tag = [], [], [], [], [], [], []
        self._tags = [""]

    @contextmanager
    def part(self, name):
        """Names the vertices made inside it, for the checks."""
        self._tags.append(name)
        try:
            yield
        finally:
            self._tags.pop()

    def vertex(self, p, n, uv, tint):
        self.p.append(np.asarray(p, float))
        self.n.append(unit(np.asarray(n, float)))
        self.uv.append(uv)
        self.tint.append(tint)
        self.tag.append(self._tags[-1])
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

    def points(self, name):
        """The positions of the vertices of the parts whose name starts with name."""
        return np.array([p for p, t in zip(self.p, self.tag) if t.startswith(name)])

    def append(self, other, move=None, turn=None):
        """Adds another mesh's geometry, turned (a 3x3 matrix) and then moved."""
        rot = np.eye(3) if turn is None else np.asarray(turn, float)
        shift = v3(0, 0, 0) if move is None else v3(*move)
        base = len(self.p)
        self.p += [rot @ p + shift for p in other.p]
        self.n += [rot @ n for n in other.n]
        self.uv += other.uv
        self.tint += other.tint
        self.tag += other.tag
        self.tris += [(a + base, b + base, c + base) for a, b, c in other.tris]
        self.detail += other.detail

    def moved(self, shift):
        out = Mesh(self.atlas)
        out.append(self, move=shift)
        return out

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


def region_uv(m, region, u_px, v_px):
    x0, y0, x1, y1 = m.atlas.regions[region]
    return ((x0 + u_px) / SIZE, (y0 + v_px) / SIZE)


def fit(m, region, lu, lv):
    """Pixel offset and scale for a patch lu x lv units inside a region."""
    x0, y0, x1, y1 = m.atlas.regions[region]
    w, h = x1 - x0, y1 - y0
    wraps = w == SIZE
    su = PPU if wraps else min(PPU, (w - 6) / max(lu, 1e-6))
    sv = min(PPU, (h - 8) / max(lv, 1e-6))
    ou = rng.uniform(0, w) if wraps else rng.uniform(3, max(3.01, w - 3 - lu * su))
    ov = rng.uniform(4, max(4.01, h - 4 - lv * sv))
    return ou, ov, su, sv


def loft(m, stations, region, tint, *, smooth=False, caps=True, closed=False, cap_region=None, detail=False, up=(0, 1, 0),
         across=None):
    """A solid along a path. stations: (centre, [(side, up) outline points]); every outline has the same count. across: the
    outline's first axis held to this direction, for a band whose path turns through any angle."""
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
        if across is None:
            h = hint if abs(d @ hint) < 0.95 else unit(v3(hint[2], hint[0], hint[1]))
            side = unit(np.cross(h, d))
        else:
            side = unit(v3(*across) - d * (v3(*across) @ d))
        upv = np.cross(d, side)
        rings.append([centres[i] + side * a + upv * b for a, b in outline])
    seq = list(range(n_st)) + ([0] if closed else [])
    along = [0.0]
    for i in range(1, len(seq)):
        along.append(along[-1] + np.linalg.norm(centres[seq[i]] - centres[seq[i - 1]]))
    widths = [np.linalg.norm(rings[0][(k + 1) % n_o] - rings[0][k]) for k in range(n_o)]

    if smooth:
        perim = sum(widths)
        ou, ov, su, sv = fit(m, region, along[-1], perim)
        grid = []
        for j, i in enumerate(seq):
            row, run = [], 0.0
            for k in range(n_o + 1):
                p = rings[i][k % n_o]
                row.append(m.vertex(p, p - centres[i], region_uv(m, region, ou + along[j] * su, ov + run * sv), tint))
                run += widths[k % n_o]
            grid.append(row)
        for j in range(len(seq) - 1):
            for k in range(n_o):
                m.quad(grid[j][k], grid[j + 1][k], grid[j + 1][k + 1], grid[j][k + 1], detail)
    else:
        for k in range(n_o):
            ou, ov, su, sv = fit(m, region, along[-1], widths[k])
            for j in range(len(seq) - 1):
                i0, i1 = seq[j], seq[j + 1]
                corners = [rings[i0][k], rings[i1][k], rings[i1][(k + 1) % n_o], rings[i0][(k + 1) % n_o]]
                nrm = unit(np.cross(corners[2] - corners[0], corners[3] - corners[1]))
                if nrm @ (sum(corners) / 4 - (centres[i0] + centres[i1]) / 2) < 0:
                    nrm = -nrm
                uvs = [(along[j], 0), (along[j + 1], 0), (along[j + 1], widths[k]), (along[j], widths[k])]
                ids = [m.vertex(p, nrm, region_uv(m, region, ou + a * su, ov + b * sv), tint) for p, (a, b) in zip(corners, uvs)]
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
            ou, ov, su, sv = fit(m, reg, max(size[0], 0.01), max(size[1], 0.01))
            ids = [m.vertex(p, d, region_uv(m, reg, ou + (f[0] - lo[0]) * su, ov + (f[1] - lo[1]) * sv), tint)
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


def box(m, a, b, w, h, region, tint, *, ch=0.0, up=(0, 1, 0), detail=False, cap=None):
    """An exact straight bar from a to b: w across, h along up."""
    loft(m, [(a, rect(w, h, ch)), (b, rect(w, h, ch))], region, tint, up=up, cap_region=cap, detail=detail)


def plank(m, a, b, w, h, tint, region=None, *, ch=0.0, segs=1, warp=0.03, jag=0.0, up=(0, 1, 0), detail=False,
          cap="endgrain", wobble=0.015):
    """A rough board from a to b, w wide (across) and h thick (along up). jag: how far the end corners are splintered."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    region = region or f"plank{rng.integers(4)}"
    stations = []
    outline = rect(w, h, ch, wobble)
    for i in range(segs + 1):
        t = i / segs
        c = a + (b - a) * t
        if 0 < i < segs:
            c = c + v3(rnd(warp), rnd(warp), rnd(warp))
        stations.append((c, [(x + rnd(wobble), y + rnd(wobble)) for x, y in outline]))
    start = len(m.p)
    loft(m, stations, region, tint, up=up, cap_region=cap, detail=detail)
    if jag:
        d = unit(b - a)
        offsets = {}
        for i in range(start, len(m.p)):
            if (m.p[i] - b) @ d > -0.25:
                key = tuple(np.round(m.p[i], 3))
                offsets.setdefault(key, rnd(-jag, jag * 0.25))
                m.p[i] = m.p[i] + d * offsets[key]


def tube(m, pts, r, region, tint, sides=6, *, smooth=True, caps=True, closed=False, detail=False, cap=None, up=(0, 1, 0)):
    radii = r if isinstance(r, (list, tuple)) else [r] * len(pts)
    loft(m, [(p, circle(rr, sides, 0.0, np.pi / sides)) for p, rr in zip(pts, radii)], region, tint, smooth=smooth,
         caps=caps, closed=closed, detail=detail, cap_region=cap, up=up)


def ring(m, centre, axis, radius, thick, region, tint, steps=10, sides=4, detail=False):
    """A closed hoop round axis."""
    centre, axis = v3(*centre), unit(v3(*axis))
    a = unit(np.cross(axis, [0, 1, 0] if abs(axis[1]) < 0.9 else [1, 0, 0]))
    b = np.cross(axis, a)
    pts = [centre + (a * np.cos(t) + b * np.sin(t)) * radius for t in np.linspace(0, 2 * np.pi, steps + 1)[:-1]]
    tube(m, pts, thick, region, tint, sides, closed=True, caps=False, detail=detail, up=tuple(axis))


def nail(m, p, normal, size=0.17, tint=(0.8, 0.76, 0.72), region="dark"):
    n = unit(np.asarray(normal, float))
    a = unit(np.cross(n, [0, 1, 0] if abs(n[1]) < 0.9 else [1, 0, 0]))
    b = np.cross(n, a)
    p = v3(*p)
    base = [p + a * size, p + b * size, p - a * size, p - b * size]
    tip = p + n * size * 0.7
    ou, ov, su, sv = fit(m, region, 2 * size, 2 * size)
    for k in range(4):
        q, r = base[k], base[(k + 1) % 4]
        nrm = unit(np.cross(r - q, tip - q))
        if nrm @ n < 0:
            nrm = -nrm
        ids = [m.vertex(x, nrm, region_uv(m, region, ou + i * size * su, ov + j * size * sv), tint)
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
    ou, ov, su, sv = fit(m, region, lu, lv)
    faces = []
    for side, colour in ((0.5, tint), (-0.5, tint_back or tint)):
        ids = [[m.vertex(g[i, j] + nrm[i, j] * thick * side, nrm[i, j] * np.sign(side),
                         region_uv(m, region, ou + lu * su * i / (ni - 1), ov + lv * sv * j / (nj - 1)), colour)
                for j in range(nj)] for i in range(ni)]
        for i in range(ni - 1):
            for j in range(nj - 1):
                m.quad(ids[i][j], ids[i + 1][j], ids[i + 1][j + 1], ids[i][j + 1], detail)
        faces.append(ids)
    rim = [(i, 0) for i in range(ni)] + [(ni - 1, j) for j in range(1, nj)] \
        + [(i, nj - 1) for i in range(ni - 2, -1, -1)] + [(0, j) for j in range(nj - 2, 0, -1)]
    for k in range(len(rim)):
        (i0, j0), (i1, j1) = rim[k], rim[(k + 1) % len(rim)]
        p = [m.p[faces[0][i0][j0]], m.p[faces[0][i1][j1]], m.p[faces[1][i1][j1]], m.p[faces[1][i0][j0]]]
        # out of the sheet, along its surface
        if j0 == 0 and j1 == 0:
            out = -(dj[i0, j0] + dj[i1, j1])
        elif j0 == nj - 1 and j1 == nj - 1:
            out = dj[i0, j0] + dj[i1, j1]
        elif i0 == 0 and i1 == 0:
            out = -(di[i0, j0] + di[i1, j1])
        else:
            out = di[i0, j0] + di[i1, j1]
        side = unit(np.cross(p[1] - p[0], p[3] - p[0]))
        if side @ out < 0:
            side = -side
        ids = [m.vertex(q, side, region_uv(m, region, ou + a, ov + b), tint) for q, a, b in zip(p, (0, 20, 20, 0), (0, 0, 4, 4))]
        m.quad(*ids, detail)


def patch(m, corner, du, dv, tint, *, bend=0.05, nu=2, nv=2, thick=0.09, region="plate", nails=True, detail=False, size=0.15):
    """A nailed-on rectangle of scrap sheet: corner plus the two edge vectors, bent a little, edges ragged."""
    corner, du, dv = v3(*corner), v3(*du), v3(*dv)
    n = unit(np.cross(du, dv))
    grid = []
    for i in range(nu + 1):
        row = []
        for j in range(nv + 1):
            u, v = i / nu, j / nv
            edge_u = rnd(0.04) if i in (0, nu) else 0
            edge_v = rnd(0.04) if j in (0, nv) else 0
            inner = 0 < i < nu or 0 < j < nv
            row.append(corner + du * (u + edge_u) + dv * (v + edge_v) + n * (rnd(bend) if inner else 0))
        grid.append(row)
    sheet(m, grid, thick, region, tint, detail=detail)
    if nails:
        for u, v in ((0.12, 0.14), (0.88, 0.14), (0.12, 0.86), (0.88, 0.86)):
            nail(m, corner + du * u + dv * v + n * (thick / 2 + 0.02), n, size)


def coil(m, centre, axis, radius, turns, thick, tint, steps=7, sides=4, drift=0.0, detail=True, region="rope"):
    """Rope wound round axis."""
    centre, axis = v3(*centre), unit(v3(*axis))
    a = unit(np.cross(axis, [0, 1, 0] if abs(axis[1]) < 0.9 else [1, 0, 0]))
    b = np.cross(axis, a)
    total = max(3, int(steps * turns))
    pts = []
    for i in range(total + 1):
        t = i / total
        ang = 2 * np.pi * turns * t
        r = radius * (1 + rnd(0.04))
        pts.append(centre + a * np.cos(ang) * r + b * np.sin(ang) * r + axis * drift * (t - 0.5))
    tube(m, pts, thick, region, tint, sides, detail=detail, up=tuple(axis))


def strap(m, pts, width, thick, tint, *, across=(0, 0, 1), region="leather", detail=False):
    """A leather band through pts, width wide along `across`."""
    loft(m, [(p, rect(width, thick)) for p in pts], region, tint, across=across, detail=detail, cap_region=region)
