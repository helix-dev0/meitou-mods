#!/usr/bin/env python3
"""Builds Caravan Radio's assets from the banks installed on this PC: the sound bank, the track list and RE_Kenshi.json. Ids and lengths
only, never a recording. The same banks and gains give the same bytes. usage: radio_build.py [--out <folder>] [--gains <file>]"""
import argparse
import json
import struct
from pathlib import Path

from radio_bank import BIOMES as MUSIC, BIOME_MUSIC, PLAYLIST, SEGMENT, SWITCH, Bank, Writer, hash_id

ROOT = Path(__file__).resolve().parents[1]
STEAM = Path.home() / ".local/share/Steam/steamapps"
AUDIO = STEAM / "common/Kenshi/data/audio"
VSME_AUDIO = STEAM / "workshop/content/233860/3436247219/audio"
VSME_MOD = "Vanilla Style Music Expanded"
VSME_PAGE = "https://steamcommunity.com/sharedfiles/filedetails/?id=3436247219"

AMBIENCE = ["Ashlands", "Boneyard", "Canyons", "Coast", "Desert", "Forest", "Jungle", "Plains", "Swamplands", "Tarsands"]
GAME_BANKS = [*(f"{m}_Music_Bank" for m in MUSIC), "MT_Music_Bank", "Radio_Music_Bank"]
# The switches above each biome's three layers, shared by the four music banks.
LAYERS = {0x38CE2D16: "bed", 0x1E46D584: "middle", 0x3DD92503: "top"}
# VSME's songs by the container that plays them for a biome.
VSME_BIOMES = {0x34A3F0AA: "Dunes", 0x0ECB17D6: "Savannah", 0x02512536: "Swamplands", 0x126E8ED9: "Tarsands"}
# The regions (BIOME_GROUP records) to which the game gives no music, and the one that fits best.
REGIONS = {
    "Dunes": {"50248-rebirth.mod": "Arm of Okran", "55664-rebirth.mod": "Bast", "18002-gamedata.base": "Central", "42238-rebirth.mod": "Empire",
              "48744-rebirth.mod": "Purple Sands", "55667-rebirth.mod": "The Eye"},
    "Savannah": {"42256-rebirth.mod": "Berserker Country", "95536-rebirth.mod": "Cheaters Run", "55659-rebirth.mod": "Darkfinger",
                 "57287-rebirth.mod": "Greenbeach", "55674-rebirth.mod": "Gut", "48746-rebirth.mod": "Northern Coast", "18876-rebirth.mod": "Okran's Pride",
                 "43922-rebirth.mod": "Okran's Valley", "51334-rebirth.mod": "Shun", "95758-rebirth.mod": "Sniper Valley",
                 "63748-rebirth.mod": "Spine Canyon", "62170-rebirth.mod": "The Outlands"},
    "Swamplands": {"62172-rebirth.mod": "Forbidden Isle", "57725-rebirth.mod": "Greyshelf", "48748-rebirth.mod": "Hidden Forest",
                   "42252-rebirth.mod": "The Shrieking Forest"},
    "Tarsands": {"51326-rebirth.mod": "Arach", "42094-rebirth.mod": "Dreg", "51363-rebirth.mod": "The Crater"},
}
TIMES = {hash_id("Day"): "day", hash_id("night"): "night", 0: "any"}


def segments(bank, node, time="any"):
    """(segment, time of day) for everything a music node can play."""
    kind = bank.objects[node][0]
    if kind == PLAYLIST:
        for segment in bank.playlist_segments(node):
            yield segment, time
    elif kind == SWITCH:
        group, cases = bank.switch(node)
        if group != hash_id("Time_in_Game"):
            raise ValueError(f"switch {node:08X} is not on the time of day")
        for state, child in cases:
            yield from segments(bank, child, TIMES[state])
    else:
        raise ValueError(f"{node:08X} is type {kind}, not a music switch or playlist")


def recording(bank, segment):
    """A segment's one track as (source, source id, length in ms); None for a silence."""
    tracks = bank.music_node(segment, SEGMENT)[1]
    if len(tracks) > 1:
        raise ValueError(f"segment {segment:08X} has {len(tracks)} tracks")
    return bank.track(tracks[0]) if tracks else None


def layer_of(bank, node):
    while node not in LAYERS:
        node = bank.parent(node)
    return LAYERS[node]


