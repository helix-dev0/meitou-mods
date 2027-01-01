#!/usr/bin/env python3
"""Offline pictures of the built cart: reads ../assets back and draws it with a small numpy rasteriser (sun, shadow,
normal map, vertex colours), with a plain 17-unit figure for scale. Not the game's lighting.

    python3 render.py [output folder]          # default preview/
"""
import os
import sys

import numpy as np
from PIL import Image

import build
import ogre

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "..", "assets")
SUN = build.unit(np.array((0.45, 0.8, 0.35)))


def load(name):
    v, idx, material, lod, _ = ogre.read_mesh(os.path.join(ASSETS, name))
    return dict(p=v["p"].astype(float), n=v["n"].astype(float), t=v["t"].astype(float), uv=v["uv"].astype(float),
                c=v["c"][:, :3] / 255.0, i=idx.reshape(-1, 3), tex=True, low=lod[0][1].reshape(-1, 3) if lod else None)


def plain(mesh, colour):
    p, n = np.array(mesh.p), np.array(mesh.n)
    return dict(p=p, n=n, t=np.zeros((len(p), 4)), uv=np.zeros((len(p), 2)), c=np.tile(colour, (len(p), 1)),
                i=np.array(mesh.tris), tex=False)


def placed(obj, at=(0, 0, 0), yaw=0.0, pitch=0.0):
    cy, sy, cp, sp = np.cos(yaw), np.sin(yaw), np.cos(pitch), np.sin(pitch)
    rot = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]])
    out = dict(obj)
    out["p"] = obj["p"] @ rot.T + at
    out["n"] = obj["n"] @ rot.T
    out["t"] = np.column_stack([obj["t"][:, :3] @ rot.T, obj["t"][:, 3]])
    return out


def cart():
    body, wheel = load("handcart_body.mesh"), load("handcart_wheel.mesh")
    return [body,
            placed(wheel, (build.WHEEL_X, build.HUB_Y, build.AXLE_Z), pitch=0.35),
            placed(wheel, (-build.WHEEL_X, build.HUB_Y, build.AXLE_Z), yaw=np.pi, pitch=1.3)]


def limb(m, pts, radii):
    pts = [np.array(p, float) for p in pts]
    build.tube(m, pts, list(radii), "beam", (1, 1, 1), 8)


def figure(walking=True):
    """A stand-in person, 17 units tall, feet at the origin, facing +z."""
    m = build.Mesh()
    step = 2.6 if walking else 0.0
    for s, z in ((1, step), (-1, -step)):
        limb(m, [(s * 1.0, 8.6, 0), (s * 1.0, 4.6, z * 0.55 + 0.25), (s * 1.0, 0.7, z)], (0.95, 0.7, 0.5))
        limb(m, [(s * 1.0, 0.45, z - 0.4), (s * 1.0, 0.45, z + 1.3)], (0.45, 0.4))
        hand = (s * 2.9, 8.2, -z * 0.45 + 0.3) if walking else (s * 2.9, 7.6, 0)
        limb(m, [(s * 2.1, 13.7, 0), (s * 2.75, 11.0, -z * 0.2 - 0.2), hand], (0.72, 0.55, 0.4))
    limb(m, [(0, 8.3, 0), (0, 10.4, 0), (0, 13.6, 0), (0, 14.3, 0)], (1.55, 1.35, 1.9, 0.9))
    limb(m, [(0, 14.0, 0), (0, 15.0, 0.1)], (0.6, 0.55))
    limb(m, [(0, 14.7, 0.15), (0, 15.2, 0.2), (0, 16.3, 0.15), (0, 17.0, 0.1)], (0.55, 1.1, 1.05, 0.35))
    return plain(m, (0.42, 0.33, 0.27))


def lying():
    """The figure on its back on the bed, head to the tail board."""
    f = placed(figure(False), pitch=-np.pi / 2)   # up becomes -z
    return placed(f, (0, build.FLOOR + 1.6, build.BED_FRONT - 0.6))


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


