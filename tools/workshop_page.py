#!/usr/bin/env python3
"""The Workshop pages and change notes.
  tools/workshop_page.py check                     every page and change list: length, tags closed, no character that breaks SteamCMD's file
  tools/workshop_page.py vdf <mod> <out.vdf>       a page-only update (title, description, picture, visibility): it has no contentfolder, so the mod's files stay as they are
  tools/workshop_page.py upload <mod> <out.vdf>    a release: the files in dist/ with the change note, the page left alone (tools/workshop-upload.sh runs it)
  tools/workshop_page.py release <mod> <out.vdf>   files, change note and page in one update, for a version that changes the page too (a new name)
  tools/workshop_page.py note <mod> [version]      prints the change note as Steam gets it
Source: mods/<mod>/workshop/page.bbcode, first line the title, the rest the description; preview.jpg; id and visibility from item.vdf; changes.md, newest version first:
  ## 1.2.0 (2027-01-31)
  One plain line for players, where the version needs one.
  - New: what they can do now. / - Changed: what works differently. / - Fixed: what no longer goes wrong.
Each point says one thing a player notices. Steam's change notes, the GitHub release page and the website are all made from that file.
Valve: only the keys in the file are updated (partner.steamgames.com/doc/features/workshop/implementation, "SteamCmd Integration")."""
import json, pathlib, re, sys
root = pathlib.Path(__file__).resolve().parent.parent / "mods"

def load(mod):
    d = root / mod / "workshop"; title, _, text = (d / "page.bbcode").read_text().partition("\n"); vdf = (d / "item.vdf").read_text()
    get = lambda k: re.search(rf'"{k}"\s*"([^"]*)"', vdf)[1]
    return title.strip(), text.strip(), get("publishedfileid"), get("visibility"), d / "preview.jpg"

def manifest(mod):
    f = root / mod / "meitou.json"
    return json.loads(re.sub(r",(\s*[}\]])", r"\1", re.sub(r"(?m)^\s*//.*$", "", re.sub(r"(?s)/\*.*?\*/", "", f.read_text())))) if f.exists() else {}

def changes(mod, text=None):
    """[(version, date, the plain line or "", [(kind, what)])], newest first."""
    f = root / mod / "workshop/changes.md"; out = []
    for part in re.split(r"(?m)^## ", text if text is not None else f.read_text() if f.exists() else "")[1:]:
        head, *lines = part.strip().splitlines(); m = re.fullmatch(r"(\d+\.\d+\.\d+) \((\d{4}-\d\d-\d\d)\)", head)
        if not m: raise ValueError(f"{mod}: changes.md: '## {head}' is not '## 1.2.0 (2027-01-31)'")
        points = [re.fullmatch(r"- (New|Changed|Fixed): (.+)", l) for l in lines if l.startswith("-")]
        if None in points: raise ValueError(f"{mod} {m[1]}: every point starts with '- New: ', '- Changed: ' or '- Fixed: '")
        out.append((m[1], m[2], " ".join(l for l in lines if l and not l.startswith("-")), [(p[1], p[2][0].upper() + p[2][1:]) for p in points]))
    return out

def needs(mod, version):
    """The last line of a note: which Meitou, and who has to have it."""
    m = manifest(mod); low = re.search(r">=\s*(\d+\.\d+\.\d+)", m.get("gameVersion", "")) if m.get("version") == version else None
    who = "Only the server needs it." if mod == "latchkey" else "The server and every player need the same version."
    return f"For Meitou {low[1]} or newer. {who}" if low else who

def note(mod, version=None):
    """A version's change note in Steam's markup."""
    for v, date, line, points in changes(mod):
        if version in (None, v): break
    else: raise ValueError(f"{mod}: changes.md has no version {version}")
    order = ("New", "Changed", "Fixed"); out = [f"[h2]Version {v}[/h2]"] + [line] * bool(line)
    for kind in order:
        if mine := [what for k, what in points if k == kind]: out += ["", f"[b]{kind}[/b]", "[list]", *(f"[*]{w}" for w in mine), "[/list]"]
    return "\n".join(out + ["", f"[i]{needs(mod, v)}[/i]"])

