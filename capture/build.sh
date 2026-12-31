#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
game=${GameDir:-"$HOME/Library/Application Support/Steam/steamapps/common/7 Days To Die"}
app="$game/7DaysToDie.app/Contents"
managed="$app/Resources/Data/Managed"
sdk=$(dotnet --list-sdks | awk 'END {gsub(/[][]/,"",$2);print $2"/"$1}')
version=$(xmllint --xpath 'string(/xml/Version/@value)' ModInfo.xml)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
# Isolate static game state and controller names from an installed copy of Workshop.
for source in src/*.cs host/*.cs; do
    case "$source" in host/Overlay.cs|host/ForgeControls.cs) continue;; esac
    sed 's/^namespace Workshop$/namespace WorkshopGuide/' "$source" > "$work/${source//\//_}"
done
echo "[assembly: System.Reflection.AssemblyVersion(\"$version\")]" > "$work/Version.cs"
refs=()
for lib in mscorlib System System.Core System.Xml netstandard Assembly-CSharp NGUI InControl UnityEngine.{CoreModule,IMGUIModule,InputLegacyModule,TextRenderingModule,ImageConversionModule}; do
    refs+=("-r:$managed/$lib.dll")
done
dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -warnaserror -nostdlib "${refs[@]}" -target:library -out:"$work/WorkshopGuide.dll" "$work"/*.cs capture/{Capture,Scenes,Examples,Trips}.cs
dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -warnaserror -nostdlib "${refs[@]}" -out:"$work/Checks.exe" "$work"/*.cs capture/{Capture,Scenes,Examples,Trips,Checks}.cs
/usr/bin/clang -arch x86_64 integration/mono.c -o "$work/mono"
runtime="$app/Frameworks"
printf 'Home\t0 0 0\t15\t25\tTrue\nOutpost\t420 72 115\t10\t50\tTrue\nQuarry\t810 61 240\t20\t0\tFalse\n' > "$work/WorkshopBases.txt"
printf 'armoury\tAmmunition\narmoury\tArmour\nmaterials\tBuilding\nmaterials\tResources\n' > "$work/WorkshopStashRules.txt"
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/Checks.exe")
dest=dist/WorkshopGuide
mkdir -p "$dest"
cp "$work/WorkshopGuide.dll" "$dest/"
cp "$work/WorkshopStashRules.txt" "$work/WorkshopBases.txt" "$dest/"
printf '<xml><Name value="WorkshopGuide"/><DisplayName value="Workshop guide capture"/><Author value="svetzal"/><Description value="Developer screenshots (F8)"/><Version value="%s"/></xml>\n' "$version" > "$dest/ModInfo.xml"
echo "Built $dest for $version"
