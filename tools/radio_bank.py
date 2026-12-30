"""Reads and writes Wwise sound banks (version 112) for Caravan Radio. Layouts: ref/meitou docs/formats/wwise-bnk.md and
src/Meitou.Data/Audio/WwiseHierarchyReader.cs (v0.53.0). Writes objects and ids only, never a game's or another mod's audio."""
import mmap
import struct

EVENT, ACTION, ACTOR_MIXER, SEGMENT, TRACK = 4, 3, 7, 10, 11
SOUND, SWITCH, PLAYLIST = 2, 12, 13
SWITCH_CONTAINER = 6
BIOMES = ["Dunes", "Savannah", "Swamplands", "Tarsands"]    # the values the game gives its switch "Biomes", by the region under the camera
MUSIC_BUS = 0xBA70EAC8      # Init.bnk; the Music volume slider drives it
BIOME_MUSIC = 0x00DBE1E6    # the ancestor of every biome piece
STOP_ANYWHERE, PLAY = 0x0102, 0x0403
ENTRY_CUE, EXIT_CUE = 0x0298DF12, 0x5BBBD648


def hash_id(name):
    """The Wwise id of a name (FNV-1 over the lowercased ASCII)."""
    h = 2166136261
    for c in name.lower().encode("ascii"):
        h = (h * 16777619 & 0xFFFFFFFF) ^ c
    return h


class Bank:
    """A bank's objects as raw bytes: `objects[id] = (type, body after the id)`, plus the ids of its recordings."""

    def __init__(self, path):
        self.path, self.objects, self.media = str(path), {}, set()
        self.index, data_at = {}, 0     # recording id: (offset, size) in the file
        with open(path, "rb") as f:
            data = mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ)
        p = 0
        while p + 8 <= len(data):
            tag, size = data[p:p + 4], struct.unpack_from("<I", data, p + 4)[0]
            body = p + 8
            if tag == b"BKHD":
                self.version = struct.unpack_from("<I", data, body)[0]
            elif tag == b"DIDX":
                self.index = {m[0]: m[1:] for m in struct.iter_unpack("<III", data[body:body + size])}
                self.media = set(self.index)
            elif tag == b"DATA":
                data_at = body
            elif tag == b"HIRC":
                q = body + 4
                for _ in range(struct.unpack_from("<I", data, body)[0]):
                    kind, length, oid = struct.unpack_from("<BII", data, q)
                    self.objects.setdefault(oid, (kind, data[q + 9:q + 5 + length]))
                    q += 5 + length
            p = body + size
        self.index = {oid: (data_at + offset, size) for oid, (offset, size) in self.index.items()}

    def body(self, oid, kind):
        found, body = self.objects[oid]
        if found != kind:
            raise ValueError(f"{oid:08X} is type {found}, not {kind}")
        return body

    def event_actions(self, oid):
        body = self.body(oid, EVENT)
        return struct.unpack_from(f"<{struct.unpack_from('<I', body)[0]}I", body, 4)

    def track(self, oid):
        """A one-clip track: (its source as stored, source id, clip length in ms)."""
        body = self.body(oid, TRACK)
        if struct.unpack_from("<I", body, 1)[0] != 1 or struct.unpack_from("<I", body, 27)[0] != 1:
            raise ValueError(f"track {oid:08X} does not have one source and one clip")
        source = body[5:27]
        _, clip_source, at, begin, end, length = struct.unpack_from("<IIdddd", body, 31)
        source_id = struct.unpack_from("<I", source, 5)[0]
        if clip_source != source_id or max(abs(at), abs(begin), abs(end)) > 0.5:
            raise ValueError(f"track {oid:08X} is trimmed or shifted")
        return source, source_id, length

    def play_targets(self, event):
        """What an event's Play actions start."""
        bodies = (self.body(a, ACTION) for a in self.event_actions(event))
        return [struct.unpack_from("<I", b, 2)[0] for b in bodies if struct.unpack_from("<H", b)[0] == PLAY]

    def parent(self, oid):
        kind, body = self.objects[oid]
        if kind == SOUND:
            return node_read(body, 22)[0]
        if kind == TRACK:
            raise ValueError("a track's node base is not at a fixed place")
        return node_read(body, 1 if kind in (SEGMENT, SWITCH, PLAYLIST) else 0)[0]

    def volume(self, oid):
        """The node's own volume in dB (a sound, container or music node)."""
        kind, body = self.objects[oid]
        return node_read(body, 22 if kind == SOUND else 1 if kind in (SEGMENT, SWITCH, PLAYLIST) else 0)[1]

    def music_node(self, oid, kind):
        """A segment, switch or playlist: (body, its children, the offset of what its type adds)."""
        body = self.body(oid, kind)
        p = node_read(body, 1)[2]
        count = struct.unpack_from("<I", body, p)[0]
        children = struct.unpack_from(f"<{count}I", body, p + 4)
        return body, children, p + 4 + 4 * count + 23 + 4      # the grid, then no stingers

    def switch(self, oid):
        """A one-level music switch: (its state group, [(state, music node)])."""
        body, _, p = self.music_node(oid, SWITCH)
        p = transitions_end(body, p)
        _, depth, group = struct.unpack_from("<BII", body, p)
        if depth != 1:
            raise ValueError(f"switch {oid:08X} has {depth} levels")
        size = struct.unpack_from("<I", body, p + 10)[0]
        nodes = list(struct.iter_unpack("<IIHH", body[p + 15:p + 15 + size]))
        first, count = nodes[0][1] & 0xFFFF, nodes[0][1] >> 16
        return group, [(key, node) for key, node, _, _ in nodes[first:first + count]]

    def playlist_segments(self, oid):
        """Every segment a music playlist can play, in the bank's order."""
        body, _, p = self.music_node(oid, PLAYLIST)
        p = transitions_end(body, p)
        count = struct.unpack_from("<I", body, p)[0]
        items = (struct.unpack_from("<I", body, p + 4 + 30 * i)[0] for i in range(count))
        return [segment for segment in items if segment]

    def sounds(self):
        """The sounds with a recording: [(id, source as stored, source id)]."""
        return [(oid, body[:22], struct.unpack_from("<I", body, 5)[0]) for oid, (kind, body) in self.objects.items() if kind == SOUND]

    def recording_ms(self, source_id):
        """A PCM recording's length from its RIFF header."""
        start, size = self.index[source_id]
        with open(self.path, "rb") as f:
            data = mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ)
        p, rate = start + 12, 0
        while p + 8 <= start + size:
            tag, length = data[p:p + 4], struct.unpack_from("<I", data, p + 4)[0]
            if tag == b"fmt ":
                if struct.unpack_from("<H", data, p + 8)[0] not in (1, 0xFFFE):
                    raise ValueError(f"recording {source_id:08X} is not PCM")
                rate = struct.unpack_from("<I", data, p + 16)[0]
            elif tag == b"data":
                return length * 1000 / rate
            p += 8 + length + (length & 1)
        raise ValueError(f"recording {source_id:08X} has no data chunk")


