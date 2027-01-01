# Organize your boxes

If you keep shotgun shells in a hunting box and other rounds in an ammo crate, Stash needs to know the difference.
Give each category a usual destination and pin individual items where you want exceptions.

A **pin** tells Workshop where a particular item belongs. A **stash rule** gives a whole category a destination. **Carry** tells Workshop how many you want to carry.

For example, route ammunition to Ammo, pin shotgun shells to Hunting and set Carry to 30 shells in [Loadouts](loadouts.md). With 42 shells and enough space, Stash keeps 30 and sends 12 to Hunting.

For a new shelter, you can [use one box for general storage](stash.md#general-storage).
Other boxes can take specific items as your base grows.

## Choose a box

Open **Manage > Storage**. Each row shows occupied slots and accepted categories.
A full box can still have room in a partial stack. **No free slots** means the empty slots are locked.

Select a row to open the box. Use **All boxes** to return to the list.
For a large base, select **Find a box** to search up to 24 boxes per page. Named boxes appear alphabetically, followed by unnamed boxes.
Duplicate and unnamed boxes show coordinates. Workshop remembers your last
choice for each base in each save on this device.

![Storage at Home with one free slot each in Armoury and Materials and a full Supplies box](images/boxes.png)

*Workshop v0.30.0. Armoury accepts Ammunition and Armour. Select its row to see what is inside or change the categories.*

Choose a view for the selected box.

- **In box** shows eligible items currently in the box. **Pin all contents**
  pins every unpinned type across all pages. With a category selected,
  **Pin filtered** pins only matching types. The number shows how many pins
  the action will add.
- **Backpack** shows eligible items you carry, including ones pinned elsewhere.
- **Pinned** shows this box's pins, even when the box is empty.
- **Previously stored here** shows empty, unpinned associations until they expire.
- **Accepted categories** lists all categories, including ones absent from the box.

![Materials box with Glue marked Pinned to Materials and Cloth Fragment, Duct Tape and Wood marked In storage](images/storage.png)

*Workshop v0.34.0+r1. Glue is already pinned. Click Pin all contents (3) to pin the other three item types to Materials.*

If Stash cannot find a box, [pin the item in the preview](stash.md#give-an-engine-a-home).
You can also set up pins here before your next trip.

![The Backpack tab for Parts shows Pin here beside Engine](images/engine-choose.png)

*Workshop v0.34.0+r1. Select **Pin here** to send Engines to Parts the next time you stash.*

Click **Pin here** to link an item type to the selected box. The rule saves immediately.
Stash and Restock try
that box first. A pin does not reserve a backpack slot. Items move only
when you apply a transfer.

Each pinned item shows its destination even if your backpack is empty.
For multiple pins, click the arrow beside the destination to see each accessible box. The box selected at the top stays the same.

Backpack Restock checks pinned boxes first, then other accessible storage.
Without a loadout, Restock only tops up stacks you already carry. A pin never adds an item to your loadout.

To replace an item after you run out, set **Carry** in **Loadouts > Supplies**.
For example, pin lock picks to Tools. Set Carry to 10.
If you have none left, Restock looks in Tools first for all 10.
Removing the pin leaves the Carry quantity intact. Vehicles only refill existing stacks.

## Change item categories

If Resources includes too many items to scan, split it into smaller groups such as Metals and Fuel.
You can use those groups to filter a transfer or [route items to different boxes](#route-a-category).

Click **All categories** in Stash, Restock, Storage, Organize or Loadouts > Supplies.
Search the list or use the arrows to change categories. Counts show distinct
item types in the current view. Storage keeps the filter when you switch boxes.

**Stash** and **Restock** include only the selected category
across all pages. The [backpack shortcuts](reference.md#backpack-shortcuts) always start with all categories.
The Supplies filter helps you edit Carry quantities. **Preview loadout** still
checks the entire loadout.

Click the category below an item name to change it. Choose a category or
type a new name in Search and click **Create category**. Choose **Default** to restore
Workshop's classification. A custom category stays available while any
item or stash rule uses it. Workshop saves assignments in
`WorkshopCategories.txt` in the world's save folder.

## Route a category

A category rule gives new loot a destination even if you have never stored that item before.

In **Manage > Storage**, select a box. Open **Accepted categories**. Click
**Route here** beside a category. For example, route Ammunition to Ammo
and pin shotgun shells to a separate box. Stash tries the shotgun shell
pin first. Other ammunition goes straight to Ammo, even on the first
deposit in Allow new stacks mode.

![Armoury accepts Ammunition and Armour. Use as general storage appears below the category list](images/stash-rules.png)

*Workshop v0.34.0+r1. The selected box is Armoury. To send Books here too, click Route here beside Books.*

One box can take several categories. Several boxes can share a category.
The preview and receipt show which category directed each deposit.
**Remove rule here** removes only that box's preference. Existing stacks
and remembered locations still qualify under normal Accepted categories.

Rules apply to future deposits, including vehicle Stash and loadout
exchanges. Changing an item's category changes its preferred destination
on the next Stash. Rules leave Restock, Carry quantities, locked slots and
active loadout equipment alone. Overflow boxes skip category rules. Rules use
the same box identity as pins and live in the world's `WorkshopStashRules.txt`.

## Apply rules to items already in storage

New rules affect future deposits. If items are already scattered across boxes, **Organize** can move them to their assigned boxes.
It also combines partial stacks to free space.

Open **Manage > Organize**. Choose a base. Select a category to limit the
preview and the moves. For example, choose Ammunition to gather loose rounds
without moving tools.

1. Review the item, quantity and box coordinates on each page. The number
   after **#** is the slot in that box.
2. Check the count on the button. For example, **Apply 3 moves** applies all three moves across all pages.
   If storage changed, Workshop moves nothing and updates the preview.
   A crossed-out destination shows the previous box. Review the new moves before you apply them again.
   Select **Cancel** to return to Storage.
3. Review the receipt. Select **New preview** to check for remaining moves.

![Apply 3 moves will combine Wood and route Glue and Wood to Materials](images/organize.png)

*Workshop v0.34.0+r1. Read the moves in order. Workshop combines 30 Wood with 80 in Supplies, then moves all 110 to Materials. The three moves free three slots.*

**Combine** packs compatible partial stacks together in the same box.
**Pinned** moves an item to a box you pinned for it. **Category** uses a Stash
rule when no pin has room. Workshop leaves items without a pin or rule in
their current box. Remembered locations alone never trigger a move.

Organize skips locked slots, quest items, overflow boxes, vehicles and your
personal inventory. If a destination is full, the remainder stays in its
source box. Free a slot and refresh. Workshop does not swap items between
two full boxes.

## How Workshop remembers boxes

Taking the last Repair Kit from a box can leave it empty until your next trip.
Workshop remembers the location so Stash can put new kits back there without a pin.

Click **Forget here** to remove a pin or an empty association for the selected box. If stock remains,
the box still qualifies as a matching destination.

Workshop learns the contents of accessible boxes when Workshop scans them.
The countdown starts when Workshop observes the last stack disappear, including
a manual withdrawal. Putting the item back resets the countdown. Remembered locations without stock
expire after seven game days by default. In **Settings > Inventory**, type a number from 1 to 99 and press **Enter** to change the threshold.
Pins never expire.

Workshop saves associations by block type and position in the world's
`WorkshopStorage.txt`. Renaming a box keeps its history. Destroying a watched
box clears its history. A replacement of the same type at the same coordinates
can inherit history if Workshop missed the destruction. Removing a base clears
its exclusive associations and keeps those shared with other saved bases.
