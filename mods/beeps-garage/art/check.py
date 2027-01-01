#!/usr/bin/env python3
"""Checks the built files in ../assets. The meshes are read back with
ogre.py and held against the build's own vertices, whose part names then say which vertex is what; the design's numbers are
written out here, apart from the builders' constants.

    python3 check.py            # needs numpy and Pillow; exit 1 on a failure
    python3 check.py --selftest # spoils copies of the meshes and sees the checks fail
"""
import collections
import copy
import os
import re
import sys

import numpy as np
from PIL import Image

import build
import icon
import ogre
import speeder
import wagon

ASSETS = build.ASSETS
TOL = 0.3
OURS = ("beepsgarage_wagon_", "beepsgarage_harness_", "beepsgarage_speeder_")
# An icon is named by its item's id (src/Parts.cs), as the framework looks it up.
ICONS = tuple(os.path.splitext(name)[0] for name in icon.ICONS)

failures = []
quiet = False


def check(ok, what, found=""):
    if not ok:
        failures.append(what)
    if not quiet:
        print(f"{'ok  ' if ok else 'FAIL'} {what}" + (f": {found}" if found != "" else ""))


def near(value, want, what, tol=TOL):
    value, want = np.round(np.asarray(value, float), 3), np.asarray(want, float)
    check(bool(np.all(np.abs(value - want) <= tol)), f"{what} at {want.tolist()}", value.tolist())


def built():
    return {name: make() for name, (make, _) in build.MESHES.items()}


def bounds(m, part):
    p = m.points(part)
    assert len(p), f"no part {part}"
    return p.min(0), p.max(0)


def middle(m, part):
    lo, hi = bounds(m, part)
    return (lo + hi) / 2


# ---------------------------------------------------------------- files

def files(meshes):
    """The files are what build.py makes, with the far level of detail and the cart's distance."""
    for name, m in meshes.items():
        v, idx, material, lod, _ = ogre.read_mesh(os.path.join(ASSETS, "meshes", name))
        want_v, want_i = m.arrays()
        check(np.array_equal(idx, want_i) and len(v) == len(want_v) and np.allclose(v["p"], want_v["p"], atol=1e-5)
              and np.allclose(v["uv"], want_v["uv"], atol=1e-5), f"{name} reads back as built", f"{len(idx) // 3} triangles")
        ok = len(lod) == 1 and lod[0][0] == 550 and np.array_equal(lod[0][1], m.lod_indices()) and len(lod[0][1]) <= len(idx)
        check(ok, f"{name} far level at 550 units", f"{len(lod[0][1]) // 3 if lod else 0} triangles")


def names():
    """Materials and textures named exist and are ours; the icons are there in their sizes."""
    materials = {}
    for file in sorted(os.listdir(os.path.join(ASSETS, "materials"))):
        if file.startswith(OURS):
            text = open(os.path.join(ASSETS, "materials", file)).read()
            for m in re.finditer(r"(?ms)^material\s+(\S+)\s*$(.*?)^}", text):
                materials[m[1]] = re.findall(r"(?m)^\s*texture\s+(\S+)", m[2])
    for name in build.MESHES:
        material = ogre.read_mesh(os.path.join(ASSETS, "meshes", name))[2]
        textures = materials.get(material, [])
        ok = (material.startswith("BeepsGarage") and len(textures) == 2
              and all(t.startswith(OURS) and os.path.isfile(os.path.join(ASSETS, "textures", t)) for t in textures))
        check(ok and name.startswith(OURS), f"{name}: material and textures exist with our prefix", f"{material} {textures}")
    for name, (mesh, width, height, _) in icon.ICONS.items():
        path = os.path.join(ASSETS, "icons", name)
        size = Image.open(path).size if os.path.isfile(path) else None
        check(name.startswith(ICONS) and size == (width * 50, height * 50) and mesh in build.MESHES,
              f"icons/{name} is {width} x {height} cells", size)
    for file in (build.ASSETS + "/" + folder + "/" + n for folder in ("meshes", "materials", "textures", "icons")
                 for n in os.listdir(os.path.join(build.ASSETS, folder))):
        if os.path.basename(file).startswith(OURS + ICONS):
            data = open(file, "rb").read()
            if b"madbeep" in data.lower():
                check(False, f"{file} names Mad Beep")


# ---------------------------------------------------------------- shape