def node_read(body, p):
    """The node base at `p`: (parent id, volume in dB, the offset after it)."""
    def u(fmt, at):
        return struct.unpack_from(fmt, body, at)[0]

    effects = body[p + 1]
    p += 2 + (1 + 7 * effects if effects else 0)
    parent = u("<I", p + 5)
    p += 10
    count = body[p]
    ids, values = body[p + 1:p + 1 + count], p + 1 + count
    volume = u("<f", values + 4 * ids.index(0)) if 0 in ids else 0.0
    p = values + 4 * count
    p += 1 + 9 * body[p]
    positioning = body[p]
    p += 1
    if positioning & 1 and positioning & 8:
        p += 5
        if positioning >> 5 & 3 == 3:
            p += 5
            p += 4 + 16 * u("<I", p)
            p += 4 + 20 * u("<I", p)
    p += 1 + (16 if body[p] & 8 else 0) + 6
    groups = u("<I", p)
    p += 4
    for _ in range(groups):
        p += 7 + 8 * u("<H", p + 5)
    curves = u("<H", p)
    p += 2
    for _ in range(curves):
        p += 14 + 12 * u("<H", p + 12)
    return parent, volume, p


def transitions_end(body, p):
    """The offset after a music switch's or playlist's transition rules."""
    count = struct.unpack_from("<I", body, p)[0]
    p += 4
    for _ in range(count):
        for _ in range(2):      # source ids, then destination ids
            p += 4 + 4 * struct.unpack_from("<I", body, p)[0]
        p += 21 + 24
        if body[p]:
            raise ValueError("a transition segment")
        p += 1
    return p


def props(values):
    ids = sorted(values)
    return bytes([len(ids), *ids]) + b"".join(values[i] for i in ids) + b"\0"


def node_base(bus=0, parent=0, volume=0.0, flat=False):
    """`flat` places the node in 2D whatever its parent does."""
    return (b"\0\0\0" + struct.pack("<IIB", bus, parent, 50) + props({0: struct.pack("<f", volume)} if volume else {})
            + bytes([0xC3 if flat else 0xC0]) + b"\0" + b"\0\0" + struct.pack("<HBB", 0, 0, 0) + struct.pack("<IH", 0, 0))


