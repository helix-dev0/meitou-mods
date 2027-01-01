#!/usr/bin/env python3
"""Offline pictures of the built wagon and speeder, and of their items: reads ../assets back and draws it with the hand cart's
small numpy rasteriser (mods/hand-cart/art/render.py: sun, shadow, normal map, vertex colours), with plain box figures for the
riders and a garru. Not the game's lighting.

    python3 render.py [name ...]      # into pictures/; a name picks the pictures whose name has it
"""
import os
import re
import sys

import numpy as np
from PIL import Image

import kit
import ogre
import speeder
import wagon

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "..", "assets")
OUT = os.path.join(HERE, "pictures")
SUN = kit.unit(np.array((0.45, 0.8, 0.35)))

_textures = {}


def material_textures(material):
    """(colour, normal) of a material of ../assets/materials, by name."""
    if material not in _textures:
        folder = os.path.join(ASSETS, "materials")
        for file in sorted(os.listdir(folder)):
            found = re.search(r"(?ms)^material\s+%s\s*$(.*?)^}" % re.escape(material), open(os.path.join(folder, file)).read())
            if found:
                names = re.findall(r"(?m)^\s*texture\s+(\S+)", found[1])
                _textures[material] = tuple(np.array(Image.open(os.path.join(ASSETS, "textures", n)).convert("RGBA"))
                                            for n in names)
                break
        else:
            raise KeyError(material)
    return _textures[material]


def load(name):
    v, idx, material, lod, _ = ogre.read_mesh(os.path.join(ASSETS, "meshes", name))
    return dict(p=v["p"].astype(float), n=v["n"].astype(float), t=v["t"].astype(float), uv=v["uv"].astype(float),
                c=v["c"][:, :3] / 255.0, i=idx.reshape(-1, 3), tex=material_textures(material),
                low=lod[0][1].reshape(-1, 3) if lod else None)


def plain(p, n, tris, colour):
    p, n = np.array(p, float), np.array(n, float)
    return dict(p=p, n=n, t=np.zeros((len(p), 4)), uv=np.zeros((len(p), 2)), c=np.tile(colour, (len(p), 1)),
                i=np.array(tris), tex=None, low=None)


def placed(obj, at=(0, 0, 0), yaw=0.0, pitch=0.0):
    cy, sy, cp, sp = np.cos(yaw), np.sin(yaw), np.cos(pitch), np.sin(pitch)
    rot = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]])
    out = dict(obj)
    out["p"] = obj["p"] @ rot.T + at
    out["n"] = obj["n"] @ rot.T
    out["t"] = np.column_stack([obj["t"][:, :3] @ rot.T, obj["t"][:, 3]])
    return out


# ---------------------------------------------------------------- box figures

class Blocks:
    """Boxes and square bars of one plain colour."""

    def __init__(self):
        self.p, self.n, self.tris = [], [], []

    def hexa(self, corners):
        """corners: the four of one end, then the four of the other, in the same order round."""
        c = np.array(corners, float)
        mid = c.mean(0)
        for face in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            q = c[list(face)]
            nrm = kit.unit(np.cross(q[2] - q[0], q[3] - q[1]))
            if nrm @ (q.mean(0) - mid) < 0:
                nrm = -nrm
            base = len(self.p)
            self.p += list(q)
            self.n += [nrm] * 4
            self.tris += [(base, base + 1, base + 2), (base, base + 2, base + 3)]

    def box(self, lo, hi):
        (x0, y0, z0), (x1, y1, z1) = lo, hi
        self.hexa([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)])

    def bar(self, a, b, w, w2=None):
        a, b = np.array(a, float), np.array(b, float)
        d = kit.unit(b - a)
        s = kit.unit(np.cross((0, 1, 0) if abs(d[1]) < 0.9 else (0, 0, 1), d))
        u = np.cross(d, s)
        w2 = w if w2 is None else w2
        self.hexa([a + (s * i + u * j) * w / 2 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
                  + [b + (s * i + u * j) * w2 / 2 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))])

    def object(self, colour):
        return plain(self.p, self.n, self.tris, colour)


SKIN = (0.40, 0.46, 0.52)


