# Workshop

Workshop organizes storage, prepares loadouts, distributes crafting jobs and runs player-placed forges in 7 Days to Die 3.5 (b16) on macOS.
It has no dependency on Nearby Storage. Both mods can stay installed.

## Open Workshop

Play locally with Easy Anti-Cheat off and no other players connected.
Close other windows and press **Option+J** (Alt+J). The game keeps running.

| Keys | Action |
| --- | --- |
| Left / Right | Switch between Home, Crafting, Inventory, Bases and Settings |
| Up / Down | Move one page within the current view |
| Option+Up | On the forge plan, rescan and cycle through reserve percentages |
| Option+Backslash | On the forge plan, start or stop automatic loading, fuelling and ignition |
| Option+K / Option+L | Open the Stash or Restock preview when Workshop is closed |
| Option+Down | Refresh the current inventory preview or reload Workshop on other tabs |
| Esc or Option+J | Close Workshop |

By default the scan uses a 15 m sphere around the player and checks block centres in loaded chunks.
It reads player-placed storage owned by the local player. It skips busy boxes, world loot
and drones. Only Inventory can use explicitly selected vehicle cargo.

Click a section to return to its last panel in this world session. The second
row selects a panel within the section.

| Section | Panels |
| --- | --- |
| Home | Loadout readiness, submitted orders and workstation activity |
| Crafting | Plan, Progress, Forges |
| Inventory | Stash, Restock, Storage, Loadouts, Find |
| Bases | Locations, Workstations |
| Settings | Crafting, Inventory, Shortcuts |

Workshop opens on **Home** unless you have a draft, in which case it opens
**Crafting > Plan**. Home refreshes once per second. It counts submitted
orders across all bases once each, including orders waiting for ingredients.
The workstation counts cover the selected base only.

**Prepare** opens the active loadout preview. Check what you carry now,
then review the proposed moves and crafting before you apply them. A queued
item counts toward readiness only when it reaches your backpack or its saved
toolbelt slot. You can also open Prepare from backpack Stash and Restock.

Use **Bases > Locations** to select a base. **Workstations** shows its
player-placed stations and refreshes once per second. Check queue time, fuel
and the idle shutoff policy. A red row means work is waiting with the fire
off. Stations in use hide their queue details.

## Inventory

Open **Inventory** and choose **Stash** to put items away or **Restock** to fill
existing stacks or meet your active loadout's Keep quantities. Both actions show a preview. Click **Apply stash** or
**Apply restock** to move items. If a transfer changes during the preview,
Workshop shows a new preview for you to review. It leaves items that do not fit
at their source. After the transfer, check the receipt for the box coordinates
and quantities. Stash shows why it chose each box. A pin takes priority even
if Restock just emptied a different box. Click **New preview** to continue.

Click a box, base, loadout or vehicle name in Inventory to open a searchable
grid. The current choice is gold. Click an entry to select it or **Back** to
leave it unchanged. Use the arrows beside a name or scroll over it to step
in either direction. Scrolling over the grid changes pages.

- **Nearby** always follows you. For remote access, stand near your crates
  and click **Nearby / Pin a base** to save the location in this world.
  Use **Inventory > Storage** to pin individual items.
- Click **Base** to choose among saved bases and Nearby. The selection also
  controls Forges. Enter the base radius first, or turn on **Remote transfers**
  under **Settings > Inventory**. Remote inventory access defaults to off and
  is separate from crafted item delivery.
- Click **From Backpack** or **To Backpack** to choose among nearby vehicles
  you own. A vehicle must be unoccupied and available. The vehicle replaces
  the backpack for that transfer. Remote access never extends the vehicle radius.
- Stash and Restock leave toolbelt slots and quest items alone. Stash skips
  locked slots. Restock can add to a locked backpack stack. It leaves locked
  container and vehicle slots alone. You can pin loose mods from your backpack
  or a box. Use Expand to stash each in its own slot.
