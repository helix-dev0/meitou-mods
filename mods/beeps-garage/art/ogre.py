"""Ogre .mesh (serializer 1.8) and .dds writing, and a small reader of the meshes this folder writes.

Copied from mods/hand-cart/art/ogre.py, so that this folder builds from source.zip on its own.

Layout as Meitou reads it: Meitou's docs/formats/ogre-mesh.md and src/Meitou.Data/Ogre/OgreMeshReader.cs.
Each vertex: position f3, normal f3, tangent f4, texture coordinate f2, diffuse colour ABGR (bytes R,G,B,A).
"""
import struct

import numpy as np

VERSION = b"[MeshSerializer_v1.8]\n"
VERTEX = np.dtype([("p", "<f4", 3), ("n", "<f4", 3), ("t", "<f4", 4), ("uv", "<f4", 2), ("c", "u1", 4)])


def chunk(cid, body):
    return struct.pack("<HI", cid, len(body) + 6) + body


def write_mesh(path, vertices, indices, material, lod=None):
    """One submesh. lod: list of (distance, indices) reduced index lists over the same vertices."""
    assert vertices.dtype == VERTEX
    wide = len(vertices) > 65535
    fmt = "<u4" if wide else "<u2"

    def index_block(ix):
        return struct.pack("<I?", len(ix), wide) + np.asarray(ix, fmt).tobytes()

    decl = b""
    offset = 0
    # source, type (0 f1, 1 f2, 2 f3, 3 f4, 11 colour ABGR), semantic (1 pos, 4 normal, 9 tangent, 7 uv, 5 diffuse), offset, index
    for vtype, semantic, size in ((2, 1, 12), (2, 4, 12), (3, 9, 16), (1, 7, 8), (11, 5, 4)):
        decl += chunk(0x5110, struct.pack("<5H", 0, vtype, semantic, offset, 0))
        offset += size
    assert offset == VERTEX.itemsize
    geometry = chunk(0x5000, struct.pack("<I", len(vertices))
                     + chunk(0x5100, decl)
                     + chunk(0x5200, struct.pack("<2H", 0, offset) + chunk(0x5210, vertices.tobytes())))
    sub = chunk(0x4000, material.encode() + b"\n" + struct.pack("<?", False) + index_block(indices) + geometry
                + chunk(0x4010, struct.pack("<H", 4)))
    body = struct.pack("<?", False) + sub
    if lod:
        levels = b""
        for distance, ix in lod:
            levels += chunk(0x8100, struct.pack("<f", distance) + chunk(0x8120, index_block(ix)))
        body += chunk(0x8000, b"distance_sphere\n" + struct.pack("<H?", len(lod) + 1, False) + levels)
    lo, hi = vertices["p"].min(0), vertices["p"].max(0)
    radius = float(np.linalg.norm(vertices["p"], axis=1).max())
    body += chunk(0x9000, struct.pack("<7f", *lo, *hi, radius))
    with open(path, "wb") as f:
        f.write(struct.pack("<H", 0x1000) + VERSION + chunk(0x3000, body))


def read_mesh(path):
    """Reads back what write_mesh wrote: (vertices, indices, material, [(distance, indices)], (lo, hi, radius))."""
    data = open(path, "rb").read()
    assert data[:2] == b"\x00\x10" and data[2:2 + len(VERSION)] == VERSION
    pos = 2 + len(VERSION)

    def header():
        nonlocal pos
        cid, length = struct.unpack_from("<HI", data, pos)
        pos += 6
        return cid, length

    def take(fmt):
        nonlocal pos
        out = struct.unpack_from(fmt, data, pos)
        pos += struct.calcsize(fmt)
        return out

    def line():
        nonlocal pos
        end = data.index(b"\n", pos)
        out, pos = data[pos:end].decode(), end + 1
        return out

    def index_block():
        nonlocal pos
        count, wide = take("<I?")
        out = np.frombuffer(data, "<u4" if wide else "<u2", count, pos).astype(np.int64)
        pos += count * (4 if wide else 2)
        return out

    assert header()[0] == 0x3000
    take("<?")
    assert header()[0] == 0x4000
    material = line()
    take("<?")
    indices = index_block()
    assert header()[0] == 0x5000
    count, = take("<I")
    _, length = header()
    pos += length - 6
    header()
    take("<2H")
    header()
    vertices = np.frombuffer(data, VERTEX, count, pos).copy()
    pos += count * VERTEX.itemsize
    lod, bounds = [], None
    while pos < len(data):
        cid, length = header()
        if cid == 0x4010:
            take("<H")
        elif cid == 0x8000:
            line()
            levels, _ = take("<H?")
            for _ in range(levels - 1):
                header()
                distance, = take("<f")
                header()
                lod.append((distance, index_block()))
        elif cid == 0x9000:
            v = take("<7f")
            bounds = (v[0:3], v[3:6], v[6])
        else:
            raise ValueError(f"chunk {cid:#x}")
    return vertices, indices, material, lod, bounds