def sitter(seat, yaw=0.0):
    """A 17-unit person as a chair pose sits them: on a cushion 4.5 over the seat's point, the back 0.42 behind it, the feet on
    the floor at the seat's height."""
    b = Blocks()
    for s in (1, -1):
        hip, knee, ankle = (s * 0.95, 5.2, 0.5), (s * 1.25, 5.1, 4.4), (s * 1.35, 0.75, 4.8)
        b.bar(hip, knee, 1.5, 1.15)
        b.bar(knee, ankle, 1.1, 0.8)
        b.box((s * 1.35 - 0.5, 0.0, 4.3), (s * 1.35 + 0.5, 0.75, 6.1))
        shoulder, elbow, hand = (s * 2.2, 10.2, 0.3), (s * 2.5, 7.3, 0.8), (s * 1.3, 6.2, 3.0)
        b.bar(shoulder, elbow, 0.95, 0.75)
        b.bar(elbow, hand, 0.75, 0.55)
    b.bar((0, 4.6, 0.55), (0, 11.0, 0.35), 2.9, 3.5)
    b.bar((0, 11.0, 0.35), (0, 12.0, 0.4), 1.0)
    b.box((-1.05, 11.8, -0.65), (1.05, 14.1, 1.45))
    return placed(b.object(SKIN), seat, yaw)


def rider():
    """A person astride the speeder: on the saddle, leaning 22 degrees, the hands on the grips and the feet on the pegs."""
    b = Blocks()
    gx, gy, gz = speeder.GRIP
    px, py, pz = speeder.PEG
    seat_z = speeder.SEAT[2]
    top = speeder.SADDLE_TOP
    lean = np.radians(22)
    spine = np.array((0, np.cos(lean), np.sin(lean)))
    waist = np.array((0, top + 0.7, seat_z + 0.2))
    chest = waist + spine * 6.0
    b.bar(waist - spine * 0.5, chest, 2.7, 3.4)
    head = chest + spine * 2.3 + (0, 0.35, 0.2)
    b.bar(chest, head - (0, 0.8, 0), 1.0)
    b.box(head - (1.05, 1.15, 1.05), head + (1.05, 1.15, 1.05))
    for s in (1, -1):
        shoulder = chest + (s * 2.2, -0.5, -0.2)
        hand = np.array((s * gx, gy + 0.15, gz - 0.1))
        elbow = bend(shoulder, hand, 3.4, 3.4, (s * 1.0, -0.4, -0.5))
        b.bar(shoulder, elbow, 0.95, 0.75)
        b.bar(elbow, hand, 0.75, 0.55)
        b.box(hand - 0.38, hand + 0.38)
        hip = waist + (s * 1.05, -0.1, 0.1)
        ankle = np.array((s * (px - 0.5), py + 0.9, pz - 0.3))
        knee = bend(hip, ankle, 4.4, 4.5, (s * 0.35, 0.5, 1.0))
        b.bar(hip, knee, 1.5, 1.15)
        b.bar(knee, ankle, 1.1, 0.8)
        b.box((s * (px - 0.5) - 0.5, py + 0.25, pz - 0.8), (s * (px - 0.5) + 0.5, py + 1.0, pz + 1.1))
    return b.object(SKIN)


def bend(a, b, first, second, towards):
    """The joint between a and b of two bones first and second long, bent towards."""
    a, b, t = np.array(a, float), np.array(b, float), np.array(towards, float)
    d = np.linalg.norm(b - a)
    d = min(d, first + second - 1e-3)
    along = kit.unit(b - a)
    x = (first ** 2 - second ** 2 + d ** 2) / (2 * d)
    h = np.sqrt(max(first ** 2 - x ** 2, 0))
    side = kit.unit(t - along * (t @ along))
    return a + along * x + side * h


def garru(z=36.0, ground=wagon.GROUND):
    """Boxes the size of a garru (17.4 wide, 27.5 high, 30 long), standing in the shafts: its middle at z."""
    b = Blocks()

    def box(x0, x1, y0, y1, z0, z1):
        b.box((x0, ground + y0, z + z0), (x1, ground + y1, z + z1))

    box(-8.7, 8.7, 13, 21, -7, 6)        # barrel
    box(-6.0, 6.0, 21, 24, -6, 4)        # back
    box(-2.5, 2.5, 24, 27.5, -5, 0)      # hump
    box(-6.5, 6.5, 11, 13, -6, 4)        # belly
    box(-3.2, 3.2, 9, 16, 6, 9)          # neck
    box(-3.0, 3.0, 4, 13, 9, 14.4)       # head
    box(-1.5, 1.5, 15, 20, -15, -7)      # tail
    for s in (1, -1):
        for z0, z1 in ((1.5, 7.5), (-11.0, -5.0)):
            box(*sorted((s * 4.0, s * 8.4)), 0, 13, z0, z1)
    return b.object((0.40, 0.31, 0.24))


# ---------------------------------------------------------------- scenes

