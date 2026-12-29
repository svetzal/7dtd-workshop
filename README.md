# Workshop

Workshop reads nearby storage and workstations in 7 Days to Die 3.5 (b16) on macOS.
It has no dependency on Nearby Storage. Both mods can stay installed.

## Inspect a base

Play locally with Easy Anti-Cheat off and no other players connected.
Close other windows and press **Option+J** (Alt+J). The game keeps running.

| Keys | Action |
| --- | --- |
| Left / Right | Cycle through the station summary, forge plan, storage totals, individual boxes and each station |
| Up / Down | Move one page within the current view |
| Option+Up | On the forge plan, rescan and cycle through Small batches and 25%, 50%, 75%, 100% stockpiles |
| Option+Down | Take a fresh snapshot |
| Option+J | Close Workshop |

The scan uses a 15 m sphere around the player and checks block centres in loaded chunks.
It reads player-placed storage owned by the local player. It skips busy boxes, world loot,
vehicle cargo and drones. Totals group stacks by displayed name, including different quality tiers.
Stations in use appear in the summary without details. Coordinates distinguish identical stations.

Fuel and queue times are minutes and seconds. The fuel estimate uses the longer of the recipe
queue and the slowest parallel smelting slot. It includes the current burn and fuel in the station.
The wood equivalent rounds up using the game's wood fuel value. It assumes uninterrupted work.
Full outputs, material caps, idle burning and changes after the snapshot can affect the result.
An unlit station can have enough fuel.

Station pages list queued work, fuel, tools, inputs, outputs and the game's workstation recipes.
A recipe can require both an unlock and a missing tool. An unmarked recipe can still lack
ingredients, fuel or output space. Workshop never starts a job or moves an item.

## Preview a forge load

Press **Option+J**, then **Right**. The selected strategy lasts for the session.
Both strategies show what would happen on this scan. Workshop leaves the inventory,
fuel and fires alone. Automatic replenishment when you enter range is future work.

### Small batches (default)

Each empty slot gets up to 50 items or two minutes of estimated melting time,
whichever comes first. For example, five seconds per item allows 24 items.
A loaded slot stays as it is until empty, even if its stack is small. Refresh with
**Option+Down** to see what would go into newly available slots.

Workshop uses iron, clay soil, brass, lead, crushed sand (glass) and small stone
from eligible boxes. It gives forges with fewer choices first pick, favours different
materials in each forge and spreads slots across the materials available. When slot
counts tie, lower combined reserves and pending inputs get priority. The planner
shares scarce items across selected slots and counts both slots against each forge's
material cap. It skips busy forges. The two-minute limit applies to proposed additions.
Existing loads and crafting queues can keep a forge busy longer.

### Iron and clay stockpiles

Press **Option+Up** to select a percentage of a raw stack per material per forge.
After 100%, the next press returns to Small batches.

- Read each line as the raw count now plus the proposed addition. The planner uses
  loose iron and clay soil in eligible storage boxes. It leaves existing stacks in place.
- Each material goes to the lowest raw input levels first. Equal levels share supplies
  evenly, with any remainder in coordinate order. Smelted reserves and pending inputs
  reduce capacity by weight. One clay soil normally occupies five clay units.
- Only the two visible input slots are eligible. When both materials need the last free
  slot, the larger remaining supply wins, with iron first on a tie. Busy forges are skipped.
- The header gives the estimated time until the last forge finishes this load, assuming
  simultaneous ignition and enough fuel. It excludes stock left in boxes. Each forge shows
  its own melt time and extra fuel after crediting fuel on hand. Wood and coal are alternative
  equivalents rounded up per forge. The preview does not check fuel availability in boxes.

## Build and install

Use the .NET 8 SDK and the Steam installation on this Mac. Quit the game first.

```sh
dotnet run --project tests -c Release
dotnet build Workshop.csproj -c Release
mods="$HOME/Library/Application Support/Steam/steamapps/common/7 Days To Die/Mods"
mkdir -p "$mods/Workshop"
cp ModInfo.xml bin/Release/netstandard2.1/Workshop.dll "$mods/Workshop/"
```

For another install path pass `-p:GameDir="/path/to/7 Days To Die"` to the build and
adjust the destination. Game assemblies stay in Steam. To uninstall, quit and move
the Workshop directory out of Mods.

## In-game checks

1. Compare two labelled boxes with a shared item against the individual and combined counts.
   Check a box beyond 15 m. Move closer and refresh to include it.
2. Compare the station coordinates with the base. Check that a workbench needs no fuel
   and a cold, empty campfire reports empty. Compare the fuel time of a lit forge with its panel.
3. Compare a forge recipe that requires a crucible with the game's crafting window.
   Check the missing tool label on a forge without one and the lock label on an unlearned recipe.
4. Use a workbench's long recipe list to check paging. Check that opening inventory closes
   the overlay. Compare stack counts and queues before and after scanning an idle base.
5. Compare the forge plan with every forge in range. Check that Small batches leaves loaded slots alone.
   Cycle the stockpile target and verify that existing inputs count toward it. Compare the estimate with a timed melt under uninterrupted
   burning. Confirm that refreshing the preview leaves inventory and ignition unchanged.
6. Check the latest game log for `[Workshop]` and any scan errors.