- To stash spare weapons, tools or armour with quality, pin the item type or
  assign its category in **Storage > Stash rules**. Expand and Overflow modes
  use one free, unlocked slot per piece in a designated box. Equipment never
  goes to a general overflow box or a remembered location. Top up skips it.
  Stash preserves durability, installed mods, dyes and loaded ammunition.
- The preview shows equipment quality and source slot. Stash keeps equipment
  matching the active loadout's saved toolbelt by type, quality and seed, even
  in vehicle cargo. Lock a slot to keep other gear. Use Loadouts to equip gear.
  Restock handles supplies only.
- Under **Settings > Shortcuts**, click each shortcut to cycle keys or turn it off.
  On macOS, Alt means Option.

### Find stored items

Open **Inventory > Find** and type part of an item, base or box name.
Combine terms such as `iron mine` to find iron at Mine. Choose a category
to narrow the results. Each row shows the quantity in one box, the total
for that item across matching boxes, and the box name and coordinates.
Locked quantities count toward the total and appear below the quantity.
Equipment of different qualities counts together by item type.

Find checks Nearby and saved bases within reach. **Remote transfers** lets
it check distant saved bases too. Check the coverage line for areas still
loading or out of range. Find skips busy boxes and excludes vehicles,
backpacks and station trays. Shared boxes count once even where bases
overlap. The view refreshes every two seconds. Searching leaves the
selected base, pins and storage memory unchanged.

### Loadouts

Open **Inventory > Loadouts**. Enter a name and choose **From backpack**,
**From locked slots** or **Empty**. Both capture options record your toolbelt
positions, including empty slots. An empty loadout leaves your toolbelt alone
until you capture it in **Manage**. You can rename, duplicate or delete a
loadout there. Workshop saves loadouts in the world's `WorkshopLoadouts.bin`
and uses the same selection at every base.

- **Supplies** shows stackable items and loose mods you carry or can access. Set **Keep** to
  the quantity you want in your backpack, separate from toolbelt assignments.
  For example, with Keep at 300 rounds, Stash deposits 50 of 350 and Restock
  retrieves 150 if you have 150. Stash combines partial stacks of Keep items
  in unlocked backpack slots, even when nothing goes to storage.
  Locked backpack stacks count toward Keep.
- **Toolbelt** lets you set Keep for each stackable slot, from one item
  to one full stack. Changes save immediately. Choose **Preview loadout**
  and **Apply loadout** to change what you carry. Backpack Keep stays separate.
- Click the loadout name to choose a loadout. Keep targets take effect
  immediately. Stash can deposit unlisted items. Restock only fills
  listed supplies. Pins still give a box priority. Select **No loadout** to
  restore ordinary Stash and Restock. Vehicle transfers ignore loadouts.
- **Preview loadout** shows the proposed toolbelt, backpack and storage
  changes. **Apply loadout** makes those changes together. If your saved
  equipment is missing or displaced items cannot fit, Workshop blocks the
  exchange. Supply shortages appear in the preview and allow partial refills.

**Craft missing** starts on for each loadout, including existing ones.
Workshop checks available stacks first. Preview shows the proposed craft
quantity and direct ingredient costs. Apply loadout can queue missing
stackable toolbelt items and backpack supplies. Apply restock does this for
backpack Keep quantities only. Turn the option off to use existing stock only.

For example, if slot 10 needs 141 Building Blocks and you have 138 with none
in storage, Workshop offers to make three for six wood. Check **Progress**
for the order and any ingredient jobs. Workshop checks each job again after
moving items. If jobs compete for materials or queue space, earlier jobs
can start while later ones report a shortage. Inventory moves still stand.

After automatic delivery, Workshop tops up the saved toolbelt slot if the
same loadout is active, crafting is enabled and the slot can accept the item.
Keep the backpack and toolbelt slots unlocked. With **Leave in tray**, collect
the items and apply the loadout again.

