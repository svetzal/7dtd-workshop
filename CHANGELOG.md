# Changelog

Workshop follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Carry multiple tools of the same type. Choose individual tools or set a quantity
  and let Workshop select the highest quality, then the least worn.
- Save equipment such as an Auger in **Loadouts > Supplies > Find / add...**.
  Workshop keeps the selected tool during Stash and can upgrade and repair it.
- If a loadout changes before you apply it, Workshop shows the updated preview
  and waits for you to confirm it again.

- **Apply loadout** shows what you restocked and what you queued. Select **View details**
  to see remaining shortages and crafting problems.

## [0.33.0] - 2026-12-31

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- In **Progress**, review the extra ingredients a stopped order needs. Select **Craft extra + resume** to continue the same order.
- Workshop protects stock for later crafting stages from other orders at the same base.
- Loadout supplies share ingredients in preview. Smaller batches can include ingredient jobs.
  If hand crafting fails, you can also see why the workstation could not start.
- **Loadouts > Supplies** shows only saved items. Select **Remove** to clear a target or
  **Find / add...** to search saved items, your backpack and storage.
- Select **Pin to box...** in Stash to change a proposed destination before you apply the transfer.
  Your choice replaces the pins for that item type in accessible regular boxes.
- Select a **Carry** quantity in **Loadouts > Supplies** to switch to **Up to**.
  Stash deposits the excess. Workshop leaves smaller amounts alone.

### Fixed

- Press **Esc** once to close Workshop while typing in a search, name or quantity field.

## [0.32.0] - 2026-12-31

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Select **Pin my first base** on Home to save your first location.
- Stash can now use an empty box for general storage. Select **Use this box**
  or **Choose a box...** and check the new preview before you apply the transfer.
- Loadouts and Restock can use your personal crafting queue for supplies you can make by hand.
  Check the preview for the quantity and ingredient costs.
- **Home**, **Crafting > Progress** and **Manage > Workstations** show the player's crafting queue.
  Craft plans can use **Player** for hand recipes when a workstation cannot take the order.

### Changed

- With **Upgrade + repair** on, saved tools at 50% wear or more count toward loadout gaps.
  If a repair is all that remains, the preview explains what blocks it.
- Stash now puts spare weapons, tools and armour away without a pin or category rule.
  Lock a slot to keep gear outside your active loadout.
- Workshop can queue a smaller batch when supplies run short. Your Carry target stays the same for the next trip.
- Missing toolbelt items no longer prevent other refills. Workshop repairs saved gear and replacements at 50% wear or more.

## [0.31.0] - 2026-12-31

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- If Stash shows No matching storage, select Pin to box... to choose a destination.
  Check the new preview before you select Apply stash.
- The Stash receipt shows how many slots you freed in your backpack and vehicle.
  The immediate Stash shortcut reports freed backpack slots too.

### Changed

- Open Stash loot, Restock supplies or Find an item directly from Home.
  Check your loadout under Your next trip. If an order stops, select Review order to see what needs attention.
