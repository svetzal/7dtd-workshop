#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
game=${GameDir:-"$HOME/Library/Application Support/Steam/steamapps/common/7 Days To Die"}
if /usr/bin/pgrep -fx '.*7DaysToDie.app/Contents/MacOS/7 Days To Die.*' >/dev/null; then
    echo "Quit the game before installing Workshop Observer." >&2
    exit 1
fi
./observer/check.sh
destination="$game/Mods/WorkshopObserver"
mkdir -p "$destination"
cp observer/ModInfo.xml observer/bin/Release/netstandard2.1/WorkshopObserver.dll "$destination/"
echo "Installed Workshop Observer. Solo recording starts automatically. Option+F9 stops or restarts it."
