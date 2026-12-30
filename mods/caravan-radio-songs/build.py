#!/usr/bin/env python3
"""Builds the track pack for Caravan Radio from songs.json: downloads each original once, re-encodes it (Ogg Vorbis, 44.1 kHz stereo), evens out the
volume, packs it with tools/radio-bank, writes the credits. The recordings are not in this repository.
usage: python3 -B build.py [--originals <folder>]      result: dist/CaravanRadioSongs/ and dist/CaravanRadioSongs-<version>.zip"""
import argparse, json, re, shutil, struct, subprocess, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent; NAME, VERSION = "CaravanRadioSongs", "0.2.0"
LEVEL = -30.9       # LUFS at which a stereo song is as loud as Kenshi's own and the biome mixes on the radio (tools/radio_gains.json)
BIOMES = {"Dunes": "Desert", "Savannah": "Plains and bones", "Swamplands": "Swamp", "Tarsands": "Ash and fog"}
LICENCES = {"CC BY 3.0": "https://creativecommons.org/licenses/by/3.0/", "CC BY 4.0": "https://creativecommons.org/licenses/by/4.0/", "CC0": "https://creativecommons.org/publicdomain/zero/1.0/"}

args = argparse.ArgumentParser(); args.add_argument("--originals", type=Path, default=Path.home() / ".cache/caravan-radio-originals")
originals = args.parse_args().originals; originals.mkdir(parents=True, exist_ok=True)
songs = json.loads((HERE / "songs.json").read_text())

def run(*command): return subprocess.run([str(c) for c in command], check=True, capture_output=True, text=True)
def prepare(song, folder):
    original = originals / song["original"]
    if not original.exists(): run("curl", "-sSfL", "-m", "300", "-o", original, song["download"])
    ogg = folder / f"{song['id']}.ogg"
    # An original that starts or ends abruptly fades; a short loop plays more than once.
    fade = [f"afade=t=in:d={song['fade_in']}"] if "fade_in" in song else []
    if "fade_out" in song: fade += ["areverse", f"afade=t=in:d={song['fade_out']}", "areverse"]
    run("ffmpeg", "-v", "error", "-y", "-stream_loop", song.get("times", 1) - 1, "-i", original, "-map", "0:a:0", "-map_metadata", "-1", "-af", ",".join([*fade, "volume=-2dB"]), "-ar", 44100, "-ac", 2,
        "-c:a", "libvorbis", "-q:a", 5, ogg)
    loudness = float(re.findall(r"I:\s+(-?[\d.]+) LUFS", run("ffmpeg", "-hide_banner", "-nostats", "-i", ogg, "-af", "ebur128", "-f", "null", "-").stderr)[-1])
    return {**{k: song[k] for k in ("id", "title", "author", "licence", "source", "biomes")}, "file": ogg.name, "volume": round(LEVEL - loudness, 1)}

out = HERE / "dist" / NAME
shutil.rmtree(out, ignore_errors=True); out.mkdir(parents=True)
with tempfile.TemporaryDirectory(dir=HERE / "dist") as temp:
    folder = Path(temp)
    with ThreadPoolExecutor(4) as pool: listed = list(pool.map(lambda s: prepare(s, folder), songs))
    (folder / "caravan-radio.json").write_text(json.dumps({"songs": listed}, ensure_ascii=False))
    print(run(HERE.parent.parent / "tools/radio-bank", folder, "--name", NAME, "--out", out).stdout)
for song in listed: print(f"{song['volume']:6} dB  {song['title']}")

author, text = b"helix", "Songs for Caravan Radio, free to share. Needs Caravan Radio.".encode()
(out / f"{NAME}.mod").write_bytes(struct.pack("<iii", 16, 1, len(author)) + author + struct.pack("<i", len(text)) + text + bytes(16))
credits = "\n\n".join(f"### {place}\n\n" + "\n".join(f"- \"{s['title']}\" by {s['author']}, [{s['licence']}]({LICENCES[s['licence']]}), <{s['source']}>"
                                                    for s in songs if s["biomes"] == [biome]) for biome, place in BIOMES.items())
assert credits.count("\n- ") == len(songs)
(out / "README.md").write_text((HERE / "README.in.md").read_text().replace("{credits}", credits))
archive = HERE / "dist" / f"{NAME}-{VERSION}.zip"; archive.unlink(missing_ok=True)
run("python3", "-I", "-c", "import sys, zipfile, pathlib\nz = zipfile.ZipFile(sys.argv[1], 'w')\nr = pathlib.Path(sys.argv[2])\nfor f in sorted(r.rglob('*')): z.write(f, f.relative_to(r.parent))", archive, out)
print(f"built {out} ({sum(f.stat().st_size for f in out.rglob('*') if f.is_file()) / 1e6:.0f} MB)")