**Upgrade + repair** starts on for each new loadout. Workshop looks for
the saved item by type, quality and seed. It can exchange it for a higher
quality item of the same type with empty, compatible mod and cosmetic slots.
The original goes into the replacement's source slot. The active loadout then
remembers the replacement. Workshop skips an upgrade if it cannot transfer
the mods or pay the full repair cost. It checks unlocked storage before
unlocked backpack slots. Repairs happen immediately on Apply using the
game's repair material and amount. They do not run through the crafting queue
or grant repair experience.

### Stash modes

**Expand** is the default. A pinned box gets first choice, including its empty
slots. Category boxes come next. Within each priority, Workshop fills
matching stacks before opening new ones. It then tries other matching stacks before
opening new stacks in boxes that hold the item. It prefers the box with the most
of that item. Remembered boxes come next. For example, if 200 iron fits in an
existing stack and you stash 2,000, Workshop can start a new stack with 1,800.

**Top up** only fills partial stacks. **Overflow** uses Expand first, then
sends leftovers to containers labelled `[Overflow]`. To change that label, edit
**Overflow box name** in **Settings > Inventory** and click **Save name**. Matching ignores case
and surrounding spaces. An overflow box is reserved for Overflow deposits and
does not learn new homes. Restock can draw from it.

### Item categories

Click **All categories** in Stash, Restock, Storage or Loadouts > Supplies.
Search the list or use the arrows to change categories. Counts show distinct
item types in the current view. Storage keeps the filter when you switch boxes.

**Apply stash** and **Apply restock** include only the selected category
across all pages. The keyboard shortcuts open a preview with all categories.
The Supplies filter helps you edit Keep quantities. **Preview loadout** still
checks the entire loadout.

Click the category below an item name to change it. Choose a category or
type a new name in Search and click **Create category**. For example, you
can split Resources into Metals and Fuel. Choose **Default** to restore
Workshop's classification. A custom category stays available while any
item or stash rule uses it. Workshop saves assignments in
`WorkshopCategories.txt` in the world's save folder.

### Stash rules

In **Inventory > Storage**, select a box and open **Stash rules**. Click
**Route here** beside a category. For example, route Ammunition to Ammo
and pin shotgun shells to a separate box. Stash tries the shotgun shell
pin first. Other ammunition goes straight to Ammo, even on the first
deposit in Expand mode.

One box can take several categories. Several boxes can share a category.
The preview and receipt show which category directed each deposit.
**Remove rule here** removes only that box's preference. Existing stacks
and remembered locations still qualify under normal Stash rules.

Rules apply to future deposits, including vehicle Stash and loadout
exchanges. Changing an item's category changes its preferred destination
on the next Stash. Rules leave Restock, Keep quantities, locked slots and
active loadout equipment alone. Overflow boxes skip category rules. Rules use
the same box identity as pins and live in the world's `WorkshopStashRules.txt`.

### Storage memory

Open **Inventory > Storage**. Click the container name to see up to 24 boxes
per page. Named boxes appear alphabetically, followed by unnamed boxes.
Duplicate and unnamed boxes show coordinates. Workshop remembers your last
choice for each base in each save on this device.

Choose a view for the selected box.

- **In box** shows eligible items currently in the box. **Pin all contents**
  pins every unpinned type across all pages. With a category selected,
  **Pin filtered** pins only matching types. The number shows how many pins
  the action will add.
- **Backpack** shows eligible items you carry, including ones pinned elsewhere.
- **Pinned** shows this box's pins, even when the box is empty.
- **Remembered** shows empty, unpinned associations until they expire.
- **Stash rules** lists all categories, including ones absent from the box.

Click **Pin here** to link an item type to the selected box. Stash and Restock try
that box first. A pin does not reserve a backpack slot. Items move only
when you apply a transfer. Each pinned item lists its
destination by name and coordinates, even if your backpack is empty. If you
pinned an item to several accessible boxes, click the arrow beside the
destination to see each one. The box selected at the top stays the same.

