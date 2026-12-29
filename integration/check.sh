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
    dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -warnaserror -nostdlib -r:"$managed/mscorlib.dll" "$@"
}
for name in first second broken; do
    mkdir "$work/$name"
    compile -r:"$work/Workshop.dll" -target:library -define:"$(echo "$name" | tr a-z A-Z)" -out:"$work/$name/Workshop.Diagnostics.dll" integration/Fixture.cs
done
compile -r:"$work/Workshop.dll" -out:"$work/Reload.exe" integration/Reload.cs
version=$(xmllint --xpath 'string(/xml/Version/@value)' ModInfo.xml)
module="$PWD/bin/$target/Workshop.Diagnostics.dll"
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/Reload.exe" "$module" "$version")
compile -r:"$work/Workshop.dll" -out:"$work/ForgeInventory.exe" -r:"$managed/System.dll" -r:"$managed/System.Core.dll" \
    -r:"$managed/netstandard.dll" -r:"$managed/Assembly-CSharp.dll" -r:"$managed/UnityEngine.CoreModule.dll" \
    -r:"$managed/UnityEngine.IMGUIModule.dll" -r:"$managed/UnityEngine.InputLegacyModule.dll" \
    -r:"$managed/UnityEngine.TextRenderingModule.dll" -r:"$managed/InControl.dll" -r:"$managed/NGUI.dll" host/MenuInput.cs src/*.cs integration/ForgeInventory.cs
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/ForgeInventory.exe")

windows="$game/7DaysToDie.app/Data/Config/XUi_InGame/windows.xml"
patch=Config/XUi_InGame/windows.xml
targetPath=$(xmllint --xpath 'string(/configs/append/@xpath)' "$patch")
test "$(xmllint --xpath "count($targetPath)" "$windows")" = 1
test "$(xmllint --xpath 'string(/configs/append/button/@controller)' "$patch")" = 'Workshop.XUiC_WorkshopPlan, Workshop'
compile -out:"$work/Jobs.exe" -r:"$managed/System.dll" -r:"$managed/System.Core.dll" \
    -r:"$managed/netstandard.dll" -r:"$managed/Assembly-CSharp.dll" -r:"$managed/UnityEngine.CoreModule.dll" \
    -r:"$managed/UnityEngine.IMGUIModule.dll" -r:"$managed/UnityEngine.InputLegacyModule.dll" \
    -r:"$managed/UnityEngine.TextRenderingModule.dll" -r:"$managed/InControl.dll" -r:"$managed/NGUI.dll" host/*.cs src/*.cs integration/Jobs.cs
(cd "$work" && ./mono "$runtime/libmonobdwgc-2.0.dylib" "$managed" "$runtime/libmono-native.dylib" "$work/Jobs.exe")
