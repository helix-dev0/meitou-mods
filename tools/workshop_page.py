#!/usr/bin/env python3
"""The Workshop pages, apart from the mods' files.
  tools/workshop_page.py check                  every page: length, tags closed, no character that breaks SteamCMD's file
  tools/workshop_page.py vdf <mod> <out.vdf>    a page-only update (title, description, picture, visibility): it has no contentfolder, so the mod's files stay as they are
Source: mods/<mod>/workshop/page.bbcode, first line the title, the rest the description; preview.jpg; id and visibility from item.vdf.
Valve: only the keys in the file are updated (partner.steamgames.com/doc/features/workshop/implementation, "SteamCmd Integration")."""
import pathlib, re, sys
root = pathlib.Path(__file__).resolve().parent.parent / "mods"

def load(mod):
    d = root / mod / "workshop"; title, _, text = (d / "page.bbcode").read_text().partition("\n"); vdf = (d / "item.vdf").read_text()
    get = lambda k: re.search(rf'"{k}"\s*"([^"]*)"', vdf)[1]
    return title.strip(), text.strip(), get("publishedfileid"), get("visibility"), d / "preview.jpg"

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
    return out

if __name__ == "__main__":
    if sys.argv[1:] == ["check"]:
        bad = 0
        for page in sorted(root.glob("*/workshop/page.bbcode")):
            mod = page.parent.parent.name; p = problems(mod); bad += bool(p); print(f"{mod:22}{len(load(mod)[1].encode()):5} bytes  {'; '.join(p) or 'ok'}")
        sys.exit(bad > 0)
    if len(sys.argv) != 4 or sys.argv[1] != "vdf": sys.exit(__doc__)
    mod, out = sys.argv[2:]
    if p := problems(mod): sys.exit(f"{mod}: {'; '.join(p)}")
    title, text, item, vis, picture = load(mod)
    keys = dict(appid="233860", publishedfileid=item, previewfile=picture, visibility=vis, title=title, description=text)
    pathlib.Path(out).write_text('"workshopitem"\n{\n' + "".join(f'\t"{k}"\t\t"{v}"\n' for k, v in keys.items()) + "}\n")
