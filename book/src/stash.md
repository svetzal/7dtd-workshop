# Unload loot and restock

After a supply run, your backpack holds both loot and supplies you need for the next trip.
Stash sorts the loot into boxes. Restock brings supplies back from storage.

With a [loadout](loadouts.md), both actions use the quantity you want to carry.
For example, set **Carry** to 10 Repair Kits. If you return with 14, Stash puts four away.
If you return with six, Restock looks for four more.

## General storage

If your first box is empty, Stash can show **No matching storage** for most of your backpack.
You can give that loot a destination without a pin for each item.

Before you use Stash, lock the slots with supplies or spare gear you want to keep.
For example, Quick Stash can put a new machine gun in your general storage box even if you have never stored one before.

1. Open **Home > Stash loot**. Use **Change options** to select **Allow new stacks** if necessary.
2. Check the box name at the bottom. Select **Use this box**. If several boxes have room, select **Choose a box...**. Select one box.
3. Check the new preview. Workshop saves the rule for future trips immediately.
4. Select **Stash** to move the items. The button shows the total quantity.

If a box becomes unavailable, select **Refresh**. Check the new preview before you try again.
If no box has room, free an unlocked slot in a regular box.

To change this choice, go to **Manage > Storage**. Select the box and open **Accepted categories**.
Select **Stop general storage** or **Use as general storage**. Items already in the box stay there.
Stash can still use matching stacks and remembered locations in that box.

## Change a destination in Stash

Suppose **Moving** shows both arrows and Commando Gloves going to Ammo.
You can send the gloves to Armour without changing where the arrows go.

Saving a rule pins each selected item type to the box for future trips.
It replaces the pins for that item in accessible regular boxes.

1. Click **Select** beside Commando Gloves. You can select several types.
   **Select all unmatched** selects the types that need a box across all pages.
2. Click **Choose a box** and select Armour. Use **Clear** to reset the search.
   **Back** returns to Stash without choosing a box.
   Check the destination and the number of pins you will replace.
   Click **Save rule for 1 type** or **Clear selection** to cancel.
3. Check the new destinations on every page. If Armour fills up, Stash can send the rest elsewhere.
4. Select **Stash** to move the items. The button shows the total quantity.

If no box has room, free a compatible unlocked slot and select **Refresh**.
In **Existing stacks only** mode, the picker lists only boxes with room in a matching stack.