def problems(mod):
    title, text, item, vis, picture = load(mod); out = []; stack = []
    if len(title) > 128: out.append(f"title has {len(title)} characters (128)")
    if not title.startswith("[MeitouClient] "): out.append("title lacks [MeitouClient]")
    if len(text.encode()) > 7999: out.append(f"description has {len(text.encode())} bytes (8000)")
    if set('"\\') & set(title + text): out.append('a " or \\ breaks the VDF')
    for close, tag in re.findall(r"\[(/?)(h1|h2|h3|b|i|u|list|olist|url|table|tr|th|td|code)(?:=[^\]]*)?\]", text):
        if not close: stack.append(tag)
        elif not stack or stack.pop() != tag: out.append(f"[/{tag}] closes nothing"); break
    if stack: out.append(f"not closed: {stack}")
    if not picture.is_file() or picture.stat().st_size >= 1_000_000: out.append("preview.jpg missing or over 1 MB")
    if item in ("", "0"): out.append("no item id")
    try: log = changes(mod)
    except ValueError as e: return out + [str(e)]
    if not log: return out + ["no workshop/changes.md"]
    if (v := manifest(mod).get("version", log[0][0])) != log[0][0]: out.append(f"changes.md starts with {log[0][0]}, the mod is {v}")
    for v, *_ in log:
        if set('"\\') & set(note(mod, v)): out.append(f'changes.md {v}: a " or \\ breaks the VDF')
    return out

if __name__ == "__main__":
    if sys.argv[1:] == ["check"]:
        bad = 0
        for page in sorted(root.glob("*/workshop/page.bbcode")):
            mod = page.parent.parent.name; p = problems(mod); bad += bool(p); print(f"{mod:22}{len(load(mod)[1].encode()):5} bytes  {'; '.join(p) or 'ok'}")
        sys.exit(bad > 0)
    if len(sys.argv) in (3, 4) and sys.argv[1] == "note": print(note(*sys.argv[2:])); sys.exit()
    if len(sys.argv) != 4 or sys.argv[1] not in ("vdf", "upload", "release"): sys.exit(__doc__)
    what, mod, out = sys.argv[1:]
    if p := [x for x in problems(mod) if what == "vdf" or x != "no item id"]: sys.exit(f"{mod}: {'; '.join(p)}")
    title, text, item, vis, picture = load(mod)
    if vis not in ("0", "3"): sys.exit(f"visibility is {vis!r}, not 0 (Public) or 3 (Unlisted)")
    keys = dict(appid="233860", publishedfileid=item, visibility=vis)
    if what == "vdf": keys |= dict(previewfile=picture, title=title, description=text)
    else:
        names = [f.stem for f in (root / mod).glob("*.mod")] or [f.name for f in (root / mod / "dist").iterdir() if f.is_dir()]
        content = root / mod / "dist" / names[0]; packed = content / "meitou.json"
        if len(names) != 1 or not (packed.is_file() or (content / "caravan-radio.json").is_file()): sys.exit(f"no packaged mod in {content} (run tools/package.sh {mod})")
        if packed.is_file() and packed.read_text() != (root / mod / "meitou.json").read_text(): sys.exit(f"{content} is not built from this meitou.json (run tools/package.sh {mod})")
        keys |= dict(contentfolder=content, changenote=note(mod))
        if item == "0" or what == "release": keys |= dict(previewfile=picture, title=title, description=text)      # a new item starts with its page
    pathlib.Path(out).write_text('"workshopitem"\n{\n' + "".join(f'\t"{k}"\t\t"{v}"\n' for k, v in keys.items()) + "}\n")