# ---- DDS (DXT5) ----

def _565(c):
    r, g, b = (np.clip(np.round(c[..., i] * s / 255.0), 0, s).astype(np.uint16) for i, s in ((0, 31), (1, 63), (2, 31)))
    packed = (r << 11) | (g << 5) | b
    back = np.stack([(r << 3) | (r >> 2), (g << 2) | (g >> 4), (b << 3) | (b >> 2)], -1).astype(np.float32)
    return packed, back


def _dxt5(img):
    """img: h x w x 4 uint8, sides multiple of 4. Range fit along each block's principal axis."""
    h, w, _ = img.shape
    blocks = img.reshape(h // 4, 4, w // 4, 4, 4).transpose(0, 2, 1, 3, 4).reshape(-1, 16, 4).astype(np.float32)
    n = len(blocks)
    rgb, a = blocks[:, :, :3], blocks[:, :, 3]

    a0, a1 = a.max(1), a.min(1)
    same = a0 == a1
    steps = np.array([0, 7, 1, 2, 3, 4, 5, 6], np.float32) / 7.0
    apal = a0[:, None] + (a1 - a0)[:, None] * steps[None, :]
    aidx = np.abs(a[:, :, None] - apal[:, None, :]).argmin(2).astype(np.uint64)
    aidx[same] = 0
    abits = np.zeros(n, np.uint64)
    for i in range(16):
        abits |= aidx[:, i] << np.uint64(3 * i)

    mean = rgb.mean(1, keepdims=True)
    d = rgb - mean
    cov = np.einsum("nki,nkj->nij", d, d)
    axis = np.ones((n, 3), np.float32)
    for _ in range(6):
        axis = np.einsum("nij,nj->ni", cov, axis)
        axis /= np.maximum(np.linalg.norm(axis, axis=1, keepdims=True), 1e-8)
    t = np.einsum("nki,ni->nk", d, axis)
    hi = mean[:, 0] + axis * t.max(1)[:, None]
    lo = mean[:, 0] + axis * t.min(1)[:, None]
    c0, p0 = _565(np.clip(hi, 0, 255))
    c1, p1 = _565(np.clip(lo, 0, 255))
    swap = c0 < c1
    c0, c1 = np.where(swap, c1, c0), np.where(swap, c0, c1)
    p0, p1 = np.where(swap[:, None], p1, p0), np.where(swap[:, None], p0, p1)
    pal = np.stack([p0, p1, (2 * p0 + p1) / 3, (p0 + 2 * p1) / 3], 1)
    cidx = ((rgb[:, :, None, :] - pal[:, None, :, :]) ** 2).sum(-1).argmin(2).astype(np.uint32)
    cidx[c0 == c1] = 0
    cbits = np.zeros(n, np.uint32)
    for i in range(16):
        cbits |= cidx[:, i] << np.uint32(2 * i)

    out = np.zeros((n, 16), np.uint8)
    out[:, 0], out[:, 1] = a0.astype(np.uint8), a1.astype(np.uint8)
    for i in range(6):
        out[:, 2 + i] = (abits >> np.uint64(8 * i)) & np.uint64(0xFF)
    out[:, 8:10] = c0.astype("<u2")[:, None].view(np.uint8)
    out[:, 10:12] = c1.astype("<u2")[:, None].view(np.uint8)
    out[:, 12:16] = cbits.astype("<u4")[:, None].view(np.uint8)
    return out.tobytes()


def write_dds(path, img):
    """DXT5 with a full mip chain down to 4x4. img: h x w x 4 uint8, power-of-two sides."""
    levels = []
    cur = img
    while True:
        levels.append(_dxt5(cur))
        if min(cur.shape[:2]) <= 4:
            break
        f = cur.astype(np.float32)
        cur = np.round((f[0::2, 0::2] + f[1::2, 0::2] + f[0::2, 1::2] + f[1::2, 1::2]) / 4).astype(np.uint8)
    h, w = img.shape[:2]
    head = struct.pack("<4s7I44x", b"DDS ", 124, 0x000A1007, h, w, len(levels[0]), 0, len(levels))
    head += struct.pack("<2I4s5I", 32, 4, b"DXT5", 0, 0, 0, 0, 0)
    head += struct.pack("<5I", 0x00401008, 0, 0, 0, 0)
    assert len(head) == 128
    with open(path, "wb") as f:
        f.write(head + b"".join(levels))