def wagon_scene(steer=0.0):
    parts = [load("beepsgarage_wagon_body.mesh"), load("beepsgarage_harness_fitted.mesh")]
    rear, front = load("beepsgarage_wagon_wheel_rear.mesh"), load("beepsgarage_wagon_wheel_front.mesh")
    for s, spin in ((1, 0.2), (-1, 1.4)):
        yaw = 0.0 if s > 0 else np.pi
        parts.append(placed(rear, (s * wagon.REAR_MOUNT[0], wagon.REAR_AXLE_Y, wagon.REAR_MOUNT[2]), yaw, spin))
        parts.append(placed(front, (s * wagon.FRONT_MOUNT[0], wagon.FRONT_AXLE_Y, wagon.FRONT_MOUNT[2]), yaw + steer, spin))
    return parts


def seated():
    return [sitter((-3.1, -1, 10.5)), sitter((3.1, -1, 10.5)), sitter((0, -1, -12), np.pi)]


def speeder_scene():
    return [load("beepsgarage_speeder_body.mesh"), placed(load("beepsgarage_speeder_hover.mesh"), speeder.HOVER_MOUNT),
            placed(load("beepsgarage_speeder_core.mesh"), speeder.CORE_MOUNT)]


# ---------------------------------------------------------------- the rasteriser

def raster(width, height, screen, depth_values, tris, zbuf, ids, bary):
    """screen: n x 2 pixels; depth_values: per vertex 1/w (larger is nearer)."""
    for t, (a, b, c) in enumerate(tris):
        pa, pb, pc = screen[a], screen[b], screen[c]
        area = (pb[0] - pa[0]) * (pc[1] - pa[1]) - (pb[1] - pa[1]) * (pc[0] - pa[0])
        if abs(area) < 1e-9:
            continue
        x0, x1 = max(int(min(pa[0], pb[0], pc[0])), 0), min(int(max(pa[0], pb[0], pc[0])) + 1, width - 1)
        y0, y1 = max(int(min(pa[1], pb[1], pc[1])), 0), min(int(max(pa[1], pb[1], pc[1])) + 1, height - 1)
        if x1 < x0 or y1 < y0:
            continue
        x, y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        wa = ((pb[0] - x) * (pc[1] - y) - (pb[1] - y) * (pc[0] - x)) / area
        wb = ((pc[0] - x) * (pa[1] - y) - (pc[1] - y) * (pa[0] - x)) / area
        wc = 1 - wa - wb
        inside = (wa >= -1e-6) & (wb >= -1e-6) & (wc >= -1e-6)
        if not inside.any():
            continue
        za, zb, zc = depth_values[a], depth_values[b], depth_values[c]
        z = wa * za + wb * zb + wc * zc
        view = zbuf[y0:y1 + 1, x0:x1 + 1]
        win = inside & (z > view)
        if not win.any():
            continue
        view[win] = z[win]
        ids[y0:y1 + 1, x0:x1 + 1][win] = t
        pw = np.stack([wa * za, wb * zb, wc * zc], -1)[win] / z[win][:, None]   # perspective correct
        bary[y0:y1 + 1, x0:x1 + 1][win] = pw