def outward(name, m):
    """Every shell (the triangles that share corners) holds a positive volume with its winding, and every triangle winds the
    way its normals point."""
    p, n = np.array(m.p), np.array(m.n)
    tris = np.array(m.tris)
    face = np.cross(p[tris[:, 1]] - p[tris[:, 0]], p[tris[:, 2]] - p[tris[:, 0]])
    against = int(((face * n[tris].sum(1)).sum(1) <= 0).sum())
    _, weld = np.unique(np.round(p, 3), axis=0, return_inverse=True)
    parent = list(range(weld.max() + 1))

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    for a, b, c in weld[tris]:
        parent[root(b)] = root(a)
        parent[root(c)] = root(a)
    shells = collections.defaultdict(list)
    for t, (a, _, _) in enumerate(weld[tris]):
        shells[root(a)].append(t)
    inside_out = []
    for members in shells.values():
        q = p[tris[members]]
        centre = q.reshape(-1, 3).mean(0)
        a, b, c = (q[:, k] - centre for k in range(3))
        if (a * np.cross(b, c)).sum() / 6 <= 1e-6:
            inside_out.append(m.tag[tris[members[0]][0]])
    check(against == 0 and not inside_out, f"{name}: normals outward ({len(shells)} shells)",
          f"{against} against their normals, inside out: {dict(collections.Counter(inside_out))}" if against or inside_out else "")


def budget(meshes):
    tris = {n: len(m.tris) for n, m in meshes.items()}
    w = (tris["beepsgarage_wagon_body.mesh"] + 2 * tris["beepsgarage_wagon_wheel_front.mesh"]
         + 2 * tris["beepsgarage_wagon_wheel_rear.mesh"] + tris["beepsgarage_harness_fitted.mesh"])
    s = sum(tris[f"beepsgarage_speeder_{n}.mesh"] for n in ("body", "hover", "core"))
    check(w < 9000, "wagon drawn (body, 4 wheels, harness) under 9000 triangles", w)
    check(s < 9000, "speeder drawn (frame, hover unit, core) under 9000 triangles", s)


def design_wagon(meshes):
    m = meshes["beepsgarage_wagon_body.mesh"]
    # wheel mounts: the axles' ends are where the wheels' centres rest (mount y less travel 1.6 x (1 - rest 0.5))
    for part, mount in (("axle.rear", (9.2, -2.7, -10)), ("axle.front", (9.2, -3.7, 10))):
        p = m.points(part)
        for s in (1, -1):
            end = p[p[:, 0] * s > p[:, 0].max() - 0.05]
            near((end.min(0) + end.max(0)) / 2, (s * mount[0], mount[1] - 0.8, mount[2]), f"wagon {part} end, x {s:+d}")
    for name, r, spokes in (("rear", 5.5, 12), ("front", 4.5, 10)):
        w = meshes[f"beepsgarage_wagon_wheel_{name}.mesh"]
        tyre = w.points("tyre")
        near(np.hypot(tyre[:, 1], tyre[:, 2]).max(), r, f"{name} wheel radius", 0.05)
        near([tyre[:, 0].min(), tyre[:, 0].max()], [-0.7, 0.7], f"{name} wheel rim 1.4 wide", 0.05)
        near((np.array(w.p).min(0) + np.array(w.p).max(0))[1:] / 2, (0, 0), f"{name} wheel hub at the origin (y, z)", 0.1)
    # seats: a cushion top 4.5 over each seat's point, a floor or bar at its height before the feet
    front, tail = bounds(m, "cushion.front"), bounds(m, "cushion.tail")
    for x in (-3.1, 3.1):
        p = m.points("cushion.front")
        under = p[(np.abs(p[:, 0] - x) < 3) & (p[:, 1] > 3.2)]
        near(under[:, 1].max(), 3.5, f"front cushion top by the seat at x {x} (seat y -1)")
    near([front[0][2], front[1][2]], [9.5, 13], "front bench z")
    near([front[0][0], front[1][0]], [-6.2, 6.2], "front bench half width")
    near(tail[1][1], 3.5, "tail cushion top (seat y -1)")
    near([tail[0][2], tail[1][2]], [-15, -12], "tail bench z")
    near([tail[0][0], tail[1][0]], [-4, 4], "tail bench half width")
    foot = m.points("footboard")
    boards = foot[(foot[:, 2] > 13.9) & (foot[:, 2] < 16.995) & (np.abs(foot[:, 0]) > 5)]
    near(boards[:, 1].max(), -1, "footboard top")
    near([boards[:, 2].min(), boards[:, 2].max()], [14, 17], "footboard z")
    bar = bounds(m, "footbar")
    near(bar[1][1], -1, "tail foot bar top")
    near((bar[0][2] + bar[1][2]) / 2, -16.5, "tail foot bar z")
    floor = bounds(m, "floor")
    planks = m.points("floor")
    near(planks[:, 1].max(), -1.5, "bed floor top")
    near([floor[0][0], floor[1][0]], [-6.2, 6.2], "bed half width")
    near([floor[0][2], floor[1][2]], [-11, 8.5], "bed z")
    near(bounds(m, "side")[1][1], 3, "side boards' top")
    posts = m.points("post")
    for s in (1, -1):
        zs = np.sort(posts[(posts[:, 0] * s > 5) & (posts[:, 1] > 2.5), 2])
        found = 1 + int((np.diff(zs) > 3).sum())
        check(found == 3, f"three posts on side {s:+d}", found)
    for s, side in ((1, "left"), (-1, "right")):
        pole = m.points(f"shaft.pole.{side}")
        for z, r in ((13, 0.5), (44, 0.35)):
            end = pole[np.abs(pole[:, 2] - z) < 0.05]
            near((end.min(0) + end.max(0)) / 2, (s * 10.65, 0, z), f"{side} shaft end at z {z}")
            near((end.max(0) - end.min(0))[1] / 2, r, f"{side} shaft radius at z {z}", 0.06)
    near(middle(m, "shaft.cross")[2], 14, "cross tree z")
    lowest = min(bounds(m, "shaft")[0][1], bounds(m, "brace")[0][1])
    check(lowest >= -1, "nothing of the shafts (with cross tree, irons, lashings, braces) below y -1", round(float(lowest), 3))

    h = meshes["beepsgarage_harness_fitted.mesh"]
    breast = h.points("breast")
    ends = breast[np.abs(breast[:, 0]) > 10]
    near((ends.min(0) + ends.max(0))[1:] / 2, (0, 42), "breast strap ends (y, z) on the shafts")
    near(np.abs(ends[:, 0]).max(), 10.65, "breast strap reaches the shafts")
    trace = bounds(h, "trace")
    near([trace[0][2], trace[1][2]], [14, 42], "traces from z 14 to 42", 0.5)
    back = h.points("back")
    near(back[np.abs(back[:, 0]) < 1][:, 1].max(), 5, "back strap's top y")
    near(middle(h, "back")[2], 34, "back strap z")


