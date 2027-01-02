# Prepare for an expedition

A mining trip calls for different tools and supplies than horde night.
A loadout saves the quantities you want in your backpack and the position of each item on your toolbelt.
Select the loadout for your next trip. Select **Prepare** on **Home** to preview the changes.

## Save a loadout

Open **Manage > Loadouts**. If you already have a loadout, select **Manage** below its name. Enter a name. Choose **From backpack**, **From locked slots** or **Empty**.
Both capture options record your toolbelt positions, including empty slots.
They save each eligible tool, including multiple tools of the same type.
An empty loadout leaves your toolbelt alone until you capture it in **Manage**.

Use **Manage** to rename, duplicate or delete a loadout.
Workshop saves loadouts in the world's `WorkshopLoadouts.bin` and uses the same selection at every base.

## Update supplies from your backpack

You changed what you carry for base repairs. You want to save those changes without replacing your toolbelt or resetting your targets.

1. Open **Manage > Loadouts** and select the loadout. Select **Update from backpack**.
   You can also start from **Home > Restock** with **Backpack** as the destination and options hidden.
2. Review **Remove** first. If you used your last bandage, Workshop proposes removing bandages from the loadout.
   Select **Cancel** to leave the loadout unchanged.
3. Check **Add** and **Keep** on every page. Workshop checks all categories, including locked backpack slots.
   It adds new supplies at the total quantity you carry and saves new tools as specific items.
   Existing items keep their quantities, **Carry** or **Up to** rules and equipment choices.
4. Select **Update supplies**. If no eligible supplies remain, the button reads **Remove all supplies**.
   If your backpack changes before you confirm, review the new list and confirm again.

For example, if you carry 22 Cobblestone Rocks and your target is **Carry 500**, the target stays at 500.
Updating supplies changes only the saved loadout. No items move.

![Hunting lists one removal, four additions and two unchanged supplies](images/backpack-update.png)

*Workshop v0.36.0+r1. Check the removal first. If you still want Repair Kits, select **Cancel**.*

## Get ready for another hunt

<!-- journey return_to_hunting save_gear -->

Put your Hunting Rifle in slot 1 and five First Aid Bandages in your backpack.
Save **Hunting** with **From backpack**. Check slot 1 under **Toolbelt**.

<!-- journey return_to_hunting prepare -->

Suppose you use the bandages and move the rifle to slot 2.
Leave five spare bandages in storage.

![Hunting shows three changes, five missing First Aid Bandages and eight matching toolbelt slots](images/hunting-return.png)

*Workshop v0.30.0+r1. The missing bandages count as one change. Moving the rifle back affects two slots.*

1. Select **Hunting** on **Home**. Select **Prepare** to [see all three changes](images/hunting-prepare.png).
2. Check that the preview returns the rifle to slot 1 and replaces the bandages.
3. Check all pages for other moves, crafting costs and repairs before you select **Apply loadout**.
4. Return to **Home**. Check for [Ready, Supplies 1/1 and Belt 10/10](images/hunting-ready.png).

## Switch gear for a different job

You need to repair your base. Your boxes have the building materials, but you lack Lead for turret ammo.

<!-- journey switch_loadout prepare -->

1. Open **Manage > Loadouts**. Select your saved **Base Repair** loadout.
2. Check the proposed moves, repairs and crafting costs on each page.
3. Select **Apply loadout**.

<!-- journey switch_loadout check_pack -->

Check **Restocked** for the amounts Workshop added to your backpack.
For example, you can start repairs with 1,000 Concrete Mix and 500 Cobblestone Rocks
even if you still need ammo.

![Base Repair result shows a Lead shortage for Robotic Turret Ammo above two restocked supplies](images/repair-result.png)

*Workshop v0.34.0+r1. You received the building materials. Select **View details** to check how much ammo you still need.*

The result shows the first two supplies Workshop skipped and the reasons.
For example, if Vegetable Stew needs Murky Water, add it to an unlocked slot and apply again.
Select **View details** to check all missed targets and their causes.
Select **Back to result** to see what moved.
Queued items count only after you receive them. Check **Crafting > Progress** for pending jobs.
Select **Preview loadout** to check your current supplies again.

## Choose what to carry

### Find, add or remove a supply

Open **Manage > Loadouts**. Select your loadout. Select **Supplies**.
The list shows only the items saved in this loadout. You can still filter it by category.

