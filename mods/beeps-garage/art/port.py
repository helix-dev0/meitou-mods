"""Rebuilds ../assets from a checkout of Mad Beep 0.5.0 (deseven, AGPL-3.0): only what the four vehicles and their parts use, every
file and every name in them moved from Mad Beep's to ours, so that the two mods can be installed side by side.

    python3 port.py <Mad Beep checkout>

Needs Pillow (the icons are resized to our parts' cells and the frames' drawn from the vehicles' pictures). The geometry, textures,
poses and pictures are Mad Beep's; what this changes is names, file names, icon sizes and which animations a skeleton file holds."""
import pathlib
import re
import shutil
import struct
import sys

from PIL import Image

HERE = pathlib.Path(__file__).resolve().parent
ASSETS = HERE.parent / "assets"

MESHES = [
    # The four chassis and what is built into them.
    "rat_body", "puma_body", "puma_axles", "halo_body", "bones_body", "bones_fork", "bones_legs", "bones_arm", "drivetrain_rod",
    # Bays and beds.
    "rat_seats", "rat_cargo", "halo_seats", "halo_cargo", "puma_seats", "puma_cargo", "puma_turret", "harpoon_neck",
    # Engines as the chassis carry them, the tank and the tyres.
    "engine_rattler", "engine_v6", "engine_six", "halo_exhaust_six", "bones_fitting_rattler", "tank_stock_light",
    "tyre_allterrain", "tyre_allterrain_item",
]
PICTURES = ["rat_top", "puma_top", "halo_top", "bones_top"]
SKELETONS = ["poses_male", "poses_female"]
# The clips our seats name, by what follows the mod's name in them.
CLIPS = ["sit low", "sit low tucked", "drive low", "handlebars"]
# A part's icon: our component id, Mad Beep's icon, and the part's size in inventory cells (Parts.cs), 50 pixels a cell.
ICONS = [
    ("engine-small", "engine-rattler", 5, 4), ("engine-medium", "engine-v6", 5, 4), ("engine-ancient", "engine-six", 5, 4),
    ("tyres", "tyres-allterrain-small", 4, 4), ("tank", "tank-stock-light", 4, 3), ("bench", "bay-bench", 4, 3), ("trunk", "bay-trunk", 4, 3),
    ("truck-bed", "bay-racks", 4, 4), ("truck-benches", "bay-benches", 4, 4), ("turret-mount", "bay-guntub", 4, 4),
    ("turret-crossbow", "turret-crossbow", 3, 4), ("turret-harpoon", "turret-harpoon", 3, 4),
]
FRAMES = ["rat", "puma", "halo", "bones"]
FRAME_CELLS = (8, 6)

MATERIAL_OLD, MATERIAL_NEW = "MadBeep", "BeepsGarage"
HEADER, MESH, SUBMESH, BONE, ANIMATION = 0x1000, 0x3000, 0x4000, 0x2000, 0x4000
GEOMETRY, DECLARATION, ELEMENT, BUFFER, BOUNDS, POSITION = 0x5000, 0x5100, 0x5110, 0x5200, 0x9000, 1


def renamed(material):
    if not material.startswith(MATERIAL_OLD):
        raise ValueError(f"material {material} is not one of Mad Beep's")
    return MATERIAL_NEW + material[len(MATERIAL_OLD):]


def body(data):
    """Where the chunks start: past the header's id and its version line."""
    if struct.unpack_from("<H", data)[0] != HEADER:
        raise ValueError("not an Ogre binary file")
    return data.index(b"\n", 2) + 1