def sample(m, step=0.12):
    """Points over the triangles, at most about step apart."""
    p = np.array(m.p)
    out = [p]
    for a, b, c in m.tris:
        pa, pb, pc = p[a], p[b], p[c]
        k = int(np.ceil(max(np.linalg.norm(pb - pa), np.linalg.norm(pc - pa), np.linalg.norm(pc - pb)) / step)) + 1
        u, v = np.meshgrid(np.linspace(0, 1, k), np.linspace(0, 1, k))
        keep = u + v <= 1 + 1e-9
        out.append(pa + (pb - pa) * u[keep][:, None] + (pc - pa) * v[keep][:, None])
    return np.concatenate(out)


def clearance(meshes):
    """The front wheels at every angle to a lock of 0.35 rad and over their travel (0.8 either way) meet nothing of the body or
    harness. Within 1.3 of the wheel's centre the stub axle sits in the hub."""
    points = np.concatenate([sample(meshes[n]) for n in ("beepsgarage_wagon_body.mesh", "beepsgarage_harness_fitted.mesh")])
    for s in (1, -1):
        centre = np.array((s * 9.2, -4.5, 10.0))
        close = points[np.linalg.norm(points - centre, axis=1) < 7]
        worst, least = 0, np.inf
        for angle in np.linspace(-0.35, 0.35, 29):
            c, sn = np.cos(angle), np.sin(angle)
            for lift in np.linspace(-0.8, 0.8, 9):
                q = close - centre - (0, lift, 0)
                x, z = q[:, 0] * c - q[:, 2] * sn, q[:, 0] * sn + q[:, 2] * c
                r = np.hypot(q[:, 1], z)
                tyre = (np.abs(x) <= 0.7) & (r <= 4.5) & (r > 1.3)
                worst = max(worst, int(tyre.sum()))
                inner = x * s < 0
                band = inner & (r <= 4.5) & (r > 1.3)
                if band.any():
                    least = min(least, float((np.abs(x[band]) - 0.7).min()))
        check(worst == 0, f"front wheel x {s:+d} clears the body at a lock of 0.35 rad over its travel",
              f"{worst} points inside" if worst else f"{least:.2f} units to spare inward")


