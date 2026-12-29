#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
game=${GameDir:-"$HOME/Library/Application Support/Steam/steamapps/common/7 Days To Die"}
app="$game/7DaysToDie.app/Contents"
managed="$app/Resources/Data/Managed"
runtime="$app/Frameworks"
target=Release/netstandard2.1
dotnet build Workshop.csproj -c Release
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
/usr/bin/clang -arch x86_64 integration/mono.c -o "$work/mono"
cp "host/bin/$target/Workshop.dll" "$work/"
sdk=$(dotnet --list-sdks | awk 'END {gsub(/[][]/,"",$2);print $2"/"$1}')
compile() {
    dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -warnaserror -nostdlib -r:"$managed/mscorlib.dll" -r:"$work/Workshop.dll" "$@"
}
for name in first second broken; do
    mkdir "$work/$name"
    compile -target:library -define:"$(echo "$name" | tr a-z A-Z)" -out:"$work/$name/Workshop.Diagnostics.dll" integration/Fixture.cs
done
compile -out:"$work/Reload.exe" integration/Reload.cs
module="$PWD/bin/$target/Workshop.Diagnostics.dll"
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/Reload.exe" "$module")
compile -out:"$work/ForgeInventory.exe" -r:"$managed/System.dll" -r:"$managed/System.Core.dll" \
    -r:"$managed/netstandard.dll" -r:"$managed/Assembly-CSharp.dll" -r:"$managed/UnityEngine.CoreModule.dll" \
    -r:"$managed/UnityEngine.IMGUIModule.dll" -r:"$managed/UnityEngine.InputLegacyModule.dll" \
    -r:"$managed/UnityEngine.TextRenderingModule.dll" -r:"$managed/InControl.dll" host/MenuInput.cs src/*.cs integration/ForgeInventory.cs
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/ForgeInventory.exe")
