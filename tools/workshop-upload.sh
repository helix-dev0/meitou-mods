#!/usr/bin/env bash
# Upload one packaged mod to the Steam Workshop with SteamCMD. Run it in a real terminal: it asks for the login.
#   tools/workshop-upload.sh <mod> <steam account name>
# Reads mods/<mod>/workshop/item.vdf; publishedfileid 0 makes a new item, and SteamCMD writes the new id back into that file (keep it for updates).
# This sends the files only. The page (title, text, picture) is workshop/page.bbcode and preview.jpg: see tools/workshop_page.py.
# SteamCMD runs with its own HOME so it leaves the desktop Steam client's files alone. The password is typed into SteamCMD, never passed here.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
mod=${1:?usage: tools/workshop-upload.sh <mod> <steam account name>}; user=${2:?steam account name missing}
vdf="$root/mods/$mod/workshop/item.vdf"; cmd="$HOME/.local/share/steamcmd"
[[ -f $vdf ]] || { echo "no $vdf" >&2; exit 1; }
[[ -x $cmd/app/steamcmd.sh ]] || { echo "SteamCMD is not installed in $cmd/app" >&2; exit 1; }
value() { sed -n "s/^[[:space:]]*\"$1\"[[:space:]]*\"\(.*\)\"[[:space:]]*\$/\1/p" "$vdf"; }
name=$(basename "$(ls "$root/mods/$mod"/*.mod 2>/dev/null || ls -d "$root/mods/$mod"/dist/*/)" .mod); content="$root/mods/$mod/dist/$name"; visibility=$(value visibility)
[[ -f $content/meitou.json || -f $content/caravan-radio.json ]] || { echo "no packaged mod in $content (run tools/package.sh $mod)" >&2; exit 1; }
[[ $visibility == [03] ]] || { echo "visibility is '$visibility', not 0 (Public) or 3 (Unlisted): stopping" >&2; exit 1; }
echo "title:   $(head -n 1 "$root/mods/$mod/workshop/page.bbcode")"; echo "item:    $(value publishedfileid)  (0 = new item)"; echo "visible: $visibility (0 = Public, 3 = Unlisted)"; echo "files:"; ls -l "$content"
read -rp "Upload this to the Workshop as $user? Type yes: " answer
[[ $answer == yes ]] || { echo "not uploaded"; exit 1; }
# SteamCMD wants an absolute path, so it gets a copy of the file with this one's; a new item's id comes back from there.
sent=$(mktemp); trap 'rm -f "$sent"' EXIT
sed "s|^}|\t\"contentfolder\"\t\t\"$content\"\n}|" "$vdf" > "$sent"
HOME="$cmd/home" "$cmd/app/steamcmd.sh" +login "$user" +workshop_build_item "$sent" +quit
id=$(sed -n 's/.*"publishedfileid"[[:space:]]*"\([0-9]*\)".*/\1/p' "$sent"); sed -i "s/\(\"publishedfileid\"[[:space:]]*\)\"[0-9]*\"/\1\"$id\"/" "$vdf"
echo "item id now: $(value publishedfileid)"