def design_speeder(meshes):
    m = meshes["beepsgarage_speeder_body.mesh"]
    for s, side in ((1, "left"), (-1, "right")):
        near(middle(m, f"grip.{side}"), (s * 2.4, 6.3, 2.3), f"{side} grip")
        near(middle(m, f"peg.{side}"), (s * 2.65, -1.8, -2.1), f"{side} peg")
    seat = m.points("saddle.seat")
    under = seat[(np.abs(seat[:, 2] + 3) < 2.5)]
    near(under[:, 1].max(), 3.5, "saddle top at the seat (0, -1, -3)")
    lo, hi = bounds(m, "saddle.seat")
    check(lo[2] < -3 < hi[2], "saddle spans the seat's z -3", [round(float(lo[2]), 2), round(float(hi[2]), 2)])
    for i, (x, z) in enumerate(((3.5, 9), (-3.5, 9), (3.5, -9), (-3.5, -9))):
        lo, hi = bounds(m, f"nozzle.{i}")
        near((lo + hi) / 2, (x, -3, z), f"nozzle {i} (pads at x {'+' if x > 0 else '-'}8, same y and z, undrawn)")
    skid = bounds(m, "skid.tube")
    near(skid[0][1], -5.5, "skids' lower edge", 0.05)
    check(abs(np.array(m.p)[:, 1].min() - skid[0][1]) < 0.1, "nothing reaches below the skids", round(float(np.array(m.p)[:, 1].min()), 3))
    near([skid[0][2], skid[1][2]], [-9, 9], "skids z", 0.4)
    near((skid[1][0] - skid[0][0]) / 2, 3.36, "skids at x 3 (outer edge)")
    spine = bounds(m, "spine")
    near([spine[0][2], spine[1][2]], [-13, 13], "spine z")
    near([spine[0][1], spine[1][1]], [-2, 2], "spine y")
    cowl = bounds(m, "cowl.side")
    near([cowl[0][2], cowl[1][2]], [6, 13], "cowl z")
    for name, mount, top in (("hover", speeder.HOVER_MOUNT, -1.5), ("core", speeder.CORE_MOUNT, 3.0)):
        p = np.array(meshes[f"beepsgarage_speeder_{name}.mesh"].p)
        near((p.min(0)[1], (p.min(0)[0] + p.max(0)[0]) / 2, (p.min(0)[2] + p.max(0)[2]) / 2), (0, 0, 0),
             f"{name} origin at the middle of its underside", 0.05)
        q = p + mount
        check(q[:, 1].min() > -5.5 + 0.5 and q[:, 1].max() < top + TOL, f"{name} mounted at {mount} lies over the skids, under y {top}",
              [round(float(q[:, 1].min()), 2), round(float(q[:, 1].max()), 2)])


def items(meshes):
    for name, m in meshes.items():
        if name.endswith("_item.mesh") or name.endswith(("hover.mesh", "core.mesh")):
            near(np.array(m.p)[:, 1].min(), 0, f"{name} stands on y 0", 0.05)


def geometry(meshes):
    budget(meshes)
    for name, m in meshes.items():
        outward(name, m)
    design_wagon(meshes)
    clearance(meshes)
    design_speeder(meshes)
    items(meshes)


def selftest(meshes):
    """Each spoiled copy has to make a check fail."""
    global quiet
    quiet = True

    def shifted(mesh, part, move):
        def spoil(ms):
            m = ms[mesh]
            m.p = [p + np.array(move) if t.startswith(part) else p for p, t in zip(m.p, m.tag)]
        return spoil

    def flipped(ms):
        m = ms["beepsgarage_wagon_body.mesh"]
        m.tris = [(a, c, b) for a, b, c in m.tris]

    body, frame = "beepsgarage_wagon_body.mesh", "beepsgarage_speeder_body.mesh"
    cases = {   # what is spoiled -> (how, a word of the check that has to fail)
        "front cushion 0.5 high": (shifted(body, "cushion.front", (0, 0.5, 0)), "front cushion top"),
        "rear axle 0.5 back": (shifted(body, "axle.rear", (0, 0, -0.5)), "axle.rear end"),
        "a post 1.5 out into the front wheel's sweep": (shifted(body, "post", (1.5, -1.0, 0)), "clears the body"),
        "a shaft 0.8 low": (shifted(body, "shaft.pole.left", (0, -0.8, 0)), "below y -1"),
        "a grip 0.5 in": (shifted(frame, "grip.left", (-0.5, 0, 0)), "left grip"),
        "a skid 0.4 high": (shifted(frame, "skid.tube", (0, 0.4, 0)), "skids' lower edge"),
        "the wagon's triangles turned inside out": (flipped, "normals outward"),
    }
    passed = True
    for name, (spoil, word) in cases.items():
        spoiled = copy.deepcopy(meshes)
        spoil(spoiled)
        failures.clear()
        geometry(spoiled)
        caught = [f for f in failures if word in f]
        print(f"{'ok  ' if caught else 'FAIL'} {name}: {len(failures)} check(s) failed, among them {caught[:1]}")
        passed &= bool(caught)
    return passed


def main():
    meshes = built()
    if "--selftest" in sys.argv:
        sys.exit(0 if selftest(meshes) else 1)
    files(meshes)
    names()
    geometry(meshes)
    print(f"{len(failures)} failure(s)")
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