To remove a target, click the trash icon at the right of its row.
This clears the target immediately. The item stays in your backpack until you move it.
Select **Undo removal** to restore the last target and its settings.
Lock the slot first if you want to keep the item on your next Stash.
To delete the whole loadout, select **Manage**, then **Delete loadout**.
Select **Delete this loadout** to confirm or **Cancel** to keep it.

1. Select **Find / add...** and type part of the item name.
   The search includes saved supplies, your backpack and unlocked slots in boxes at the selected base.
2. Select **Edit** to find a saved item or **Add** to start at **Carry 1**.
   Workshop clears the category filter and puts the item first.
3. Click the quantity, type a number and press **Enter**. Use **+** or **−** to adjust by one.
   Workshop saves the target immediately. It moves items only when you apply the loadout or transfer items.

If an item is missing, put one in your backpack and select **Refresh**.
Supplies accepts stackable items, loose mods and equipment with a quality level.

### Pack specialist equipment for a job

You need an Auger for base repairs. Save it in your backpack to keep your usual toolbelt.

<!-- journey pack_specialist choose_gear -->

1. Open **Manage > Loadouts**. Select **Base Repair**, then **Supplies**.
2. Select **Find / add...** and search for Auger.
3. Check the quality, box and slot. Select **Choose** beside the Auger you want.
4. For a spare, select **+**. **Carry 2** includes your chosen Auger and one other Auger.

![Base Repair shows one chosen Auger and an empty backpack count for that tool](images/gear-saved.png)

*Workshop v0.36.0+r1. The Auger is saved in the loadout. Apply the loadout to put it in your backpack.*

If either Auger will do, select **Add / Auger / Any** in step 3.
Workshop prefers higher quality, then less wear. Locked backpack tools count first.
Workshop packs what it can. If a chosen Auger is missing, its place stays reserved.

Select **Carry** to see your choices. Select **Choose** for another specific tool.
The total increases only when you choose more tools than the current target.
**Use any** releases a choice and keeps the total. The trash icon clears the entire target.

If your Auger is on the toolbelt, move it to your backpack and update the saved belt first.

<!-- journey pack_specialist prepare -->

**Upgrade + repair** can replace your tool and spend repair materials.
Turn it off to keep a chosen tool and its current wear. **Any** still selects the best available tools.

1. Select **Preview loadout**. Check the backpack move, toolbelt slots and costs.
2. Select **Apply loadout**.

If the plan changes, Workshop shows the updated preview before it moves items or spends materials.
Review the changes before you select **Apply loadout** again.

<!-- journey pack_specialist check_pack -->

Check **Restocked** for each Auger that moved. Stash keeps the saved tool while this loadout is active.
If the tool is missing, unlock its storage slot and free a backpack slot.
Select **Preview loadout** to try again.

### Set a target or a limit

- Set **Carry** to
  the quantity you want in your backpack, separate from toolbelt assignments.
  For example, with Carry at 300 rounds, Stash deposits 50 of 350 and Restock
  retrieves 150 if you have 150. Stash combines partial stacks of Carry items
  in unlocked backpack slots, even when nothing goes to storage.
  Locked backpack stacks count toward both settings.
- To keep fewer items without a shortage, select **Up to** beside **Carry**.
  The highlighted button shows the active rule. Select **Carry** to refill shortages again.
  For example, set **Up to 20,000** for tokens. If you have 16,265, Workshop leaves them alone.
  If you have 20,265, Stash or **Apply loadout** puts 265 in storage when space permits.
  Restock and **Craft missing** skip items set to **Up to**.
- **Toolbelt** lets you set Carry for each stackable slot, from one item
  to one full stack. Changes save immediately. Choose **Preview loadout**
  and **Apply loadout** to change what you carry. Backpack Carry stays separate.
- Click the loadout name to choose a loadout. Carry targets take effect
  immediately. Stash can deposit unlisted items. Restock only fills
  listed supplies. Pins still give a box priority. Select **No loadout** to
  restore ordinary Stash and Restock. Vehicle transfers ignore backpack Carry quantities. Active loadout equipment stays protected.
- **Preview loadout** shows the proposed toolbelt, backpack and storage
  changes. **Apply loadout** makes those changes together. If a saved tool
  is missing, Workshop keeps the current item in that slot and continues with other supplies.
  Protected slots and insufficient space for displaced items can still block the exchange.