def render(objects, towards, size=(1300, 850), fov=26, ss=2, lod=False, ground=None, margin=1.06, target=None, distance=None,
           soften=0.0):
    """The objects seen from the direction `towards`, framed to fit. ground: its height, or None for the objects alone on a
    clear background."""
    W, H = size[0] * ss, size[1] * ss
    points = np.concatenate([o["p"] for o in objects])
    target = (points.min(0) + points.max(0)) / 2 if target is None else np.array(target, float)
    back = kit.unit(np.array(towards, float))
    fwd = -back
    right = kit.unit(np.cross(fwd, (0, 1, 0) if abs(fwd[1]) < 0.99 else (0, 0, 1)))
    up = np.cross(right, fwd)
    focal = H / 2 / np.tan(np.radians(fov) / 2)
    if distance is None:
        rel = points - target
        distance = np.max(np.maximum(np.abs(rel @ right) * focal / (W / 2), np.abs(rel @ up) * focal / (H / 2)) * margin - rel @ fwd)
    eye = target + back * distance

    floor = []
    if ground is not None:
        g, n = 160.0, 40
        steps = np.linspace(-g, g, n + 1)
        p = [(x, ground, z) for x in steps for z in steps]
        tris = []
        for i in range(n):
            for j in range(n):
                a = i * (n + 1) + j
                tris += [(a, a + n + 1, a + n + 2), (a, a + n + 2, a + 1)]
        floor = [plain(p, [(0, 1, 0)] * len(p), tris, (0.55, 0.45, 0.32))]

    P, N, T, UV, C, TRI, TEX = [], [], [], [], [], [], []
    sheets = []
    base = 0
    for obj in objects + floor:
        tris = obj["low"] if lod and obj.get("low") is not None else obj["i"]
        P.append(obj["p"]); N.append(obj["n"]); T.append(obj["t"]); UV.append(obj["uv"]); C.append(obj["c"])
        TRI.append(tris + base)
        which = -1
        if obj["tex"] is not None:
            for k, s in enumerate(sheets):
                if s is obj["tex"]:
                    which = k
            if which < 0:
                sheets.append(obj["tex"])
                which = len(sheets) - 1
        TEX.append(np.full(len(tris), which))
        base += len(obj["p"])
    P, N, T, UV, C, TRI, TEX = map(np.concatenate, (P, N, T, UV, C, TRI, TEX))

    rel = P - eye
    cam = np.stack([rel @ right, rel @ up, rel @ fwd], 1)
    keep = (cam[TRI][:, :, 2] > 1.0).all(1)
    TRI, TEX = TRI[keep], TEX[keep]
    z = np.maximum(cam[:, 2], 1e-3)
    screen = np.stack([W / 2 + focal * cam[:, 0] / z, H / 2 - focal * cam[:, 1] / z], 1)
    zbuf = np.zeros((H, W))
    ids = np.full((H, W), -1)
    bary = np.zeros((H, W, 3))
    raster(W, H, screen, 1 / z, TRI, zbuf, ids, bary)

    # shadow map along the sun
    sr = kit.unit(np.cross(SUN, (0, 1, 0)))
    su = np.cross(sr, SUN)
    centre = (points.min(0) + points.max(0)) / 2
    span = np.linalg.norm(points.max(0) - points.min(0)) / 2 + 6
    S = 2000
    lp = np.stack([(P - centre) @ sr, (P - centre) @ su, P @ SUN], 1)
    sscreen = (lp[:, :2] + span) / (2 * span) * S
    sz = lp[:, 2] + 500
    zs = np.zeros((S, S))
    near = TRI[(np.abs(lp[TRI][:, :, :2]) < span).all((1, 2))]
    raster(S, S, sscreen, sz, near, zs, np.full((S, S), -1), np.zeros((S, S, 3)))

    hit = ids >= 0
    tri = TRI[ids[hit]]
    b = bary[hit]

    def lerp(a):
        return (a[tri] * b[:, :, None]).sum(1)

    pos, nrm, uv, col, tan = lerp(P), lerp(N), lerp(UV), lerp(C), lerp(T[:, :3])
    nrm /= np.maximum(np.linalg.norm(nrm, axis=1), 1e-9)[:, None]
    which = TEX[ids[hit]]
    albedo = col.copy()
    gloss = np.full(len(pos), 0.03)
    nrm_l = nrm.copy()
    for k, (diffuse, normal) in enumerate(sheets):
        m = which == k
        th, tw = diffuse.shape[:2]
        u, v = uv[m, 0] % 1 * tw - 0.5, uv[m, 1] % 1 * th - 0.5
        iu, iv = np.floor(u).astype(int), np.floor(v).astype(int)
        fu, fv = (u - iu)[:, None], (v - iv)[:, None]

        def sample(img):
            def at(dx, dy):
                return img[(iv + dy) % th, (iu + dx) % tw].astype(float) / 255
            return (at(0, 0) * (1 - fu) + at(1, 0) * fu) * (1 - fv) + (at(0, 1) * (1 - fu) + at(1, 1) * fu) * fv

        d, nm = sample(diffuse), sample(normal)
        albedo[m] = d[:, :3] * col[m]
        gloss[m] = d[:, 3]
        w = np.sign((T[:, 3][tri[m]] * b[m]).sum(1))[:, None]
        tn = tan[m] - nrm[m] * (tan[m] * nrm[m]).sum(1)[:, None]
        tn /= np.maximum(np.linalg.norm(tn, axis=1), 1e-9)[:, None]
        bn = np.cross(nrm[m], tn) * w
        x, y = nm[:, 3] * 2 - 1, nm[:, 1] * 2 - 1
        zz = np.sqrt(np.maximum(0, 1 - x * x - y * y))
        mapped = tn * x[:, None] + bn * y[:, None] + nrm[m] * zz[:, None]
        nrm_l[m] = mapped / np.maximum(np.linalg.norm(mapped, axis=1), 1e-9)[:, None]

    if ground is not None:
        sand = (which < 0) & (nrm[:, 1] > 0.99) & (np.abs(pos[:, 1] - ground) < 0.01)
        mott = (np.sin(pos[:, 0] * 0.31 + np.sin(pos[:, 2] * 0.17) * 2) * np.sin(pos[:, 2] * 0.23 + pos[:, 0] * 0.05)) * 0.04
        speck = ((np.floor(pos[:, 0] * 3) * 127.1 + np.floor(pos[:, 2] * 3) * 311.7) % 17 / 17 - 0.5) * 0.06
        albedo[sand] += (mott + speck)[sand, None]

    q = pos + nrm * 0.12
    sp = np.stack([(q - centre) @ sr, (q - centre) @ su], 1)
    sdepth = q @ SUN + 500
    lit = np.zeros(len(pos))
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            px = np.clip(((sp[:, 0] + span) / (2 * span) * S + dx).astype(int), 0, S - 1)
            py = np.clip(((sp[:, 1] + span) / (2 * span) * S + dy).astype(int), 0, S - 1)
            lit += sdepth >= zs[py, px] - 0.15
    lit /= 9

    ndl = np.maximum(nrm_l @ SUN, 0)
    hemi = (0.5 + 0.5 * nrm_l[:, 1])[:, None]
    ambient = np.array((0.30, 0.25, 0.21)) * (1 - hemi) + np.array((0.52, 0.55, 0.62)) * hemi
    view = eye - pos
    view /= np.linalg.norm(view, axis=1)[:, None]
    half = view + SUN
    half /= np.linalg.norm(half, axis=1)[:, None]
    spec = np.maximum((nrm_l * half).sum(1), 0) ** (8 + 56 * gloss) * gloss * 0.5
    colour = albedo * (ambient + (ndl * lit)[:, None] * np.array((1.15, 1.07, 0.93))) + (spec * ndl * lit)[:, None]

    img = np.zeros((H, W, 3))
    img[:] = (0.70, 0.62, 0.50)
    img[hit] = np.clip(colour, 0, 1)
    out = Image.fromarray((img * 255).astype(np.uint8))
    if ground is None:   # premultiplied while resized, so the backdrop does not fringe the edges
        out.putalpha(Image.fromarray((hit * 255).astype(np.uint8)))
        return out.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")
    return out.resize(size, Image.LANCZOS)