Backpack Restock checks pinned boxes first, then other accessible storage.
Without a loadout, Restock only tops up stacks you already carry. Pinning
an entire box will never add its contents to your packing list. To replace
an item after you run out, set **Keep** in **Loadouts > Supplies**. For
example, pin lock picks to Tools and set Keep to 10. Restock can then
retrieve 10 from zero, starting with Tools. Removing the pin leaves the
Keep quantity intact. Vehicles only refill existing stacks.

Click **Forget here** to remove a pin or an empty association for the selected box. If stock remains,
the box still qualifies as a matching destination.

Workshop learns the contents of accessible boxes when Inventory scans them.
The countdown starts when Workshop observes the last stack disappear, including
a manual withdrawal. Putting the item back resets the countdown. Empty homes
expire after seven game days by default. Change the threshold in **Settings > Inventory**.
Pins never expire.

Workshop saves associations by block type and position in the world's
`WorkshopStorage.txt`. Renaming a box keeps its history. Destroying a watched
box clears its history. A replacement of the same type at the same coordinates
can inherit history if Workshop missed the destruction. Removing a base clears
its exclusive associations and keeps those shared with other saved bases.

## Settings

Workshop saves these choices on this computer across worlds and restarts.

- **Workshop radius** includes workstations and storage within 5 to 30 m in 5 m steps.
  The default is 15 m. This setting applies to Nearby and new bases.
- **Job ingredients** defaults to Storage first. Workshop uses unlocked backpack
  slots for any shortfall. Backpack first reverses that order. Storage only protects
  the whole backpack. The toolbelt is always excluded. Fuel and forge Auto use boxes.
- **Recipe preference** defaults to As selected. Fewer inputs minimizes the total
  number of direct ingredient units, including smelted units. It counts each unit
  equally. Fastest minimizes the estimated finish time across the assigned stations,
  including work already queued. Ties use the other measure, then the selected recipe.
- **Finished items** defaults to At base. Each station delivers its finished batch
  to unlocked backpack slots when you are within the scan radius. For a named base, enter that base's radius to collect each stage. Remote also delivers while you are away from a
  pinned base. Leave in tray keeps the outputs at their stations for manual pickup.

Delivery runs while Workshop is closed. It pauses during other game windows, while
the game is paused or unfocused, and when you are dead. Overflow stays in the tray.
Workshop retries once per second. Progress shows delivery status by station.
Items with mods or custom metadata stay in the tray. Workshop saves pending
deliveries with the order, including the loadout name and toolbelt slot targets.

## Plan and submit crafting jobs

1. Select a recipe on the crafting screen. Click the hammer at the far
   right of the recipe title. Right-click that hammer to undo the last addition.
2. Add another recipe. Each click adds an independent job for this solo world.
3. Close crafting. Press **Option+J** and select a job on the left. Type 1 to 32,767
   crafts or use the step buttons. Workshop recalculates the ingredient totals and
   station split. The [Forged Iron example](docs/ui/crafting-forged-iron.png) shows
   the game counter stuck at one. Workshop can use smelted units in nearby forges.
   Click the location above the job details to compare bases or assign this job.
   Plan refreshes once a second while a plan is open.
   Click **×** on any planned job to remove it. Workshop recalculates the
   remaining jobs. Orders already in Progress keep running.
4. Click **Submit plan**. Check the result for each job. Queued jobs leave the plan.
   Fix shortages and click again to retry only the remaining jobs.

The number you enter counts crafts of the recipe you selected. Workshop compares
unlocked recipes that produce the exact same quantity and tier in whole crafts.
For example, two campfire paint batches yield 500 paint. A chemistry station
can make that quantity in one batch. If you ask for just 250 paint, Workshop
keeps the campfire recipe. Progress counts the actual crafts queued.

The comparison uses one recipe per job. Workshop checks fuel separately and skips
recipes that lack stock, tools, queue slots or output space. Craft shows the best
two feasible choices when available. Each job reserves its inputs and station
capacity for the preview. Submission checks live conditions again, so the winner
can change.

