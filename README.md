# Workshop

Workshop inspects nearby storage and can run player-placed forges in 7 Days to Die 3.5 (b16) on macOS.
It has no dependency on Nearby Storage. Both mods can stay installed.

## Inspect a base

Play locally with Easy Anti-Cheat off and no other players connected.
Close other windows and press **Option+J** (Alt+J). The game keeps running.

| Keys | Action |
| --- | --- |
| Left / Right | Cycle through the station summary, forge plan, storage totals, individual boxes and each station |
| Up / Down | Move one page within the current view |
| Option+Up | On the forge plan, rescan and cycle through Small batches and 25%, 50%, 75%, 100% stockpiles |
| Option+Backslash | On the forge plan, start or stop automatic loading, fuelling and ignition |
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
ingredients, fuel or output space. Workshop does not queue recipes.

## Run nearby forges

Automation starts off. Press **Option+J**, then **Right** to see the next proposed load.
Click **Small batches** or an iron and clay stockpile target (**25%**, **50%**, **75%** or **100%**).
The highlighted button shows the current strategy. Choosing another strategy refreshes
the preview and stops Auto. Clicking the selected button leaves Auto alone.
Click **Auto OFF** at the top right to start. The switch moves right and reads **Auto ON**.
The forge page captures the mouse. Switch pages or close Workshop to resume character control.
**Option+Backslash** also toggles Auto.
The header shows the live run status. The rows show the last scan. Refresh with **Option+Down**.

Every two seconds, Workshop checks the forges and your storage within 15 m. Closing
Workshop keeps automation running. Walking away stops new transfers to out-of-range
forges. Returning resumes them. An open game window or a paused game suspends transfers.
If another player joins, the world changes, the strategy changes, new code loads or an
update fails, start again with **Option+Backslash**.

Only unlocked storage slots supply plain raw materials, coal and wood. Workshop uses
coal first, then wood, crediting the burn time already in each forge. It skips busy forges,
forges by water and forges holding other inputs. With no usable fuel the proposed load
stays in the box. With partial fuel it can start and wait for more. It can relight a
manually extinguished forge while material remains. Stop automation before manual work.
Avoid running Nearby Storage forge actions at the same time.

Click **Auto ON** to stop transfers. Existing loads and fires stay in place.
During a run, Workshop extinguishes fires it started when it finds the forge idle and
in range. A fire outside the radius can continue burning. Either strategy can consume
all accessible stock as space becomes available. Lock slots to keep reserves.

### Small batches (default)

Each empty slot gets up to 50 items or two minutes of estimated melting time,
whichever comes first. For example, five seconds per item allows 24 items.
A loaded slot stays as it is until empty, even if its stack is small. Refresh with
**Option+Down** to see what would go into newly available slots.

Workshop uses iron, clay soil, brass, lead, crushed sand (glass) and small stone
from eligible boxes. It gives forges with fewer choices first pick, favours different
materials in each forge and prioritizes the lowest reserve in that forge. It counts
smelted units and pending inputs together. Ties favour materials assigned fewer
slots in this pass, then lower combined reserves across nearby forges. The planner
shares scarce items across selected slots and counts both slots against each forge's
material cap. It skips busy forges. The two-minute limit applies to proposed additions.
Existing loads and crafting queues can keep a forge busy longer.

### Iron and clay stockpiles

Click a percentage to set the raw stack target per material per forge. **Option+Up** cycles through the same choices.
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

Use the .NET 8 SDK and the Steam installation on this Mac. Quit the game for the
first install or when changing the loader or manifest. Run `./install.sh` to test,
build and install. For another installation, set `GameDir` to the directory containing
`7DaysToDie.app`. To uninstall, quit and move the Workshop directory out of Mods.

### Update during play

1. Edit the planner, survey or window in `src/`. Run `./install.sh` while playing.
2. In the open overlay, press **Option+Down**. If closed, press **Option+J**.
3. Check the revision in the header. It starts at 1 and advances when changed code
   loads successfully. A refresh keeps the selected strategy and tab index, and
   returns to the first row. An identical build only refreshes the snapshot.

The loader in `host/` owns the game callbacks, keyboard controls and view contract.
It reads the local `Diagnostics.bytes` assembly only on demand. The installer replaces
that file atomically. Install only trusted builds, since the code runs inside the game.
A failed load or scan leaves the prior snapshot marked stale. Correct the build and
refresh again. On a first-load failure, check the game log and retry with Option+Down.
A successful scan does not guarantee that a changed renderer will draw correctly.

Mono retains loaded code until exit. Restart after a long series of changes if memory
use grows. Changes to the loader, contract, game startup hooks or ModInfo.xml need a
restart. This workflow does not reload other mods.

### Verify hot reload outside the game

Run `./integration/check.sh` on the Mac with the command line developer tools and
Rosetta available. It starts the game's bundled Intel Mono runtime in a separate process,
loads two builds with the same assembly name, checks failure recovery and instantiates
the production view. A separate check uses the game's stack and grid types with a
small in-memory item registry and a stand-in for Unity's profiler marker. It checks
transfers and rollback. The checks do not launch Unity or open a save.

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
7. With the overlay open, change a visible label in `src/Overlay.cs`, run `./install.sh`
   and refresh. Check the new label and revision. Refresh again without rebuilding
   and check that the revision stays the same. Restore the label, reinstall and refresh.
8. In a disposable solo world, test a cold empty forge with iron, clay and no fuel.
   Start automation. Check that nothing moves. Add coal or wood, close the box and
   check for ignition and corresponding withdrawals. Check locked stacks and compare
   raw counts plus smelted units by weight. Walk out of range until the batch ends.
   Return and check that loading resumes. Stop automation and check that it stays off.
9. Check the Auto switch with the mouse and shortcut. Confirm that the switch,
   header and actual transfers agree. Check that clicking does not attack or turn
   the camera. Confirm that leaving the tab, opening inventory and closing Workshop
   restore normal cursor and character controls.