VIEWS = {"front": (0, 0.16, 1), "side": (1, 0.08, 0.001), "back": (0, 0.3, -1), "above": (0.001, 1, -0.02),
         "threequarter": (0.78, 0.5, 0.75), "rearquarter": (-0.7, 0.55, -0.8)}


def main(only):
    os.makedirs(OUT, exist_ok=True)
    g = wagon.GROUND
    shots = {}
    for view, towards in VIEWS.items():
        shots[f"wagon_{view}"] = (lambda: wagon_scene() + [garru()] + seated(), towards, g, {})
        shots[f"wagon_empty_{view}"] = (wagon_scene, towards, g, {})
        shots[f"speeder_{view}"] = (lambda: speeder_scene() + [rider()], towards, g, {})
        shots[f"speeder_empty_{view}"] = (speeder_scene, towards, g, {})
    shots["wagon_lock"] = (lambda: wagon_scene(wagon.MAX_STEER), (0.001, 1, -0.02), g, {})
    shots["wagon_lock_quarter"] = (lambda: wagon_scene(-wagon.MAX_STEER), (0.75, 0.35, 0.7), g, {})
    shots["wagon_under"] = (wagon_scene, (0.8, -0.3, 0.55), None, {})
    shots["wagon_distant"] = (lambda: wagon_scene() + [garru()], (0.78, 0.5, 0.75), g, {"lod": True})
    shots["speeder_parked"] = (speeder_scene, (0.9, 0.15, 0.5), speeder.SKID_BOTTOM, {})
    shots["speeder_under"] = (speeder_scene, (0.7, -0.45, 0.55), None, {})
    for name in ("wagon_frame_item", "wagon_wheels_item", "harness_item", "speeder_frame_item", "speeder_hover", "speeder_core"):
        shots[f"item_{name}"] = (lambda name=name: [load(f"beepsgarage_{name}.mesh")], (0.75, 0.62, 0.6), 0.0, {})
    for name, (objects, towards, ground, extra) in shots.items():
        if only and not any(w in name for w in only):
            continue
        image = render(objects(), towards, ground=ground, **extra)
        if ground is None:
            backdrop = Image.new("RGBA", image.size, (178, 158, 128, 255))
            image = Image.alpha_composite(backdrop, image)
        image.save(os.path.join(OUT, name + ".png"))
        print(name, flush=True)


if __name__ == "__main__":
    main(sys.argv[1:])