def render(objects, eye, target, size=(1300, 850), fov=32, textures=None, ss=2, lod=False, stage=True):
    """stage: the ground and the sand-coloured backdrop; False gives the objects alone on a clear background."""
    W, H = size[0] * ss, size[1] * ss
    eye, target = np.array(eye, float), np.array(target, float)
    fwd = build.unit(target - eye)
    right = build.unit(np.cross(fwd, (0, 1, 0) if abs(fwd[1]) < 0.99 else (0, 0, 1)))
    up = np.cross(right, fwd)
    focal = H / 2 / np.tan(np.radians(fov) / 2)

    P, N, T, UV, C, TRI, TEX = [], [], [], [], [], [], []
    base = 0
    g = 90.0
    # subdivided so the near plane never cuts a ground triangle
    ground = build.Mesh()
    steps = np.linspace(-g, g, 25)
    grid = [[ground.vertex((x, build.GROUND, z), (0, 1, 0), (0, 0), (1, 1, 1)) for z in steps] for x in steps]
    for i in range(24):
        for j in range(24):
            ground.quad(grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1])
    for obj in objects + ([plain(ground, (0.55, 0.45, 0.32))] if stage else []):
        tris = obj["low"] if lod and obj.get("low") is not None else obj["i"]
        P.append(obj["p"]); N.append(obj["n"]); T.append(obj["t"]); UV.append(obj["uv"]); C.append(obj["c"])
        TRI.append(tris + base)
        TEX.append(np.full(len(tris), obj["tex"]))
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
    sr = build.unit(np.cross(SUN, (0, 1, 0)))
    su = np.cross(sr, SUN)
    S, span = 1600, 36.0
    lp = np.stack([P @ sr, P @ su, P @ SUN], 1)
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
    nrm /= np.linalg.norm(nrm, axis=1)[:, None]
    textured = TEX[ids[hit]]
    albedo = col.copy()
    gloss = np.full(len(pos), 0.03)
    diffuse, normal = textures
    th, tw = diffuse.shape[:2]
    u, v = uv[:, 0] % 1 * tw - 0.5, uv[:, 1] % 1 * th - 0.5
    iu, iv = np.floor(u).astype(int), np.floor(v).astype(int)
    fu, fv = (u - iu)[:, None], (v - iv)[:, None]

    def sample(img):
        def at(dx, dy):
            return img[(iv + dy) % th, (iu + dx) % tw].astype(float) / 255
        return (at(0, 0) * (1 - fu) + at(1, 0) * fu) * (1 - fv) + (at(0, 1) * (1 - fu) + at(1, 1) * fu) * fv

    d, nm = sample(diffuse), sample(normal)
    albedo[textured] = d[textured, :3] * col[textured]
    gloss[textured] = d[textured, 3]
    w = np.sign((T[:, 3][tri] * b).sum(1))[:, None]
    tn = tan - nrm * (tan * nrm).sum(1)[:, None]
    tn /= np.maximum(np.linalg.norm(tn, axis=1), 1e-9)[:, None]
    bn = np.cross(nrm, tn) * w
    x, y = nm[:, 3] * 2 - 1, nm[:, 1] * 2 - 1
    zz = np.sqrt(np.maximum(0, 1 - x * x - y * y))
    mapped = tn * x[:, None] + bn * y[:, None] + nrm * zz[:, None]
    nrm_l = np.where(textured[:, None], mapped, nrm)
    nrm_l /= np.linalg.norm(nrm_l, axis=1)[:, None]

    # ground colour: sand with soft mottling
    sand = ~textured & (nrm[:, 1] > 0.99) & (np.abs(pos[:, 1] - build.GROUND) < 0.01)
    mott = (np.sin(pos[:, 0] * 0.31 + np.sin(pos[:, 2] * 0.17) * 2) * np.sin(pos[:, 2] * 0.23 + pos[:, 0] * 0.05)) * 0.04
    speck = ((np.floor(pos[:, 0] * 3) * 127.1 + np.floor(pos[:, 2] * 3) * 311.7) % 17 / 17 - 0.5) * 0.06
    albedo[sand] += (mott + speck)[sand, None]

    q = pos + nrm * 0.12
    sp = np.stack([q @ sr, q @ su], 1)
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
    if not stage:   # premultiplied while resized, so the backdrop does not fringe the edges
        out.putalpha(Image.fromarray((hit * 255).astype(np.uint8)))
        return out.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")
    return out.resize(size, Image.LANCZOS)


def textures():
    return tuple(np.array(Image.open(os.path.join(ASSETS, f"handcart_{n}.dds")).convert("RGBA")) for n in ("diffuse", "normal"))


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "preview")
    os.makedirs(out, exist_ok=True)
    tex = textures()
    base = cart()
    puller = placed(figure(), (0, build.GROUND, build.PULLER_Z))
    stander = placed(figure(False), (13, build.GROUND, -2), yaw=0.0)
    t = (0, -1, 2.5)
    views = {
        "offline_front_left": (base + [puller], (42, 17, 46), t),
        "offline_rear_right": (base + [puller], (-40, 20, -44), t),
        "offline_side": (base + [puller], (88, 3, 3), (0, 0, 3)),
        "offline_top": (base + [puller], (0.1, 88, 3), (0, -1, 3.0)),
        "offline_front": (base + [puller], (0, 6, 82), (0, -1, 0)),
        "offline_rear": (base, (0, 14, -62), (0, -2, 0)),
        "offline_passenger": (base + [puller, lying()], (30, 30, -26), (0, -2, 1)),
        "offline_scale": (base + [stander], (48, 14, 40), (3, 0, 0)),
        "offline_close": (base, (24, 9, -18), (3, -2, -3)),
    }
    only = sys.argv[2:]
    for name, (objects, eye, target) in views.items():
        if only and name.split("_", 1)[1] not in only:
            continue
        render(objects, eye, target, textures=tex).save(os.path.join(out, name + ".png"))
        print(name)


if __name__ == "__main__":
    main()