class Writer:
    """Collects objects and writes them as a bank; without recordings unless `embed` gives it some."""

    def __init__(self, name):
        self.name, self.objects, self.media = name, {}, {}

    def add(self, oid, kind, body):
        old = self.objects.setdefault(oid, (kind, body))
        if old != (kind, body):
            raise ValueError(f"two different objects with id {oid:08X}")
        return oid

    def own_id(self, what):
        return hash_id(f"{self.name}/{what}")

    def event(self, name, actions):
        return self.add(hash_id(name), EVENT, struct.pack(f"<I{len(actions)}I", len(actions), *actions))

    def play(self, what, target, bank_id, fade_ms=0):
        fade = props({0x0F: struct.pack("<i", fade_ms)} if fade_ms else {})
        return self.add(self.own_id(f"action/{what}"), ACTION, struct.pack("<HIB", PLAY, target, 0) + fade + struct.pack("<BI", 4, bank_id))

    def stop(self, what, target, fade_ms):
        return self.add(self.own_id(f"action/{what}"), ACTION, struct.pack("<HIB", STOP_ANYWHERE, target, 0)
                        + props({0x0F: struct.pack("<i", fade_ms)}) + struct.pack("<BI", 4, 0))

    def biome_event(self, name, biome, target, bank_id):
        """`<name>__<biome>` plays the target only for a player who looks at that biome when it is posted; it goes on when the biome changes."""
        event, state = f"{name}__{biome}", struct.pack("<II", hash_id(biome), 1) + struct.pack("<I", target)
        gate = self.add(self.own_id(f"gate/{event}"), SWITCH_CONTAINER, node_base() + struct.pack("<BIIB", 1, hash_id("Biomes"), 0, 0)
                        + struct.pack("<II", 1, target) + struct.pack("<I", 1) + state + struct.pack("<I", 0))
        return self.event(event, [self.play(event, gate, bank_id)])

    def copy_event(self, bank, name):
        """The game's own version of an event, with its actions."""
        oid = hash_id(name)
        self.add(oid, EVENT, bank.body(oid, EVENT))
        for action in bank.event_actions(oid):
            self.add(action, ACTION, bank.body(action, ACTION))

    def mixer(self, what, children):
        return self.add(self.own_id(what), ACTOR_MIXER, node_base(MUSIC_BUS, flat=True) + struct.pack(f"<I{len(children)}I", len(children), *children))

    def song(self, what, parent, source, source_id, length_ms, volume=0.0):
        """A segment of one track that plays a recording another bank holds."""
        segment, track = self.own_id(f"segment/{what}"), self.own_id(f"track/{what}")
        self.add(track, TRACK, b"\0" + struct.pack("<I", 1) + source + struct.pack("<I", 1)
                 + struct.pack("<IIdddd", 0, source_id, 0, 0, 0, length_ms) + struct.pack("<II", 1, 0) + node_base(parent=segment) + struct.pack("<Bi", 0, 0))
        cues = b"".join(struct.pack("<IdI", cue, at, 0) for cue, at in ((ENTRY_CUE, 0), (EXIT_CUE, length_ms)))
        return self.add(segment, SEGMENT, b"\0" + node_base(parent=parent, volume=volume) + struct.pack("<II", 1, track)
                        + struct.pack("<ddfBBB", 1000, 0, 120, 4, 4, 0) + struct.pack("<I", 0) + struct.pack("<d", length_ms) + struct.pack("<I", 2) + cues)

    def _media_start(self, count):
        """(zero bytes to add to BKHD, where DATA's body starts in the file): recordings lie on 16 bytes in the file, as in the game's banks."""
        end = 8 + 20 + 8 + 12 * count + 8
        return -end % 16, end + -end % 16

    def embed(self, recordings):
        """Puts recordings in the bank: {name: (plugin id, WEM bytes)} to {name: (source as stored, source id)} for `song`. Call once, with all."""
        sources, at = {}, self._media_start(len(recordings))[1]
        for what, (plugin, wem) in recordings.items():
            oid = self.own_id(f"media/{what}")
            if self.media.setdefault(oid, wem) is not wem:
                raise ValueError(f"two recordings with id {oid:08X}")
            sources[what] = struct.pack("<IBIIIIB", plugin, 0, oid, hash_id(self.name), at, len(wem), 0), oid
            at += len(wem) + -len(wem) % 16
            if at >= 1 << 31:
                raise ValueError("more than 2 GB of recordings in one bank")
        return sources

    def write(self, path):
        def section(tag, body):
            return tag + struct.pack("<I", len(body)) + body

        hirc = struct.pack("<I", len(self.objects)) + b"".join(
            struct.pack("<BII", kind, 4 + len(body), oid) + body for oid, (kind, body) in self.objects.items())
        bank_id, name = hash_id(self.name), self.name.encode("ascii")
        with open(path, "wb") as f:
            pad = self._media_start(len(self.media))[0] if self.media else 0
            f.write(section(b"BKHD", struct.pack("<IIIII", 112, bank_id, 0, 0, 0) + b"\0" * pad))
            if self.media:
                index, blob = b"", bytearray()
                for oid, wem in self.media.items():
                    index += struct.pack("<III", oid, len(blob), len(wem))
                    blob += wem + b"\0" * (-len(wem) % 16)
                f.write(section(b"DIDX", index) + section(b"DATA", blob))
            f.write(section(b"HIRC", hirc)
                    + section(b"STID", struct.pack("<III", 1, 1, bank_id) + bytes([len(name)]) + name))