def biome_pieces(bank, biome):
    """The audible segments of a biome's three layers: {segment: (layer, time, length in ms)}."""
    times, layers = {}, {}
    for target in bank.play_targets(hash_id(f"Music_{biome}_Play")):
        for segment, time in segments(bank, target):
            times.setdefault(segment, set()).add(time)
            layers.setdefault(segment, set()).add(layer_of(bank, target))
    pieces = {}
    for segment in times:
        track = recording(bank, segment)
        if track is None:
            continue
        if len(layers[segment]) != 1:
            raise ValueError(f"segment {segment:08X} is in {len(layers[segment])} layers")
        time = next(iter(times[segment])) if len(times[segment]) == 1 else "any"
        pieces[segment] = (next(iter(layers[segment])), time, track[2])
    return pieces


def kenshi_songs(banks):
    """The main theme and the radio's songs (not its jingles): [(id, event, title, bank's volume in dB, source, source id, ms)]."""
    def playlist_songs(bank, event):
        for target in bank.play_targets(hash_id(event)):
            if target not in bank.objects or bank.objects[target][0] != PLAYLIST:
                continue
            for segment in bank.playlist_segments(target):
                track = recording(bank, segment)
                if track and track[2] >= 60_000:
                    yield (bank.volume(segment) + bank.volume(target), *track)

    theme, = playlist_songs(banks["MT_Music_Bank"], "Boot_Up_Game")
    radio = list(playlist_songs(banks["Radio_Music_Bank"], "Radio_On"))
    if len(radio) != 4:
        raise ValueError(f"expected 4 radio songs, found {len(radio)}")
    return [("kenshi-main-theme", "Caravan_Radio_Main_Theme", "Main Theme", *theme),
            *((f"kenshi-radio-{n}", f"Caravan_Radio_Radio_{n}", f"Radio song {n}", *song) for n, song in enumerate(radio, 1))]


def vsme_songs(bank):
    """VSME's songs by recording id, which keeps their numbers stable."""
    songs = []
    for n, (oid, source, source_id) in enumerate(sorted(bank.sounds(), key=lambda s: s[2]), 1):
        songs.append((f"vsme-{source_id:08X}", f"Caravan_Radio_Expanded_{source_id:08X}", f"Expanded song {n}",
                      bank.volume(oid) + bank.volume(bank.parent(oid)), source, source_id, bank.recording_ms(source_id), VSME_BIOMES[bank.parent(oid)]))
    return songs


def check_ids(writer, overrides, banks):
    """An id of ours that a game or VSME object already has would replace it."""
    ours = set(writer.objects) - {hash_id(name) for name in overrides}
    copied = {oid for bank in banks for oid, o in bank.objects.items() if writer.objects.get(oid) == o}
    for bank in banks:
        clash = (ours - copied) & bank.objects.keys()
        if clash:
            raise SystemExit(f"{bank.path} already has {', '.join(f'{c:08X}' for c in clash)}")


def listing(songs, mixes):
    """caravan-radio.json, one track per line."""
    def array(items):
        return ",\n".join("    " + json.dumps(item) for item in items)
    return f'{{\n  "songs": [\n{array(songs)}\n  ],\n  "mixes": [\n{array(mixes)}\n  ]\n}}\n'


