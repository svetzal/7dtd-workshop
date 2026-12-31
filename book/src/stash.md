# Unload loot and restock

Open **Inventory** and choose **Stash** to put items away or **Restock** to fill
existing stacks or meet your active loadout's Keep quantities. Both buttons show a preview. Click **Apply stash** or
**Apply restock** to move items. If a transfer changes during the preview,
Workshop shows a new preview for you to review. It leaves items that do not fit
at their source. After the transfer, check the receipt for the box coordinates
and quantities. Stash shows why it chose each box. A pin takes priority even
if Restock just emptied a different box. Click **New preview** to continue.

![Stash keeps locked ammunition and Hunting supplies and sends three bandages to Medical](images/stash.png)

*Workshop v0.26.0. Hunting keeps five of the eight First Aid Bandages. The pin sends the other three to Medical. The Resources rule sends Forged Iron to Materials.*

![Restock preview for Hunting with 22 items coming from three boxes](images/restock.png)

*Workshop v0.26.0. You have two stews and want five. Restock takes three from Kitchen. It also retrieves all ten Repair Kits even though you have none left.*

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
- Stash and Restock leave toolbelt slots and quest items alone. Stash skips
  locked slots. Restock can add to a locked backpack stack. It leaves locked
  container and vehicle slots alone. You can pin loose mods from your backpack
  or a box. Use Expand to stash each in its own slot.
- Engines and car batteries each need a free, unlocked slot. Use **Expand**
  to stash them in a box that holds the same item, a remembered box or a
  destination you set with a pin or category rule. **Overflow** can also
  use the overflow box. Batteries keep their quality and condition.
  Other single-slot items outside the game's Resources group need a pin
  or category rule unless they are loose mods.
- To stash spare weapons, tools or armour with quality, pin the item type or
  assign its category in **Storage > Stash rules**. Expand and Overflow modes
  use one free, unlocked slot per piece in a designated box. Equipment never
  goes to a general overflow box or a remembered location. Top up skips it.
  Stash preserves durability, installed mods, dyes and loaded ammunition.
- The preview shows equipment quality and source slot. Stash keeps equipment
  matching the active loadout's saved toolbelt by type, quality and seed, even
  in vehicle cargo. Lock a slot to keep other gear. Use Loadouts to equip gear.
  Restock handles supplies only.

## Unload your backpack and a vehicle together

1. Park your vehicle within the workshop radius. Get out and close the cargo window.
2. Open **Inventory > Stash** and check the destination base.
3. Click **From Backpack**. Choose **Backpack +** followed by the vehicle name
   and number. Choose the vehicle alone to leave your backpack untouched.
4. Check the source below each held quantity. A category filter applies to
   both sources. Review the totals, then click **Apply stash** once.

Workshop puts backpack items away first. It keeps your loadout quantities
in the backpack and skips locked slots in both inventories. If a box fills
up, the remaining items stay where they were. For example, if a box has
room for ten more Iron and you stash six from your backpack, it can take
four more from the vehicle.

Only nearby vehicles you own can appear. Remote transfers can reach a distant
base, but you must stay near the vehicle. If the vehicle becomes unavailable,
Workshop stops the whole transfer. Return to the vehicle, close its inventory
and click **Refresh** to review the plan again.

**Restock** fills one destination at a time. Click **To Backpack** to choose
a vehicle instead.

## Transfer without opening Workshop

Open **Settings > Shortcuts**. Choose **Immediate** for Stash, Restock or both.
Close Workshop. Press **Alt+K** to stash or **Alt+L** to restock. On macOS,
use **Option** for **Alt**. A short message reports the result.

Hold **Shift** with either shortcut to check the preview first. For example,
press **Alt+Shift+K** to check where your loot will go. Shortcuts use your
backpack and all categories at the selected base. For vehicle cargo or a
single category, open Inventory and choose them in the preview.

See [backpack shortcuts](reference.md#backpack-shortcuts) to allow crafting
during immediate Restock.

## Choose a stash mode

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

[Set up pins and category rules](storage.md) or [choose what to keep](loadouts.md).