- Pickup warnings now use the workstation label Output. The manual pickup setting is now Leave in Output.
- The [player guide](https://vetzal.ca/7dtd-workshop/) shows how to stash your first haul,
  choose a box for an Engine, unload a vehicle and resume a stopped order.

## [0.30.0] - 2026-12-30

### Changed

- Choose a loadout on Home and check the next order or its blocker. Open
  Stash, Restock and Find from Home. Manage groups Storage, Organize,
  Loadouts, Bases and Workstations.
- Stash and Restock group the preview by outcome. Expand Keeping to check
  protected items. Use Change options to select a base, vehicle or category.
- Storage lists boxes with occupied slots and accepted categories. Select a
  box to see its contents or choose Store here to pin an item.
- Carry sets loadout quantities. Allow new stacks and Existing stacks only
  describe stash behaviour. Auto-load controls forge loading.
- The player guide shows the revised panels in 22 in-game screenshots.

## [0.29.0] - 2026-12-30

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Press **Alt+P** to prepare the active loadout. Choose Preview or Immediate
  in Settings > Shortcuts. Vehicle unloading and permission to spend
  materials during Immediate Prepare are separate options.
- Home tracks the latest preparation that queued supplies. Workshop reports
  estimated time, station problems, pickup delays and readiness.
  **Stop tracking** leaves the orders running.
- Choose **Backpack + vehicle** in the Stash source picker to unload both
  in one transfer. The preview identifies each source and shares box space
  between them. Backpack items get first use of available space.

### Changed

- The player guide now starts each feature with a situation you can run
  into during play. For example, Run your forges explains how Auto turns
  stored Iron into smelted stock and when to order Forged Iron.
- Updated 21 guide screenshots, including combined vehicle Stash, the
  Prepare preview, the expedition countdown and shortcut settings.

## [0.27.0] - 2026-12-30

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Choose Preview or Immediate separately for Stash and Restock under
  **Settings > Shortcuts**. Both default to Preview. Hold Shift with either
  shortcut to preview a transfer even in Immediate mode.
- Immediate transfers use the backpack and all categories at the selected
  base. A brief message reports the result. Immediate Restock uses existing
  stock unless both the shortcut and active loadout allow crafting.

### Changed

- The [player guide](https://vetzal.ca/7dtd-workshop/reference.html#backpack-shortcuts)
  explains how to use the shortcuts and preview an occasional transfer.
- Quit the game and replace the full Workshop folder to update the loader.

## [0.26.0] - 2026-12-30

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Open **Inventory > Organize** to preview moves between boxes at a base.
  Workshop combines partial stacks and routes items by pin or category.
  Filter by category and review the source and destination slots before
  applying the moves.
- Developers can use the separate F8 capture add-on to compare 18 examples
  across all five Workshop sections. The player ZIP excludes the add-on.

### Changed

- The [player guide](https://vetzal.ca/7dtd-workshop/) now follows a Repair
  Kit order through a Water shortage, a ready plan and crafting progress.
  New screenshots also cover inventory, base management, forges and settings.
- The guide lists installation paths and testing status for Windows, Linux
  and macOS. It explains how to use the Option key for Alt shortcuts on Mac.

## [0.25.2] - 2026-12-30

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Read the [Workshop player guide](https://vetzal.ca/7dtd-workshop/) for
  installation, inventory, crafting, base management and troubleshooting.

- Stash spare quality equipment in explicitly pinned or category-designated
  boxes. Preserve mods, dyes, durability and ammunition. Keep active loadout
  equipment and locked slots in place. Show the source slot, quality and
  specific reasons for skipped items in the preview.

- Choose preferred boxes for built-in or custom categories under Inventory >
  Storage > Stash rules. Stash tries individual pins first, then category
  boxes, and shows the category in the preview and receipt.

- Search accessible storage under Inventory > Find by item, box, base or
  category. See box coordinates, locked quantities and totals without
  counting boxes twice where bases overlap.

- Open Home to check the active loadout, stopped orders, pending automatic
  pickups and paused stations. An existing draft still opens Plan.
- Select Prepare on Home or in backpack transfers to review missing supplies
  and toolbelt slots before applying the loadout.

- Browse box contents, backpack items, pins and remembered items separately.
  Pin all eligible contents or just the selected category across pages.
- Filter Stash, Restock, Storage and Loadout Supplies by category. Assign
  items to custom categories in each world. Stash and Restock act only on
  the selected category.

- Keep drafts, unfinished orders, ingredient steps and pending deliveries
  across world restarts and Workshop updates. Progress flags queue or tray
  mismatches for review before continuing.

- View workstations at the selected base with live activity, queue time,
  fuel and idle shutoff. Progress shows the number of active orders.

- Browse Inventory boxes, bases, loadouts and vehicles in both directions
  with arrows or the mouse wheel. Click a name to search the grid. Storage
  shows up to 24 boxes per page and remembers the last selection at each base.

- Edit saved stack quantities in Loadouts > Toolbelt without recapturing the belt.

- Create named loadouts from the backpack or locked slots and capture
  toolbelt positions. Keep targets control backpack Stash and Restock.
- Preview equipment changes, mod and dye transfers and repair costs before
  applying a loadout. Turn off upgrades for individual loadouts.
- Queue missing stackable supplies from Apply loadout or backpack Restock.
  Set Craft missing per loadout. Automatic delivery fills saved toolbelt
  slots. Workshop now shows Building Block in place of the shape helper name.

- Preview and apply Stash and Restock from Inventory. Choose your backpack or
  a nearby owned vehicle. Configure shortcuts, overflow storage and optional
  remote transfers in Inventory options.
- Expand matching stacks into free slots. Pin preferred boxes and remember
  empty locations for a configurable number of game days.
- Turn off idle fuel-burning stations after 10 seconds, even with forge Auto
  off. This defaults to ON for each saved base. Change it in Bases.
- Save multiple named bases with separate radii and forge reserves. Workshop
  imports your existing pin as Home Base.
- Compare availability and estimated times by location in Craft. Assign a
  different base to each order or let Auto choose a saved base.
- Follow each order's location in Progress. Workshop keeps its ingredient
  jobs at the same base and releases idle bases.

### Changed

- Group Plan, Progress and Forges under Crafting. Move inventory options
  and shortcuts into Settings. Switching sections remembers the last panel.
- Open Progress when the whole plan queues. Keep Plan open for failed jobs.

- Explain how pins affect Stash and backpack Restock on the Storage panel.
- Show pinned box names and coordinates in Storage, including pins in other
  accessible boxes. Pin here and Forget here affect the selected box.
- Storage pins now select preferred boxes only. Without a loadout, Restock
  tops up existing stacks. Set Keep in Loadout Supplies to refill from zero,
  including loose mods. Existing pins and loadouts stay in place.

- Move Settings to the right end of the tab bar. Arrow keys follow the same order.
- Use white headings, grey hints and outlined buttons across Workshop panels.
  Hide New base while the form is open to prevent accidental resets.

- Show a receipt with container coordinates and quantities after a transfer.
  Stash explains its routing. Nearby now directs players to save a base
  before using remote inventory access.
- Forges shows unlocked materials in the selected base and the amount Auto
  can use after reserves. Each forge row still shows its proposed loads.

### Fixed

- Draw item icons with the game's sprite material on a dark background
  across Workshop panels.

- Stash engines and car batteries in separate free slots. Other single-slot
  items can now use explicit pins or category rules. Top up explains why
  a free slot is needed.

- Show loose mods in Storage so you can pin, stash and restock them.

- Stash combines split stacks of loadout supplies in unlocked backpack slots.

- The hosted build explicitly references the game's XML assembly.

## [0.13.0] - 2026-12-29

First tagged release of Workshop for 7 Days to Die 3.5 (b16). Download
`Workshop-0.13.0.zip` and extract it into `Mods` with the game closed.

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Plan crafting jobs across nearby workstations. Workshop can make missing
  ingredients, track each order and deliver finished items to your backpack.
- Preview forge loads and automate replenishment with a reserve for each box.
- Workshop now remembers a separate base location for each solo save. Open
  Workshop to restore the pin. Auto stays off until you turn it on.
- The distribution ZIP includes the MIT license.

### Changed

- **Stop base** forgets the saved location. Turning Auto off, changing the
  reserve or reloading the planner keeps the pin.

### Fixed

- Stopping forge automation no longer moves remote crafting scans back to
  your current position.

## Development history

The entries below come from Git history. They describe changes made while
each version was in `ModInfo.xml`. These builds had no release tags.

## [0.12.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- GitHub Actions builds and tests Workshop and packages a versioned ZIP.

### Changed

- The header shows the loaded version after Auto. With no base pinned, it
  also shows the session reload count.

## [0.11.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Edit craft quantities independently of backpack stock. Review ingredients
  and the station split, or remove an individual proposal before submission.
- Track submitted orders in Progress. Expand an order to inspect ingredient
  jobs and individual station queues.
- Choose the scan radius, storage or backpack priority, and local, remote
  or manual pickup. Locked slots stay protected.
- Compare recipes by ingredient count or finish time. Workshop can plan
  missing ingredients recursively and run independent steps in parallel.
- Blocked jobs show their ingredient tree, shortages and unlock requirements.

### Changed

- Show a receipt with container coordinates and quantities after a transfer.
  Stash explains its routing. Nearby now directs players to save a base
  before using remote inventory access.
- Forges refreshes every second while visible. The Workshop window and text
  take up less space.

### Fixed

- Orders wait for a station to become available. You can resume stopped
  orders without repeating completed steps.

## [0.10.0] - 2026-12-29

### Changed

- Workshop opens on Craft and groups the controls under Craft and Forges.

## [0.9.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Pin a base for remote crafting and forge operation during a solo session.

## [0.8.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Submit jobs to nearby station queues and draw ingredients from storage.

### Changed

- Per-box reserves apply only to automatic forge replenishment.

## [0.7.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Preview multiple crafting jobs from the game's recipe panel.

## [0.6.1] - 2026-12-29

### Fixed

- Escape closes Workshop without opening the game menu.

## [0.6.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Keep a reserve in each storage box when loading small forge batches.

### Fixed

- Workshop captures the mouse on every page.

## [0.5.2] - 2026-12-29

### Changed

- Choose a forge strategy beside the Auto switch.

## [0.5.1] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Toggle forge automation with the mouse as well as the keyboard.

## [0.5.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Automatically replenish nearby forges in solo play using available fuel.
- Balance small batches against each forge's reserves and log transfers.

## [0.4.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Reload the diagnostics overlay without restarting the game.

## [0.3.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Preview short smelting batches for six materials across free forge slots.

## [0.2.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Preview iron, clay and fuel allocations at selectable stack targets.

## [0.1.0] - 2026-12-29

### Added

- Select several item types in Stash, check the destination and save one rule
  before moving anything. Select all unmatched items to give them the same home.
- Type supply and toolbelt quantities. Choose **Carry** or **Up to** side by side
  for stackable supplies. Undo the last supply removal.
- Review revised Organize moves when storage changes. Previous destinations
  appear crossed out. Discard unsaved base edits and clear picker searches.

- Inspect nearby storage, workstation recipes and fuel estimates in a
  read-only overlay.