def regions_mod():
    """CaravanRadio.mod: the `music` field of REGIONS (format: ref/meitou docs/formats/fcs-mod.md)."""
    def text(s):
        return struct.pack("<i", len(s.encode())) + s.encode()
    records = b""
    changes = [(oid, name, MUSIC.index(biome)) for biome, regions in REGIONS.items() for oid, name in regions.items()]
    for oid, name, music in changes:
        record = struct.pack("<ii", 95, 0) + text(name) + text(oid) + struct.pack("<I", 1) + bytes(8) + struct.pack("<i", 1) + text("music") + struct.pack("<i", music) + bytes(24)
        records += struct.pack("<I", len(record)) + record
    about = text("helix") + text("One radio for everyone on the server: Kenshi's biome music and whole songs, in sync.") + text("") + text("")
    return struct.pack("<ii", 16, 1) + about + struct.pack("<ii", 0, len(changes)) + records


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--out", type=Path, default=ROOT / "mods/caravan-radio/assets")
    args.add_argument("--gains", type=Path, default=ROOT / "tools/radio_gains.json", help="each song's volume in dB, by id")
    args = args.parse_args()
    gains = json.loads(args.gains.read_text()) if args.gains.exists() else {}

    banks = {b: Bank(AUDIO / f"{b}.bnk") for b in [*GAME_BANKS, *(f"SFX_Amb_{a}" for a in AMBIENCE)]}
    vsme = Bank(VSME_AUDIO / "Dunes_Music_Bank.bnk")
    w = Writer("Caravan_Radio")
    this = hash_id(w.name)

    for biome in MUSIC:
        w.event(f"Music_{biome}_Play", [])
    for biome in AMBIENCE:
        for time in ("Day", "Night"):
            w.copy_event(banks[f"SFX_Amb_{biome}"], f"Enter_{biome}_{time}")

    mixes = []
    for biome in MUSIC:
        bank = banks[f"{biome}_Music_Bank"]
        pieces = biome_pieces(bank, biome)
        for segment, (layer, time, ms) in sorted(pieces.items(), key=lambda p: (list(LAYERS.values()).index(p[1][0]), p[1][1], p[0])):
            event = f"Caravan_Radio_{biome}_{layer.title()}_{segment:08X}"
            w.event(event, [w.play(event, segment, hash_id(f"{biome}_Music_Bank"))])
            w.biome_event(event, biome, segment, this)
            mixes.append({"biome": biome, "layer": layer, "time": time, "event": event, "seconds": round(ms / 1000, 3)})
        print(f"{biome}: {len(pieces)} pieces")

    root = w.own_id("root")
    songs, nodes = [], []
    missing = []
    kenshi = [(song, {"author": "Kenshi soundtrack", "licence": "", "source": "", "biomes": MUSIC}) for song in kenshi_songs(banks)]
    expanded = [(song, {"author": VSME_MOD, "licence": "", "source": VSME_PAGE, "needs": VSME_MOD, "biomes": [biome]}) for *song, biome in vsme_songs(vsme)]
    for (song_id, event, title, original, source, source_id, ms), about in kenshi + expanded:
        if song_id not in gains:
            missing.append(song_id)
        node = w.song(event, root, source, source_id, ms, gains.get(song_id, original))
        nodes.append(node)
        w.event(event, [w.play(event, node, this)])
        for biome in about["biomes"]:
            w.biome_event(event, biome, node, this)
        songs.append({"id": song_id, "title": title, **about, "event": event, "seconds": round(ms / 1000, 3)})
    w.mixer("root", nodes)
    print(f"songs: {len(kenshi)} of Kenshi's, {len(expanded)} of VSME's")
    if missing:
        print(f"no gain in {args.gains.name} for {len(missing)} songs: they play at their own mod's volume")

    stops = [w.stop("stop/songs", root, 2000), w.stop("stop/pieces", BIOME_MUSIC, 2000)]
    w.event("Caravan_Radio_Stop", stops)
    mt = banks["MT_Music_Bank"]
    boot = mt.event_actions(hash_id("Boot_Up_Game"))
    w.event("Boot_Up_Game", [*stops, *boot])
    for action in boot:
        w.add(action, 3, mt.body(action, 3))

    installed = [Bank(path) for path in sorted([*AUDIO.glob("*.bnk"), *VSME_AUDIO.glob("*.bnk")])]
    check_ids(w, ["Boot_Up_Game", *(f"Music_{b}_Play" for b in MUSIC)], installed)

    (args.out / "audio").mkdir(parents=True, exist_ok=True)
    w.write(args.out / "audio/caravan_radio.bnk")
    (args.out / "caravan-radio.json").write_text(listing(songs, mixes))
    banks_listed = ['$(modroot "CaravanRadio")/audio/caravan_radio.bnk', *(f"{b}.bnk" for b in GAME_BANKS)]
    (args.out / "RE_Kenshi.json").write_text(json.dumps({"SoundBanks": banks_listed}, indent=2) + "\n")
    (args.out.parent / "CaravanRadio.mod").write_bytes(regions_mod())
    print(f"caravan_radio.bnk: {len(w.objects)} objects, {(args.out / 'audio/caravan_radio.bnk').stat().st_size} bytes; "
          f"{len(mixes)} mix pieces, {len(songs)} songs")


if __name__ == "__main__":
    main()