To send all armour to one box, [route the Armour category](storage.md#route-a-category).
Item pins take priority over category rules.

## Preview a transfer

On **Home**, choose **Stash loot** to put items away. Choose **Restock supplies** to fill existing stacks or meet your loadout's Carry quantities.

**Moving** shows the stacks Workshop can transfer or combine.
**Needs attention** shows shortages, partial moves and items without a destination.
Expand **Keeping** to check locked slots and supplies reserved for your loadout.

**Stash** and **Restock** affect every page in the selected category, including collapsed groups.
To limit a transfer, select **Change options** and choose a category. You can also change the base or vehicle here.

1. Check the base and the source or destination.
2. Review the quantities and boxes on each page. If the transfer changes, check the revised preview.
3. Check the button before you click. **Stash** and **Restock** move items.
   **Restock + craft** also spends ingredients. **Queue crafts** starts crafting without a transfer.
   Items that do not fit stay at their source.
4. Check the quantities and boxes on the receipt. Stash shows how many slots you freed in each inventory.
   If you still need space, [choose a box for items with no matching storage](#give-an-engine-a-home).
5. Click **New preview** to continue.

Stash counts a slot as free only when the whole stack leaves it. Combining two partial stacks can free a slot too.

A pin takes priority even if Restock just emptied a different box.

![Stash shows Select beside four proposed moves and two collapsed stacks under Keeping](images/stash.png)

*Workshop v0.34.0+r1. Hunting keeps five First Aid Bandages. The pin sends the other three to Medical.*

![Restock preview for Hunting with 22 items coming from three boxes](images/restock.png)

*Workshop v0.30.0+r1. You have two stews and want five. Restock takes three from Kitchen. It also retrieves all ten Repair Kits even though you have none left.*

## Choose a location

Click a base or vehicle name under **Change options** to open a searchable
grid. The current choice is gold. Click an entry to select it or **Back** to
leave it unchanged. Use the arrows beside a name or scroll over it to step
in either direction. Scrolling over the grid changes pages.

- **Nearby** always follows you. For remote access, stand near your crates
  and click **Nearby / Pin a base** to save the location in this world.
  Use **Manage > Storage** to pin individual items.
- Click **Base** to choose among saved bases and Nearby. The selection also
  controls Forges. Enter the base radius first, or turn on **Remote transfers**
  under **Settings > Inventory**. Remote inventory access defaults to off and
  is separate from crafted item delivery.

## Which items can move?

- Stash and Restock leave toolbelt slots and quest items alone. Stash skips
  locked slots. Restock can add to a locked backpack stack. It leaves locked
  container and vehicle slots alone. You can pin loose mods from your backpack
  or a box. Use Allow new stacks to stash each in its own slot.
- Spare weapons, tools, armour, engines and car batteries each need a free, unlocked slot.
  Select **Allow new stacks**. Stash checks pins, categories, matching items,
  remembered locations and general storage in that order. **Overflow** also
  lets Stash use the overflow box as a last resort.
  **Existing stacks only** skips these items.
  Stash preserves quality, durability, installed mods, dyes and loaded ammunition.
- The preview shows equipment quality and source slot. Stash protects specific
  equipment in the active loadout, even in vehicle cargo. For **Any**, Stash
  keeps the best available tools in your backpack up to the target.
  Locked tools count first. Lock a slot to keep other gear.
  Use **Apply loadout** to retrieve equipment. **Restock** refills quantities only.

## Give an Engine a home

<!-- journey place_engine review_haul -->

You bring back an Engine. Workshop has no matching box for it.
You can pin Engines to a box without leaving Stash.

1. Open **Home > Stash loot**. Find the Engine under **Needs attention**.
2. If you use **Existing stacks only**, open **Change options** and select **Allow new stacks**.

![Engine under Needs attention with No matching storage and a Select button](images/engine-missing.png)

*Workshop v0.34.0+r1. The Engine stays in your backpack until you apply the stash.*

<!-- journey place_engine choose_box -->

3. Click **Select** beside Engine. Click **Choose a box** and select Parts.
   Check that **Destination** shows Parts. Select **Save rule for 1 type**.
   The Engine stays in your backpack.

![Choose a box with Parts available and a reminder that nothing moves yet](images/engine-picker.png)

*Workshop v0.34.0+r1. Select Parts to return to Stash. Check the destination before you save the rule.*

For an Engine, the picker lists regular boxes with a free, unlocked slot.
If none qualify, free a slot and select **Refresh**.

<!-- journey place_engine review_haul -->

4. Check the updated preview. Look for **Parts +1** and **Pinned**. Check the other moves too.

![Stash shows Parts +1, Pinned and the Stash 1 item button](images/engine-review.png)

*Workshop v0.34.0+r1. The pin is saved. The Engine is still in your backpack.*

<!-- journey place_engine stash -->

5. Select **Stash**. Check that the receipt shows one backpack slot freed.

To change the pin later, open **Manage > Storage**. Select Parts, then **Pinned** and **Forget here**.

## Unload your backpack and a vehicle together

If your backpack is full, you can send cargo straight to storage without carrying it through the base.
A combined transfer shares the available space between your backpack and one vehicle.

Only nearby vehicles you own appear. Remote transfers can reach a distant base, but you must stay near the vehicle.
To unload only the vehicle, select its name without **Backpack +**.

<!-- journey unload_vehicle review_haul -->

1. Park within the workshop radius.
2. Get out of the vehicle. Close the cargo window.
3. Open **Home > Stash loot**.
4. Select **Change options** and check the destination base.
5. Click **From Backpack**.
6. Choose **Backpack +** followed by the vehicle name and number.
7. Check the source below each held quantity. The category filter applies to both sources.
8. Review the totals on all pages.

![Combined Stash with Select beside 30 Wood from the backpack and 70 from a Minibike](images/vehicle-stash.png)

*Workshop v0.34.0+r1. Both stacks go to Materials. Expand **Keeping** to see what stays in your backpack.*

<!-- journey unload_vehicle stash -->

Select **Stash** once. Check the receipt for both transfers.
In this example, Materials gets 100 Wood. You free one backpack slot and one vehicle slot.

Workshop unloads the backpack first. It keeps your loadout quantities in the backpack and skips locked slots in both inventories.
Suppose a box has room for ten more Iron. If your backpack supplies six, the box can take four from the vehicle.

If the vehicle becomes unavailable, Workshop stops the whole transfer.
Return to the vehicle. Close its inventory. Click **Refresh** to check the new preview.

**Restock** fills one destination at a time. Select **Change options**. Click **To Backpack** to choose
a vehicle instead.

## Transfer without opening Workshop

If you trust your storage rules, **Immediate** skips the preview and reports the result in the game.

Shortcuts use your backpack and all categories at the selected base.
For vehicle cargo or a single category, select **Change options** in the preview.

In **Settings > Shortcuts**, choose **Immediate** for Stash, Restock or both.
On macOS, use **Option** for **Alt**.
Close Workshop. Press **Alt+K** to stash or **Alt+L** to restock. The Stash message tells you how many backpack slots you freed.

Hold **Shift** with either shortcut to preview the transfer first.
For example, press **Alt+Shift+K** to check where your loot will go.

See [backpack shortcuts](reference.md#backpack-shortcuts) to allow crafting
during immediate Restock.

## Choose a stash mode

When a stack fills up, the stash mode determines where the rest goes. Set the mode in **Settings > Inventory**.
Choose **Existing stacks only** to leave the excess with you, **Allow new stacks** to start new stacks or **Overflow** to use a fallback box.

**Allow new stacks** is the default. Workshop tries boxes in this order.

1. Boxes pinned for the item.
2. Boxes with a rule for the item's category.
3. Other boxes that hold the item. Workshop prefers the box with the most of that item.
4. Remembered boxes.
5. General storage boxes, even if they already hold a matching stack.

A pin or category rule on a general storage box still takes priority.

At each step, Workshop fills matching stacks before it starts new ones.
For example, you stash 2,000 Iron. If 200 fit in an existing stack, Workshop can start another stack with 1,800.

**Existing stacks only** fills partial stacks. **Overflow** uses Allow new stacks first, then
sends leftovers to containers labelled `[Overflow]`. To change that label, edit
**Overflow box name** in **Settings > Inventory** and click **Save name**. Click **Discard** to keep the previous name. Matching ignores case
and surrounding spaces. An overflow box is reserved for Overflow deposits and
does not learn new homes. Restock can draw from it.

[Set up pins and category rules](storage.md) or [choose what to keep](loadouts.md).