When a job needs ingredients, Submit starts each ready branch of the
recipe tree. Workshop checks stock again after each stage reaches the backpack.
For example, it can make Glue at a chemistry station while a workbench makes
Cloth Fragments. After pickup it makes Duct Tape, then Repair Kits. Each stage
uses finished ingredients first. If a recipe has several routes, Workshop tries
alternatives when an ingredient, tool or station is missing.

Enable Local or Remote pickup and allow backpack ingredients. Leave space in
unlocked slots. Follow the submitted jobs in Progress. Workshop checks fuel,
output space, queue slots and live supplies again before each stage. Later
stages do not reserve stock.

Forge recipes use existing smelted units. Use Forges to replenish those units.
Workshop stops a branch if it encounters a cycle, reaches 32 levels or exhausts
the search budget of 512 recipe choices per tree.

Select a job that cannot run to see its ingredient tree. **Have / Need** counts
usable stock after earlier jobs and other branches of the tree. **Make** shows
the missing quantity. For example, ten First Aid Bandages need ten Aloe
Cream and ten Bandages. If you have three Aloe Cream, the tree shows the
leaves for seven more. When the game supplies unlock details, the warning
shows the required skill level, your current level and the magazine to read.

Workshop rescans for each job and uses the ingredient priority in Settings. Submitted jobs can use unlocked ingredients and fuel below
the forge Auto reserve. Lock slots to protect them. Forge recipes spend the assigned forge's smelted units.
Workshop loads coal then wood as needed and lights fuelled stations. Check fires after crafting.

Workshop checks recipe unlocks, tiers, tools, output space and queue slots. Each
craft goes to an eligible player-placed station with the least time remaining.
Stations in use are skipped. The preview estimates the split. Submission checks
the current stock and queues again. If the full job cannot run, it stays pending
and Workshop tries the next job. Scrap, wildcard, quest and challenge recipes
and recipes consuming quality items require manual crafting.
Submitted work stays in the game's normal station queues.

The [selected recipe](docs/ui/crafting-bandage.png) and [Inspect](docs/ui/crafting-inspect.png)
screenshots show the original UI with Nearby Storage. Workshop adds its button to
the recipe header so the existing toolbar stays clear. The Inspect panel has no button.

## Watch a submitted plan

Workshop opens **Crafting > Progress** when every order queues. If any
order fails, Plan stays open with the results. Click **Progress** to check
the orders that started. Its count excludes ingredient jobs and stopped or
completed orders. The left list keeps one row for each
order you submitted. Select an order to see its ingredient tree. Use **+**
or **-** to expand or collapse a branch. Click a crafting step to see its
station queues. **Tree** returns to the same page. **Final stations** shows
the assembly queues. Orders without intermediate steps open on their stations.

Percentages weight completed crafts by recipe time. A shared ingredient job
counts once. Estimates use the longest active station queue, including work
ahead, plus the time for later steps run in sequence. Parallel work in later
steps can shorten the estimate. The plan header counts completed orders.
Jobs that could not start stay in Craft.

If a station becomes unavailable between stages, **Auto retry** keeps the order
waiting. Return within range or free a queue slot or output space. Workshop
checks again during active play when pickup is allowed. For a stopped order,
check the warning and any unconfirmed trays. Restore the missing items, then
select **Resume**. Workshop checks the remaining work against current stock.
It will not automatically remake ingredients from a completed stage.

Progress reads queues once a second while the tab is open. **Unavailable** keeps
the last count when a station is busy, outside the scan area or unloaded. Pin the
base to keep its stations in range while travelling.

When an entry leaves the queue, Workshop checks for the expected quantity in
the output tray. **Unconfirmed** means it could not verify completion. Collecting
items before the check can cause this. Other sources of the same item can also
affect the count.

### Recover a plan

Workshop saves drafts in `WorkshopDraft.bin` and unfinished orders in
`WorkshopOrders.bin` in the world's save folder. Drafts keep their quantity,
tier and base assignment. You still need to click **Submit plan**. Completed
orders drop out of Progress on the next load after pickup.