def mesh(data):
    """The mesh with every submesh's material renamed and the two lengths around each name set right."""
    start = body(data)
    cid, length = struct.unpack_from("<HI", data, start)
    if cid != MESH or start + length != len(data):
        raise ValueError("unexpected mesh layout")
    out, used, at = bytearray(), [], start + 7
    while at < len(data):
        cid, length = struct.unpack_from("<HI", data, at)
        chunk = data[at + 6:at + length]
        if cid == SUBMESH:
            end = chunk.index(b"\n")
            used.append(chunk[:end].decode())
            chunk = renamed(used[-1]).encode() + chunk[end:]
        out += struct.pack("<HI", cid, 6 + len(chunk)) + chunk
        at += length
    return data[:start] + struct.pack("<HI", MESH, 7 + len(out)) + data[start + 6:start + 7] + bytes(out), used


def lifted(data):
    """The mesh raised till its lowest point is at its origin, as an item's has to be: one lies with its origin on the ground."""
    out = bytearray(data)
    top = body(data) + 7
    chunks = lambda at, end: iter_chunks(data, at, end)
    found = {cid: (at, length) for cid, at, length in chunks(top, len(data))}
    at, length = found[BOUNDS]
    low = struct.unpack_from("<3f", data, at)[1]
    high = list(struct.unpack_from("<7f", data, at))
    high[1] -= low
    high[4] -= low
    furthest = 0.0
    for cid, sub, size in chunks(top, len(data)):
        if cid != SUBMESH:
            continue
        # Its material's name, whether it shares vertices, its indices, then its own vertices.
        name_end = data.index(b"\n", sub) + 1
        _, count, wide = struct.unpack_from("<?I?", data, name_end)
        geometry = name_end + 6 + count * (4 if wide else 2)
        cid, glength = struct.unpack_from("<HI", data, geometry)
        if cid != GEOMETRY:
            raise ValueError("unexpected submesh layout")
        vertices = struct.unpack_from("<I", data, geometry + 6)[0]
        parts = {c: (a, n) for c, a, n in chunks(geometry + 10, geometry + glength)}
        places = [struct.unpack_from("<5H", data, a) for c, a, _ in chunks(parts[DECLARATION][0], sum(parts[DECLARATION])) if c == ELEMENT]
        source, _, _, offset, _ = next(p for p in places if p[2] == POSITION)
        for c, a, _ in chunks(geometry + 10, geometry + glength):
            if c != BUFFER or struct.unpack_from("<H", data, a)[0] != source:
                continue
            stride = struct.unpack_from("<H", data, a + 2)[0]
            for i in range(vertices):
                vertex = a + 4 + 6 + i * stride + offset
                x, y, z = struct.unpack_from("<3f", data, vertex)
                struct.pack_into("<3f", out, vertex, x, y - low, z)
                furthest = max(furthest, (x * x + (y - low) ** 2 + z * z) ** 0.5)
    high[6] = furthest
    struct.pack_into("<7f", out, at, *high)
    return bytes(out)


def iter_chunks(data, at, end):
    """(id, where its content starts, its content's length) of each chunk from `at` to `end`."""
    while at < end:
        cid, length = struct.unpack_from("<HI", data, at)
        yield cid, at + 6, length - 6
        at += length


def skeleton(data):
    """The skeleton with the clips our seats name, renamed; the others dropped. A bone's stored length leaves its name out."""
    at = body(data)
    out, kept = bytearray(data[:at]), []
    while at < len(data):
        cid, length = struct.unpack_from("<HI", data, at)
        if cid == BONE:
            length += data.index(b"\n", at + 6) - (at + 6) + 1
            out += data[at:at + length]
        elif cid == ANIMATION:
            end = data.index(b"\n", at + 6)
            clip = data[at + 6:end].decode().removeprefix("madbeep ")
            if clip in CLIPS:
                chunk = f"beepsgarage {clip}".encode() + data[end:at + length]
                out += struct.pack("<HI", cid, 6 + len(chunk)) + chunk
                kept.append(clip)
        else:
            out += data[at:at + length]
        at += length
    if sorted(kept) != sorted(CLIPS):
        raise ValueError(f"clips found: {kept}")
    return bytes(out)


