#!/usr/bin/env bash
# Build one mod and assemble its install folder and zip.
#   tools/package.sh <mod>        e.g. tools/package.sh party
# Result: mods/<mod>/dist/<Name>/ (copy into Kenshi/mods/) and mods/<mod>/dist/<Name>-<version>.zip (for the server and other players).
# <Name> is the mod's .mod file name; the DLLs are the "assemblies" of its meitou.json.
# Builds against the oldest Meitou the mod supports ("gameVersion": ">=x" in its meitou.json), so the same DLL runs from there on.
# MeitouVersion or MeitouDir in the environment win; a mod without gameVersion uses the default in Directory.Build.props.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
mod=${1:?usage: tools/package.sh <mod folder under mods/>}
dir="$root/mods/$mod"
[[ -d $dir ]] || { echo "no such mod: $dir" >&2; exit 1; }

shopt -s nullglob
modfiles=("$dir"/*.mod); projects=("$dir"/src/*.csproj)
(( ${#modfiles[@]} == 1 )) || { echo "need exactly one .mod file in $dir" >&2; exit 1; }
(( ${#projects[@]} == 1 )) || { echo "need exactly one .csproj in $dir/src" >&2; exit 1; }
name=$(basename "${modfiles[0]}" .mod)

# meitou.json allows comments and trailing commas; strip them before parsing.
read -r version assemblies oldest < <(python3 -I - "$dir/meitou.json" <<'PY'
import json, re, sys
text = open(sys.argv[1], encoding="utf-8").read()
text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
text = re.sub(r"(?m)^\s*//.*$", "", text)
text = re.sub(r",(\s*[}\]])", r"\1", text)
m = json.loads(text)
low = re.search(r">=\s*(\d+\.\d+\.\d+)", m.get("gameVersion", ""))
print(m.get("version", "0.0.0"), ",".join(m["assemblies"]), low[1] if low else "")
PY
)

if [[ -z ${MeitouVersion:-}${MeitouDir:-} && -n $oldest ]]; then export MeitouVersion=$oldest; fi
dotnet build "${projects[0]}" -c Release -o "$dir/build" -nologo -v quiet
out="$dir/dist/$name"
rm -rf "$out"; mkdir -p "$out"
cp "${modfiles[0]}" "$dir/meitou.json" "$out/"
[[ -f $dir/README.md ]] && cp "$dir/README.md" "$out/"
IFS=, read -ra dlls <<< "$assemblies"
for dll in "${dlls[@]}"; do cp "$dir/build/$dll" "$out/"; done
[[ -d $dir/assets ]] && cp -r "$dir/assets/." "$out/"
zip="$dir/dist/$name-$version.zip"
rm -f "$zip"; (cd "$dir/dist" && python3 -I -m zipfile -c "$zip" "$name")
meitou=${MeitouVersion:-$(sed -n 's:.*<MeitouVersion[^>]*>\(.*\)</MeitouVersion>.*:\1:p' "$root/Directory.Build.props")}
echo "built $name $version against Meitou $meitou"
echo "  folder: $out"
echo "  zip:    $zip"