![Hunting supplies with All categories selected and Update from backpack beside Find / add](images/loadouts.png)

*Workshop v0.36.0+r1. You have two Vegetable Stew. Restock can take three more to reach five.*

## Prepare with one shortcut

Use **Prepare loadout** after a loot run to unload and pack for the next trip in one action.

**Prepare loadout** uses your active loadout and selected base. It can rearrange your toolbelt, stash excess items and refill your backpack.
If you lack a saved weapon or space for displaced gear, the exchange stops. A supply shortage still allows a partial refill.

1. Close Workshop.
2. Press **Alt+P** (**Option+P** on Mac). The default shortcut opens the preview.
3. Check the loadout and base. To include cargo, click **Backpack only** and select a nearby vehicle.
4. Check the proposed moves and costs. **Apply loadout** can spend materials if the loadout allows crafting or repairs.
5. Click **Apply loadout**.

![Hunting preview with two Vegetable Stew in the backpack and a target of five](images/prepare.png)

*Workshop v0.36.0+r1. Prepare will take three Vegetable Stew from Kitchen. The backpack will have five and Kitchen will have five left.*

To skip the preview, open **Settings > Shortcuts**. Select **Immediate** beside **Prepare loadout**.
Press **Alt+Shift+P** for a preview at any time while Workshop is closed.

By default, Immediate Prepare skips vehicles and does not spend materials on crafting or repairs.
You can enable each of these options separately.

- **Allow crafting, upgrades and repairs** lets Prepare use the corresponding loadout settings.
- **Unload one nearby vehicle** includes an eligible vehicle you own. If several qualify, nothing moves. Choose one in the preview.

## Follow a preparation

You can leave the panel while Workshop makes your supplies.

When Prepare queues supplies at a workstation, **Home** shows how much crafting time remains.
Workshop sends an initial estimate, then updates at five-minute intervals and at one minute.
Short jobs can finish before the first estimate. The time excludes pickup delays.

![Hunting estimates five minutes left while ten Repair Kits are in progress](images/expedition.png)

*Workshop v0.30.0+r1. The trip estimate rounds up to the next minute. The Repair Kit order has about four minutes and 30 seconds left.*

If a station stops, check **Crafting > Progress**. For a pickup warning, check your delivery setting and free backpack space.
Workshop announces **Ready** when you have the supplies and the toolbelt matches the loadout.
With **Upgrade + repair** on, each saved backpack or toolbelt item must also have more than 50% durability left if it can wear out.

Workshop tracks the latest preparation with queued orders. It restores tracking with unfinished orders when you reopen the world.
Switching loadouts or selecting **Stop tracking** on Home ends the updates. Queued orders keep running.
To silence the messages, turn off **Prepare progress and ready messages** in **Settings > Shortcuts**.

## Pack for horde night

If **Craft missing** is on, applying a loadout can spend ingredients. **Upgrade + repair** can exchange gear and use repair materials.
Check both options before you apply the loadout.

1. Put your preferred weapons in their toolbelt slots.
2. Put ammunition, food and first aid supplies in the backpack.
3. In **Manage > Loadouts**, save a loadout named **Horde night** with **From backpack**.
4. In **Supplies**, click the trash icon for each unwanted target.
5. After a supply run, select Horde night before you stash.
   With Carry at 300 rounds and 375 in your backpack, only 75 should move.
6. Open **Home > Prepare**.
7. Review the proposed moves, repairs and crafting costs.
8. Apply the loadout.
9. Follow any new jobs in [Progress](progress.md).
10. Check Home before you leave. Ready means you have the target quantities and each item in its saved toolbelt slot.

## Craft a shortfall

You want 20 Stone Arrows but have only eight Feathers. Keep **Carry** at 20.
With enough Wood and Small Stones, Workshop can offer eight arrows now.