def material_blocks(folder):
    """Every material of the checkout: its name to (its file, its text, from `material` to the closing brace)."""
    found = {}
    for file in sorted(folder.glob("*.material")):
        text = file.read_text(encoding="utf-8")
        for match in re.finditer(r"(?m)^material[ \t]+(\S+)", text):
            depth, at = 0, text.index("{", match.end())
            while True:
                depth += {"{": 1, "}": -1}.get(text[at], 0)
                at += 1
                if depth == 0:
                    break
            if text[match.end():text.index("{", match.end())].strip():
                raise ValueError(f"{match[1]} inherits another material; not handled")
            found[match[1]] = (file.name, text[match.start():at])
    return found


def cells(image, width, height):
    """`image` fitted, not stretched, into a part's cells on a transparent ground."""
    size = (width * 50, height * 50)
    image = image.convert("RGBA")
    scale = min(size[0] / image.width, size[1] / image.height)
    image = image.resize((max(1, round(image.width * scale)), max(1, round(image.height * scale))), Image.LANCZOS)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.paste(image, ((size[0] - image.width) // 2, (size[1] - image.height) // 2))
    return out


def main(checkout):
    mod = pathlib.Path(checkout) / "mod"
    # Only what is written below is replaced: other files live in these folders too (art/build.py's).
    for folder in ("meshes", "materials", "textures", "pictures", "icons"):
        (ASSETS / folder).mkdir(parents=True, exist_ok=True)

    used = set()
    for name in MESHES:
        out, materials = mesh((mod / "meshes" / f"madbeep_{name}.mesh").read_bytes())
        if name.endswith("_item"):
            out = lifted(out)
        (ASSETS / "meshes" / f"beepsgarage_{name}.mesh").write_bytes(out)
        used.update(materials)
    for name in SKELETONS:
        (ASSETS / "meshes" / f"beepsgarage_{name}.skeleton").write_bytes(skeleton((mod / "meshes" / f"madbeep_{name}.skeleton").read_bytes()))

    blocks = material_blocks(mod / "materials")
    files, textures = {}, set()
    for name in sorted(used):
        file, text = blocks[name]
        text = re.sub(r"^material[ \t]+\S+", "material " + renamed(name), text)
        for texture in re.findall(r"(?m)^\s*texture[ \t]+(\S+)", text):
            if (mod / "textures" / texture).is_file():
                if not texture.startswith("madbeep_"):
                    raise ValueError(f"{texture}: a texture of the mod without its prefix")
                textures.add(texture)
                text = text.replace(texture, "beepsgarage_" + texture.removeprefix("madbeep_"))
            elif texture.lower().startswith("madbeep"):
                raise ValueError(f"{texture}: named but not in the checkout")
        files.setdefault(file, []).append(text)
    for file, texts in files.items():
        (ASSETS / "materials" / file.replace("madbeep_", "beepsgarage_")).write_text("\n\n".join(texts) + "\n", encoding="utf-8")
    for texture in textures:
        shutil.copyfile(mod / "textures" / texture, ASSETS / "textures" / ("beepsgarage_" + texture.removeprefix("madbeep_")))

    for name in PICTURES:
        shutil.copyfile(mod / "pictures" / f"madbeep_{name}.png", ASSETS / "pictures" / f"beepsgarage_{name}.png")
    for ours, theirs, width, height in ICONS:
        cells(Image.open(mod / "icons" / f"madbeep-{theirs}.png"), width, height).save(ASSETS / "icons" / f"beepsgarage-{ours}.png")
    for frame in FRAMES:
        top = Image.open(mod / "pictures" / f"madbeep_{frame}_top.png").convert("RGBA")
        top = top.crop(top.getbbox()).rotate(90, expand=True)
        cells(top, *FRAME_CELLS).save(ASSETS / "icons" / f"beepsgarage-frame-{frame}.png")

    print(f"{len(MESHES)} meshes, {len(SKELETONS)} skeletons, {len(used)} materials in {len(files)} files, {len(textures)} textures, "
          f"{len(PICTURES)} pictures, {len(ICONS) + len(FRAMES)} icons")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])