When you reopen the world or load a new build, Workshop looks for the original
station and checks its queue and output tray. Return within range for a Nearby
order. If Workshop cannot match the work, check the station named in Progress.
**Resume** checks the queue and tray again. It does not place a second order.
For an interrupted handoff between stages, check whether the next stage already
started before you resume.

Earlier builds saved no orders. Collect any remaining items from those trays
manually.

## Run nearby forges

Automation starts off. Press **Option+J**, then **Crafting > Forges** to see the next proposed load.
Under **Keep / box**, choose **0%**, **25%** (default), **50%**, **75%** or **100%**.
The highlighted button shows the current reserve. Choosing another reserve refreshes
the preview and stops Auto. Clicking the selected button leaves Auto alone.
Click **Auto OFF** at the top right to start. The switch moves right and reads **Auto ON**.
All pages capture the mouse. Press **Esc** to close Workshop and resume character control.
**Option+Backslash** also toggles Auto.
Each material box shows the unlocked total in the selected base's accessible
storage. The smaller Auto count shows how much remains available after each
box's reserve. Both counts exclude your backpack and materials already in forges.
While Forges is open, these counts, melt times, fuel and proposed loads refresh every second,
even with Auto off. The preview leaves the station queues and storage alone.
Workshop keeps your page selected while it still has forges.

Every two seconds, Workshop checks the forges and storage within the selected radius. Closing
Workshop keeps automation running. In local mode, walking away stops new transfers to out-of-range
forges. Returning resumes them. An open game window or a paused game suspends transfers.
If another player joins, the world changes, the reserve changes, new code loads or an
update fails, start again with **Option+Backslash**.

Only unlocked storage slots supply plain raw materials, coal and wood. Workshop uses
coal first, then wood, crediting the burn time already in each forge. It skips busy forges,
forges by water and forges holding other inputs. With no usable fuel the proposed load
stays in the box. With partial fuel it can start and wait for more. It can relight a
manually extinguished forge while material remains. Stop automation before manual work.
Avoid running Nearby Storage forge actions at the same time.

Click **Auto ON** to stop transfers. Existing loads stay in place.
Outside saved bases, Nearby Auto turns off only the forges it lit during
the current run, while they are idle and in range.

## Idle stations

Workshop turns off player-placed fuel-burning stations after 10 idle seconds
at each saved base. This includes fires you light by hand, even with forge
Auto off. To leave fires burning, open **Bases**, select the base, switch
**Turn off idle stations after 10 seconds** to **OFF** and click **Save changes**.
New and existing bases default to ON. If bases overlap, OFF wins.

A campfire or chemistry station must have an empty crafting queue. A forge
must also have empty smelting inputs. Using a station or starting work resets
its timer. Workshop checks loaded stations once a second during solo play.
It does not keep distant chunks loaded for this check. When you return to an
unloaded base, idle stations get a fresh 10 seconds.

## Named bases

1. Stand at the centre of a base. Open **Bases**. If you are editing a saved
   base, click **New base**. Enter a unique name and choose a radius.
   Click **Pin base here**.
2. Select a location on the left to rename it, change its radius or manage
   its forges. Each saved base keeps its own reserve. Auto starts off each
   session. You can run it at several bases at once.
3. In **Craft**, select an order and click its location above the details.
   Each row shows the estimated time and inputs, or a reason the job cannot
   start. Select a location to assign it, even if you need to fix a shortage.
   **Nearby** uses the area around your player.
4. Choose **Auto** to compare saved bases. With no saved bases it uses Nearby.
   **Fastest** prefers the shortest estimate. Otherwise Workshop prefers fewer
   input units, then the shorter estimate. **As selected** keeps your recipe.
   Times for multistage jobs are estimates and exclude travel and pickup delays.
5. Submit the plan. Each order in **Progress** shows its location. Its ingredient
   jobs and assembly stay there even when you select another base in Forges.

Each location uses the stations and boxes inside its own radius. The backpack
remains available according to **Job ingredients**. The preview counts a shared
slot only once, even when two radii overlap. Automatic location selection runs
in plan order and checks again at submission. A manual assignment never switches
to another location to fill a shortage.

