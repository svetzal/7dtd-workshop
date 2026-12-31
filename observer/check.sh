#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
game=${GameDir:-"$HOME/Library/Application Support/Steam/steamapps/common/7 Days To Die"}
app="$game/7DaysToDie.app/Contents"
managed="$app/Resources/Data/Managed"
runtime="$app/Frameworks"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
dotnet build observer/Observer.csproj -c Release
sdk=$(dotnet --list-sdks | awk 'END {gsub(/[][]/,"",$2);print $2"/"$1}')
refs=()
for lib in mscorlib System System.Core System.Xml netstandard Assembly-CSharp NGUI InControl UnityEngine.{CoreModule,IMGUIModule,InputLegacyModule,TextRenderingModule}; do
    refs+=("-r:$managed/$lib.dll")
done
dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -warnaserror -nostdlib "${refs[@]}" -out:"$work/Checks.exe" host/*.cs src/*.cs observer/{Session,Checks}.cs
clang -arch x86_64 integration/mono.c -o "$work/mono"
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/Checks.exe") > "$work/session.jsonl"
python3 -B -m unittest discover -s observer
python3 -B observer/report.py "$work/session.jsonl"
python3 - "$work/session.jsonl" <<'PY'
import json
from pathlib import Path
import sys
path = Path(sys.argv[1])
data = path.read_text()
assert "private" not in data
events = [json.loads(line) for line in data.splitlines()]
assert [e["event"] for e in events] == [
    "start", "backpack", "planner", "panel.stash", "stash.preview", "stash.warning",
    "backpack", "stash.receipt", "container.open", "container", "planner", "workshop.close",
    "bookmark", "container.close", "stop"]
assert events[6]["slots"] == 0 and events[7]["items"] == 20 and events[9]["units"] == 23
assert events[10]["revision"] == 2 and events[12]["ms"] == 5000
assert "Possible first_haul" in path.with_suffix(".html").read_text()
print("Observer transfer, reload, bookmark and timeline passed.")
PY
