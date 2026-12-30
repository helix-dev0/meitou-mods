#!/usr/bin/env python3
"""Packs the recordings into voices.pak (read by src/VoicePack.cs): voice_pack.py <takes.jsonl> <takes folder> <dialogue scripts folder> <kenshi folder> <out>
Trims silence, evens out loudness, encodes Opus (mono 48 kHz, 32 kbit/s) with ffmpeg. Needs numpy and soundfile. Clips not recorded yet are left out."""
import collections, concurrent.futures, json, os, re, struct, subprocess, sys
import numpy as np, soundfile as sf
takes, folder, scripts, kenshi, out = sys.argv[1:6]
sys.argv = [sys.argv[0], scripts, kenshi]; sys.path.insert(0, scripts)
from enemies import m  # the game's merged data
RATE = 48000
SWAPS = {r["name"].strip("/ "): r for r in m.values() if r["t"] == 84}
TOKEN = re.compile(r"/([A-Za-z0-9_ ]+)/")
seen = {}
def options(t):
    """Every text the game can put for a swap word, whatever its conditions."""
    return sorted({v.strip() for l in SWAPS[t]["r"].values() for s, *_ in l if s in m for k, v in m[s]["v"].items() if re.fullmatch(r"text\d+", k) and v.strip()})
def pattern(text, depth=0):
    parts, at = [], 0
    for x in TOKEN.finditer(text):
        parts.append(re.escape(text[at:x.start()].lower())); at = x.end(); t = x[1]
        if t not in SWAPS or depth > 5: parts.append(".{1,40}"); continue
        if t not in seen: seen[t] = "(?:" + "|".join(sorted({pattern(o, depth + 1) for o in options(t)}, key=len, reverse=True)) + ")"
        parts.append(seen[t])
    return "".join(parts) + re.escape(text[at:].lower())
def sound(path):
    d, sr = sf.read(path, dtype="float32"); d = d if d.ndim == 1 else d.mean(1)
    n = sr // 100; e = np.sqrt([(d[i:i + n] ** 2).mean() for i in range(0, max(1, len(d) - n), n)]); loud = np.flatnonzero(e > e.max() * 0.03)
    d = d[max(0, loud[0] - 1) * n:(loud[-1] + 6) * n]                       # 10 ms before, 50 ms after
    f = np.sort(e)[len(e) // 2:]; d = d * (0.14 / max(1e-4, np.sqrt((f ** 2).mean())))   # about -17 dBFS while speaking
    d = np.where(abs(d) > .6, np.sign(d) * (.6 + .35 * np.tanh((abs(d) - .6) / .35)), d); d[-n * 3:] *= np.linspace(1, 0, len(d[-n * 3:]))
    r = subprocess.run(["ffmpeg", "-v", "error", "-f", "f32le", "-ar", str(sr), "-ac", "1", "-i", "-", "-ar", str(RATE), "-c:a", "libopus", "-b:a", "32k", "-application", "voip", "-f", "ogg", "-"], input=d.astype("<f4").tobytes(), capture_output=True, check=True).stdout
    packets, part, o = [], b"", 0
    while o < len(r):
        k = r[o + 26]; lace = r[o + 27:o + 27 + k]; o += 27 + k
        for s in lace:
            part += r[o:o + s]; o += s
            if s < 255: packets.append(part); part = b""
    return b"".join(struct.pack("<H", len(p)) + p for p in packets[2:]), int(len(d) * RATE / sr)
rows = [json.loads(l) for l in open(takes)]; rows = [r for r in rows if os.path.exists(f"{folder}/{r['id']}.wav")]
with concurrent.futures.ThreadPoolExecutor(6) as pool: made = list(pool.map(lambda r: sound(f"{folder}/{r['id']}.wav"), rows))
lines, blob, at = collections.defaultdict(lambda: collections.defaultdict(list)), [], 0
for r, (b, n) in zip(rows, made): lines[r["line"]][r["voice"]].append([r["text"], at, len(b), n]); blob.append(b); at += len(b)
index = []
for t, c in lines.items():
    x = {"text": t, "clips": c}
    if TOKEN.search(t): x["pattern"] = "^" + pattern(re.sub(r"\s+", " ", t).strip()) + "$"
    index.append(x)
index.sort(key=lambda x: -len(TOKEN.sub("", x["text"])))                   # the most specific line first
j = json.dumps(index, ensure_ascii=False).encode()
with open(out, "wb") as f: f.write(b"LMV1" + struct.pack("<i", len(j)) + j); [f.write(b) for b in blob]
print(len(rows), "clips,", len(index), "lines,", round(sum(n for _, n in made) / RATE / 60, 1), "minutes,", round(os.path.getsize(out) / 1e6, 1), "MB, index", round(len(j) / 1e6, 2), "MB")
