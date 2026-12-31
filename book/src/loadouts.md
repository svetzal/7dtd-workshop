# Prepare for an expedition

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
  restore ordinary Stash and Restock. Vehicle transfers ignore backpack Keep quantities. Active loadout equipment stays protected.
- **Preview loadout** shows the proposed toolbelt, backpack and storage
  changes. **Apply loadout** makes those changes together. If your saved
  equipment is missing or displaced items cannot fit, Workshop blocks the
  exchange. Supply shortages appear in the preview and allow partial refills.

![Hunting supplies with two Vegetable Stew in the backpack and a Keep target of five](images/loadouts.png)

*Workshop v0.26.0. Keep is the total you want to carry. Restock fills the gap between Bag and Keep.*

## Pack for horde night

1. Put your preferred weapons in their toolbelt slots. Put ammunition, food and first aid supplies in the backpack.
2. In Manage, save a loadout named **Horde night** using **From backpack**. Check Supplies for unwanted items and set their Keep quantities to zero.
3. After a supply run, select Horde night before you stash. If you set Keep to 300 rounds and bring back 375, check that only 75 are moving.
4. Open **Home > Prepare**. Review the proposed moves, repairs and crafting costs. Apply the loadout and follow any new jobs in [Progress](progress.md).
5. Check Home again before leaving. Ready means the target quantities and belt positions are satisfied.

## Craft a shortfall

**Craft missing** starts on for each loadout, including existing ones.
Workshop checks available stacks first. Preview shows the proposed craft
quantity and direct ingredient costs. Apply loadout can queue missing
stackable toolbelt items and backpack supplies. Apply restock does this for
backpack Keep quantities only. Turn the option off to use existing stock only.

The [Immediate Restock shortcut](reference.md#backpack-shortcuts) also requires
separate permission to craft. It uses existing stock by default.

For example, if slot 10 needs 141 Building Blocks and you have 138 with none
in storage, Workshop offers to make three for six wood. Check **Progress**
for the order and any ingredient jobs. Workshop checks each job again after
moving items. If jobs compete for materials or queue space, earlier jobs
can start while later ones report a shortage. Inventory moves still stand.

After automatic delivery, Workshop tops up the saved toolbelt slot if the
same loadout is active, crafting is enabled and the slot can accept the item.
Keep the backpack and toolbelt slots unlocked. With **Leave in tray**, collect
the items and apply the loadout again.

![Hunting toolbelt with a quality 4 rifle in slot 1 and five First Aid Bandages in slot 4](images/toolbelt.png)

*Workshop v0.26.0. Use the quantity buttons on slot 4 to change the bandages on your belt. Your backpack target stays the same.*

## Upgrade and repair gear

**Upgrade + repair** starts on for each new loadout. Workshop looks for
the saved item by type, quality and seed. It can exchange it for a higher
quality item of the same type with empty, compatible mod and cosmetic slots.
The original goes into the replacement's source slot. The active loadout then
remembers the replacement. Workshop skips an upgrade if it cannot transfer
the mods or pay the full repair cost. It checks unlocked storage before
unlocked backpack slots. Repairs happen immediately on Apply using the
game's repair material and amount. They do not run through the crafting queue
or grant repair experience.