Workshop keeps the relevant chunks active while comparing a plan, viewing
forges, running Auto or tracking work and pickup. It releases idle locations.
A radius up to 15 m requires 9 active chunks. Larger radii require 25. Loading
several bases at once can affect game performance.

Workshop stores names, positions, radii, reserves and idle shutdown settings in the world's
`WorkshopBases.txt`. It imports the previous single pin as **Home Base**.
To move a base, remove it and pin the new location. Finish orders and turn off
Auto before resizing or removing a base. Reassign any proposals before removal.

## Reserve per box

Workshop keeps the selected fraction of one full stack of each material in each box.
The same rule applies separately to coal and wood. At 25%, a box with 1,580 iron
and a stack size of 6,000 can supply 80 iron across all forges and future passes.
A box with 900 supplies none. Adding more iron makes the surplus available again.
Locked stacks count toward the reserve and stay untouched. At 100%, Workshop keeps
one stack and uses the excess. At 0%, it can use every eligible item.

### Small batches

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

The plan shows the extra fuel needed for smelting and crafting as equivalent
amounts of wood or coal, rounded up per forge. Compare those figures with the
unlocked fuel above the reserve. The preview assumes enough fuel for the full load.

## Download Workshop

Open [Workshop releases](https://github.com/svetzal/7dtd-workshop/releases). Download
`Workshop-<version>.zip` from the release assets.
Quit the game and extract the ZIP into `Mods`. Check that the manifest is at
`Mods/Workshop/ModInfo.xml`.

## Build a distribution ZIP

Record changes under **Unreleased** in the [changelog](CHANGELOG.md).
Before a release, set the version in `ModInfo.xml` and move the changes under
a heading such as `## [0.13.0] - 2026-12-29`. Keep an empty Unreleased heading
above it. Commit and push to `main`, then push the matching tag (for example,
`git tag -a v0.13.0 -m "Workshop 0.13.0"` and `git push origin v0.13.0`).
After the build passes, GitHub publishes that entry with the verified ZIP.
Pushes to `main` and manual runs produce test artifacts only. The workflow
runs the .NET tests and compiles against the 7 Days to Die 3.5 dedicated server
assemblies downloaded from Steam. The ZIP contains only the Workshop loader,
planner, manifest, window patch, localization file and MIT license. The Mac integration checks
below still require the installed game.

To build the same package locally with the Mac game references, run these commands.

```sh
dotnet run --project tests -c Release
dotnet build Workshop.csproj -c Release
python3 package.py
```

Find the ZIP in `dist/`.

## Build and install

Use the .NET 8 SDK and the Steam installation on this Mac. Quit the game for the
first install or when changing the loader, UI XML, localization or manifest. Run `./install.sh` to test,
build and install. For another installation, set `GameDir` to the directory containing
`7DaysToDie.app`. To uninstall, quit and move the Workshop directory out of Mods.

### Update during play

1. Edit the planner, survey or window in `src/`. Run `./install.sh` while playing.
2. In the open overlay, press **Option+Down**. If closed, press **Option+J**.
3. Check the loaded version at the right of the header, after Auto. The suffix
   `+r1` counts successful code loads in this session. Forges shows chunk
   coverage for a saved base instead of the counter. A refresh keeps the selected reserve and tab index, and
   returns to the first row. An identical build only refreshes the snapshot.

The loader in `host/` owns the game callbacks, keyboard controls and view contract.
It calls the current view's background update during active solo play. The reloadable
code owns pickup timing and delivery. The loader reads `WorkshopPlans.bytes` on demand. The installer replaces
that file atomically. Install only trusted builds, since the code runs inside the game.
A failed load or scan leaves the prior snapshot marked stale. Correct the build and
refresh again. On a first-load failure, check the game log and retry with Option+Down.
A successful scan does not guarantee that a changed renderer will draw correctly.

Mono retains loaded code until exit. Restart after a long series of changes if memory
use grows. Set the Workshop release in `ModInfo.xml` using semantic versioning
(`major.minor.patch`). The planner build reads that version. A version bump alone
can load during play. The game updates its mod listing on restart. Other manifest
changes and changes to the loader, contract or startup hooks require a restart. This workflow does not reload other mods.

### Verify hot reload outside the game

Run `./integration/check.sh` on the Mac with the command line developer tools and
Rosetta available. It starts the game's bundled Intel Mono runtime in a separate process,
loads two builds with the same assembly name, checks failure recovery and instantiates
the production view. A separate check uses the game's stack and grid types with a
small in-memory item registry and a stand-in for Unity's profiler marker. It checks
transfers and rollback. The checks do not launch Unity or open a save.

## In-game checks

1. Open Workshop and verify that Craft plan has both the base and submission controls.
2. Select Forges under Crafting. Press Right four times and check Inventory, Bases, Settings and the return to Forges.
3. Add crushed sand with the recipe hammer. Check the proposed split across nearby cement mixers.
   Submit the plan and compare Progress with the mixer queues. Close Workshop,
   reopen it and check that the counts advance. Check the backpack after the last craft finishes.
4. Use a long craft plan to check paging. Check that opening inventory closes
   the overlay. Compare stack counts and queues before and after scanning an idle base.
5. Check that the frame is centred and the reserve, Auto, pin and submit buttons
   respond within their visible edges. Watch a burning forge with Auto off. Check that
   fuel and melt times decrease without pressing **Option+Down**. Turn Auto on and
   watch the next load appear. Compare the forge plan with every forge in range. Check that Small batches leaves loaded slots alone.
   Cycle the reserve and verify that only surplus items are available. Compare the estimate with a timed melt under uninterrupted
   burning. Confirm that refreshing the preview leaves inventory and ignition unchanged.
6. Check the latest game log for `[Workshop]` and any scan errors.
7. With the overlay open, change a visible label in `src/Overlay.cs`, run `./install.sh`
   and refresh. Check the new label and revision. Refresh again without rebuilding
   and check that the revision stays the same. Restore the label, reinstall and refresh.
8. In a disposable solo world, test a cold empty forge with iron, clay and no fuel.
   Start automation. Check that nothing moves. Add coal or wood above the reserve, close the box and
   check for ignition and corresponding withdrawals. Check locked stacks and compare
   raw counts plus smelted units by weight. Walk out of range until the batch ends.
   Return and check that loading resumes. Stop automation and check that it stays off.
9. Check the Auto switch with the mouse and shortcut. Confirm that the switch,
   header and actual transfers agree. Check that clicking does not attack or turn
   the camera. Switch tabs and check that the camera stays still. Close each page with Esc
   and check that camera control returns without pausing. Press Esc again to pause. Check that Option+J still works.
10. Put raw meat in an unlocked backpack slot and fuel in a campfire. Submit charred
    meat with no meat in storage. Check delivery with Workshop closed. Repeat with
    a full pack and make room to check the retry. Pin the base, leave its radius
    and compare At base and Remote. Check the saved options after restarting.
11. With a cooking pot at a campfire and a chemistry station nearby, add two
    campfire paint crafts. Compare As selected and Fewer inputs. Queue work at
    the chemistry station and check the Fastest estimate. Verify that the tray
    or backpack receives exactly 500 paint.
12. Below Medical level 5, plan ten First Aid Bandages with 40 Aloe Leaves and
    100 Cloth Fragments. Check the skill level, Medical Journal hint and both
    ingredient branches. Submit and verify that stock and queues stay unchanged.
    Raise Medical to 5 and refresh. With backpack ingredients and automatic
    pickup enabled, check for Ingredients first. Submit once. Check Progress
    for ten cream and ten bandages, followed by ten First Aid Bandages.
    Confirm that only one final batch enters the workbench queues.

## License

Workshop is available under the [MIT License](LICENSE). The license covers
Workshop's original code and documentation. Game assets shown in screenshots
belong to their respective owners.
