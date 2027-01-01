#!/usr/bin/env bash
# Upload one packaged mod to the Steam Workshop with SteamCMD. Run it in a real terminal: it asks for the login.
#   tools/workshop-upload.sh <mod> <steam account name>
# Sends the files in mods/<mod>/dist/ with the newest entry of workshop/changes.md as the change note. The page itself (title, text, picture) goes by
# tools/workshop_page.py vdf. Id 0 in workshop/item.vdf makes a new item, page included; its new id is written back there (keep it for updates).
# SteamCMD runs with its own HOME so it leaves the desktop Steam client's files alone. The password is typed into SteamCMD, never passed here.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
mod=${1:?usage: tools/workshop-upload.sh <mod> <steam account name>}; user=${2:?steam account name missing}
vdf="$root/mods/$mod/workshop/item.vdf"; cmd="$HOME/.local/share/steamcmd"
[[ -x $cmd/app/steamcmd.sh ]] || { echo "SteamCMD is not installed in $cmd/app" >&2; exit 1; }
sent=$(mktemp); trap 'rm -f "$sent"' EXIT       # SteamCMD wants absolute paths, so it gets a file of its own
python3 -B "$root/tools/workshop_page.py" upload "$mod" "$sent"
value() { sed -n "s/^[[:space:]]*\"$1\"[[:space:]]*\"\(.*\)\"[[:space:]]*\$/\1/p" "$sent"; }
echo "title:   $(head -n 1 "$root/mods/$mod/workshop/page.bbcode")"; echo "item:    $(value publishedfileid)  (0 = new item)"; echo "visible: $(value visibility) (0 = Public, 3 = Unlisted)"
echo "files:"; ls -l "$(value contentfolder)"; echo "note:"; python3 -B "$root/tools/workshop_page.py" note "$mod"
read -rp "Upload this to the Workshop as $user? Type yes: " answer
[[ $answer == yes ]] || { echo "not uploaded"; exit 1; }
HOME="$cmd/home" "$cmd/app/steamcmd.sh" +login "$user" +workshop_build_item "$sent" +quit
id=$(value publishedfileid); sed -i "s/\(\"publishedfileid\"[[:space:]]*\)\"[0-9]*\"/\1\"$id\"/" "$vdf"; echo "item id now: $id"
