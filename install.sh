#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
game=${GameDir:-"$HOME/Library/Application Support/Steam/steamapps/common/7 Days To Die"}
destination="$game/Mods/Workshop"
target=Release/netstandard2.1
host="host/bin/$target/Workshop.dll"
payload="bin/$target/Workshop.Diagnostics.dll"

dotnet run --project tests -c Release
dotnet build Workshop.csproj -c Release
xmllint --noout ModInfo.xml Config/XUi_InGame/windows.xml
mkdir -p "$destination"
# A version-only change is safe during play. The game reads the manifest at startup.
without_version() {
    sed -E 's/<Version value="[0-9.]+"/<Version value=""/' "$1"
}
if ! cmp -s "$host" "$destination/Workshop.dll" || [[ ! -f "$destination/ModInfo.xml" ]] ||
    ! cmp -s <(without_version ModInfo.xml) <(without_version "$destination/ModInfo.xml") ||
    ! cmp -s Config/XUi_InGame/windows.xml "$destination/Config/XUi_InGame/windows.xml" ||
    ! cmp -s Config/Localization.csv "$destination/Config/Localization.csv"; then
    if /usr/bin/pgrep -fx '.*7DaysToDie.app/Contents/MacOS/7 Days To Die.*' >/dev/null; then
        echo "The Workshop loader, UI or manifest changed. Quit the game and run this command again." >&2
        exit 1
    fi
    mkdir -p "$destination/Config/XUi_InGame"
    cp Config/XUi_InGame/windows.xml "$destination/Config/XUi_InGame/"
    cp Config/Localization.csv "$destination/Config/"
    cp "$host" "$destination/"
fi
if ! cmp -s ModInfo.xml "$destination/ModInfo.xml"; then
    stage=$(mktemp "$destination/.manifest.XXXXXX")
    trap 'rm -f "$stage"' EXIT
    cp ModInfo.xml "$stage"
    mv -f "$stage" "$destination/ModInfo.xml"
fi
cp LICENSE "$destination/"
if cmp -s "$payload" "$destination/WorkshopPlans.bytes"; then
    echo "Workshop diagnostics already up to date."
    exit 0
fi
stage=$(mktemp "$destination/.diagnostics.XXXXXX")
trap 'rm -f "$stage"' EXIT
cp "$payload" "$stage"
mv -f "$stage" "$destination/WorkshopPlans.bytes"
echo "Workshop updated. Open with Option+J or refresh with Option+Down."