1. Select **Preview loadout**. Check the quantity, the remaining shortage and the ingredient costs.
2. Select **Apply loadout**. For **Hand craft**, open **Crafting > Progress** and select [**Player**](progress.md#check-your-hand-crafts).
3. After you receive the arrows and gather more supplies, preview the loadout again.
   If you still carry eight arrows, Workshop needs only 12 more.

Workshop tries a workstation first. For recipes you can make by hand, it can use your personal queue without a workbench.
Hand crafts use the game's normal delivery. Apply the loadout again to move those items to saved toolbelt slots.
If the queue is full or already contains that item, wait for it to finish before you retry.

If you carry 1,218 Small Stones and set **Carry** to 2,000, you need 782 more.
With no stones in storage and no forge, Restock shows **Gather 782 more**.
You can mine the stone yourself.

You can make Cobblestone Rocks by hand with Clay Soil and Small Stones.
If the preview reports locked ingredients, unlock only the slots you want to use.
If it reports reserved ingredients, check earlier supplies in the preview and orders in **Crafting > Progress**.
With **Storage only** selected in **Settings > Crafting**, Workshop ignores backpack ingredients.
Select **Backpack first** to use them and refresh the preview.

Concrete Mix and Cobblestone Rocks both need Small Stones. Workshop counts the
stones for earlier supplies before it offers the next batch. Concrete Mix needs
a Cement Mixer.
If Workshop can make some of a supply, it can start a smaller batch even
when it needs to craft an ingredient first.

Workshop keeps the target between trips. Stash alone does not start another batch.

**Craft missing** starts on for each loadout, including existing ones.
Workshop checks available stacks first. Preview shows the proposed craft
quantity and direct ingredient costs. Apply loadout can queue missing
stackable toolbelt items and backpack supplies. Restock does this for
backpack Carry quantities only. Turn the option off to use existing stock only.

The [Immediate Restock shortcut](reference.md#backpack-shortcuts) also requires
separate permission to craft. It uses existing stock by default.

For workstation orders, check **Progress** for the order and any ingredient jobs. Workshop checks each job again after
moving items. If jobs compete for materials or queue space, earlier jobs
can start while later ones report a shortage. Inventory moves still stand.

After automatic delivery, Workshop can top up the saved toolbelt slot.
The same loadout must be active, crafting must be on and the slot must accept the item.
Keep the backpack and toolbelt slots unlocked. With **Leave in Output**, collect
the items from **Output** at the workstation and apply the loadout again.

![Hunting toolbelt with an outlined quantity field set to five First Aid Bandages in slot 4](images/toolbelt.png)

*Workshop v0.36.0+r1. Change the quantity in slot 4 to adjust the bandages on your belt. Your backpack target stays the same.*

## Upgrade and repair gear

You saved a quality 2 axe in slot 1 and found a quality 4 axe of the same type.
You can update that slot without saving the whole belt again, even away from base.

1. Select **Upgrades** on **Home** or in **Preview loadout**. Check the loadout name and slot numbers.
2. If you already equipped the axe in slot 1, select **Update loadout**. No items move.
3. If the new axe is in your backpack, **Equip & save** puts the old axe in its place.
   Workshop moves the mods and dye to the new axe. Both slots must be unlocked.
   The new axe needs empty, compatible mod and dye slots.

**Accept all upgrades** applies every listed change, including those on other pages.
**Back** leaves the suggestions available. **Skip** hides that suggestion for the saved slot.
If you later equip a skipped backpack tool, Workshop offers to save it.

You can still refill supplies while you decide. Workshop keeps a better tool in its saved slot.
It does not change the saved item until you accept. These choices do not spend repair materials.

![Suggested upgrades shows an equipped quality 5 Auger in place of the saved quality 4 Auger](images/belt-upgrades.png)

*Workshop v0.36.0+r1. Select **Update loadout** to save the Auger in slot 1.*

### Automatic upgrades and repairs

**Upgrade + repair** starts on for each new loadout. Workshop looks for
the saved item by type, quality and seed. For matching backpack tools, it prefers the saved mods and dye. It can exchange it for a higher
quality item of the same type with empty, compatible mod and cosmetic slots.
The original goes into the replacement's source slot. The active loadout then
remembers the replacement.

Workshop repairs a saved tool or its replacement at **50% wear or more**.
For example, an axe with 51% durability left needs no repair. At 50% durability, check the repair cost in the preview.
The preview lists worn items first under **Carrying now**. Each one counts as a supply or toolbelt slot to fix.
You can select **Apply loadout** for a repair alone.

If the repair is the only task and you cannot apply it, check the message below the preview.
Unlock the tool or put the required material in an unlocked box at the base. Select **Refresh**.
Turn off **Upgrade + repair** to save your materials and ignore wear.

For automatic toolbelt upgrades, Workshop checks unlocked storage. It skips a replacement if it cannot transfer the mods or pay the full repair cost. Repairs happen immediately on Apply using the
game's repair material and amount. They do not run through the crafting queue
or grant repair experience.
