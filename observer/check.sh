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
cp "$game"/Mods/0_TFP_Harmony/*.dll "$work/"
refs=("-r:$work/0Harmony.dll")
for lib in Newtonsoft.Json mscorlib System System.Core System.Xml netstandard Assembly-CSharp NGUI InControl UnityEngine.{CoreModule,IMGUIModule,InputLegacyModule,TextRenderingModule}; do
    refs+=("-r:$managed/$lib.dll")
done
dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -warnaserror -nostdlib "${refs[@]}" -out:"$work/Checks.exe" host/*.cs src/*.cs observer/{Session,Actions,Checks}.cs
dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -warnaserror -nostdlib "${refs[@]}" -out:"$work/Replacement.exe" host/*.cs src/*.cs observer/{Session,Actions,Checks}.cs
clang -arch x86_64 integration/mono.c -o "$work/mono"
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/Checks.exe") > "$work/runtime.log" || { tail -30 "$work/runtime.log"; exit 1; }
python3 -B -m unittest discover -s observer
python3 -B observer/report.py "$work/session.jsonl"
python3 - "$work/session.jsonl" <<'PY'
import json
from pathlib import Path
import sys
path = Path(sys.argv[1])
data = path.read_text()
assert "private-hover" not in data and "private-box" not in data
events = [json.loads(line) for line in data.splitlines()]
def one(name):
    found = [event for event in events if event["event"] == name]
    assert len(found) == 1, (name, found)
    return found[0]

assert [e["event"] for e in events if "details" not in e] == [
    "start", "backpack", "planner", "panel.stash", "stash.preview", "stash.warning",
    "backpack", "stash.receipt", "container.open", "container", "planner", "workshop.close",
    "bookmark", "container.close", "panel.loadouts", "backpack", "panel.craft", "observer.gap", "observer.gap", "stop"]
forge = [e["details"] for e in events if e["event"] == "forge.auto"]
assert [(e["state"], e["reason"], e["reserve"]) for e in forge] == [
    ("on", "Switched on", 25), ("on", "Reserve changed", 75),
    ("paused", "Workshop error", 75), ("off", "Switched off", 75)]
assert all(e["location"] == "Base 1" for e in forge)
assert events[7]["slots"] == 0 and one("stash.receipt")["items"] == 20 and one("container")["units"] == 23
assert events[11]["revision"] == 2 and one("bookmark")["ms"] == 5000
assert [e["details"]["control"] for e in events if e["event"] == "button"] == ["Remove supply", "Remove job", "Apply loadout", "Apply loadout", "Apply loadout"]
assert one("inventory.applied")["details"]["changes"][0]["before"]["quantity"] == 20
assert one("loadout.saved")["details"]["craftMissing"]
scan = one("loadout.scan")["details"]
assert scan["name"] == "Base <Repair>" and scan["spend"] and scan["preview"]
assert {"item": "casinoCoin", "mode": "Up to", "quantity": 20000} in scan["supplies"]
assert {"item": "meleeToolPickT3Auger", "mode": "Equipment / 1 chosen", "quantity": 1} in scan["supplies"]
assert one("craft.skipped")["details"]["reason"] == "Need 2   /   Missing station"
assert one("craft.proposed")["details"]["crafts"] == 1
assert one("craft.failed")["details"]["queue"] == "Player"
assert one("craft.checked")["details"]["item"] == "resourceWood"
assert one("craft.checked")["details"]["plan"] is None
assert one("craft.queued")["details"]["plan"] == 42
assert one("craft.shortage")["details"] == {"item": "Glue", "ingredient": "Water"}
assert one("craft.stage")["details"]["plan"] == 42
assert one("craft.completed")["details"] == one("craft.delivered")["details"]
assert one("craft.completed")["ms"] < one("craft.delivered")["ms"]
assert one("craft.queued")["details"]["ingredients"] == [{"item": "resourceWood", "quantity": 1}]
assert one("loadout.applied")["details"]["changes"][0]["after"]["quantity"] == 23
assert one("loadout.apply")["details"]["spend"]
assert "Inventory changed" in one("loadout.failed")["details"]["error"]
html = path.with_suffix(".html").read_text()
assert "Workshop observation gap" in html
assert "first_haul" not in html and "20 items ·" in html and "Base &lt;Repair&gt;" in html and "Up to · 20000 casinoCoin" in html
assert "resourceWood · Need 2   /   Missing station" in html and "empty → 23 resourceWood" in html
print("Observer transfer, reload, bookmark, clicks, loadout, craft decisions and timeline passed.")
PY
