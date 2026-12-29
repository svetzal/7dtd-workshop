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
xmllint --noout ModInfo.xml
mkdir -p "$destination"
if ! cmp -s "$host" "$destination/Workshop.dll" || ! cmp -s ModInfo.xml "$destination/ModInfo.xml"; then
    if /usr/bin/pgrep -fx '.*7DaysToDie.app/Contents/MacOS/7 Days To Die.*' >/dev/null; then
        echo "The Workshop loader or manifest changed. Quit the game and run this command again." >&2
        exit 1
    fi
    cp "$host" ModInfo.xml "$destination/"
fi
if cmp -s "$payload" "$destination/WorkshopPlan.bytes"; then
    echo "Workshop diagnostics already up to date."
    exit 0
fi
stage=$(mktemp "$destination/.diagnostics.XXXXXX")
trap 'rm -f "$stage"' EXIT
cp "$payload" "$stage"
mv -f "$stage" "$destination/WorkshopPlan.bytes"
echo "Workshop updated. Open with Option+J or refresh with Option+Down."
