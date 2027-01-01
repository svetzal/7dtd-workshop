# Settings and shortcuts

If you often repeat the same transfer, a shortcut can skip the preview.
If a job uses supplies you meant to carry, change where Workshop looks for ingredients.
Use [Crafting settings](#crafting-settings) for station orders and [Inventory settings](#inventory-settings) for transfers.

Play locally with Easy Anti-Cheat off and no other players connected.
Close other windows and press **Alt+J**. The game keeps running.
On macOS, use **Option** for every **Alt** shortcut.

| Keys | Action |
| --- | --- |
| Left / Right | Switch between Home, Crafting, Manage and Settings |
| Up / Down | Move one page within the current view |
| Alt+Up | On the forge plan, rescan and cycle through reserve percentages |
| Alt+Backslash | On the forge plan, start or stop automatic loading, fuelling and ignition |
| Alt+K / Alt+L | Stash or Restock when Workshop is closed (Preview by default) |
| Alt+Shift+K / Alt+Shift+L | Always preview Stash or Restock |
| Alt+P | Prepare the active loadout while Workshop is closed (Preview by default) |
| Alt+Shift+P | Always preview Prepare |
| Alt+Down | Refresh the current inventory preview or reload Workshop on other tabs |
| Esc or Alt+J | Close Workshop, even while typing in a text field |

If **Progress** fails to open after you submit a plan, the jobs can still be running.
Before you retry, close the inventory and press **Alt+Down** to reload Workshop.
Check **Crafting > Progress** and the station queues. Submit only the jobs that are missing.

## Backpack shortcuts

For toolbelt changes and expedition updates, see [Prepare with one shortcut](loadouts.md#prepare-with-one-shortcut).

In **Settings > Shortcuts**, click the key beside each action to cycle
through the choices or turn it off. Choose a mode for each action separately.

- **Preview** opens the transfer preview. Review the moves and click **Stash** or
  **Restock**. This is the default for both shortcuts.
- **Immediate** moves items and shows a short message. Hold **Shift** with
  the shortcut to open a preview instead, even after changing the key.

![Shortcut settings with separate Preview and Immediate choices for Stash, Restock and Prepare loadout](images/settings-shortcuts.png)

*Workshop v0.34.0+r1. You can skip the Stash preview and still review Prepare before you apply a loadout.*

Stash and Restock start with your backpack, all categories and the selected
base. They follow the same slot locks, storage rules and loadout targets
as the preview. If the base is out of range, move closer, choose
Nearby or enable remote transfers in **Settings > Inventory**.

Immediate Restock uses available stock first. To let it spend ingredients,
turn on **Craft missing supplies on immediate Restock** and **Craft missing**
in your active loadout. This applies only to backpack Carry quantities.
Check **Crafting > Progress** for queued orders. To check ingredient costs
before you commit, use the preview.

If storage takes too long to load, try again. Opening a menu or switching
away from the game cancels a pending transfer.

## Navigation and scanning

By default the scan uses a 15 m sphere around the player and checks block centres in loaded chunks.
It reads player-placed storage owned by the local player. It skips busy boxes, world loot
and drones. Select vehicle cargo in the transfer preview.

Select **Home** to return to your daily tasks. Manage opens Storage. Crafting and Settings remember the last panel you used in this session.

| Section | Panels |
| --- | --- |
| Home | Stash loot, Restock supplies, Find an item |
| Crafting | Plan, Progress, Forges, [Dew collectors](forges.md#run-dew-collectors) |
| Manage | Storage, Organize, Loadouts, Bases, Workstations |
| Settings | Crafting, Inventory, Shortcuts |

## Crafting settings

For example, you may want to keep the food in your backpack while a campfire cooks a batch at Home.
Choose **Storage only** for ingredients. Set **Finished items** separately to decide where you receive the food.

![Crafting settings show Leave in Output, At base and Remote under Finished items](images/settings-crafting.png)

*Workshop v0.34.0+r1. With **At base** selected, Workshop delivers finished items to your backpack when you are in range.*

Workshop saves these choices on this computer across worlds and restarts.

- **Workshop radius** includes workstations and storage within 5 to 30 m in 5 m steps.
  The default is 15 m. This setting applies to Nearby and new bases.
- **Job ingredients** defaults to Storage first. Workshop uses unlocked backpack
  slots for any shortfall. Backpack first reverses that order. Storage only protects
  the whole backpack. The toolbelt is always excluded. Fuel and forge Auto-load use boxes.
- **Recipe preference** defaults to As selected. Fewer inputs minimizes the total
  number of direct ingredient units, including smelted units. It counts each unit
  equally. Fastest minimizes the estimated finish time across the assigned stations,
  including work already queued. Ties use the other measure, then the selected recipe.
- **Finished items** defaults to At base. Each station delivers its finished batch
  to unlocked backpack slots when you are within the scan radius. For a named base, enter that base's radius to collect each stage. Remote also delivers while you are away from a
  pinned base. With **Leave in Output**, open each workstation and collect your items from **Output**.

Delivery runs while Workshop is closed. Delivery pauses when another game window opens, the game pauses or loses focus, or your character dies.

Items that do not fit stay in **Output**.
Workshop retries once per second. Progress shows delivery status by station.
Items with mods or custom metadata stay in **Output**. Workshop saves pending
deliveries with the order, including the loadout name and toolbelt slot targets.

## Inventory settings

If loot stays in your backpack when a stack fills up, **Allow new stacks** lets Stash open another stack.
To reach boxes at a saved base while you travel, enable **Remote transfers**.
This setting does not change where you receive finished crafting orders.

![Inventory settings with a saved Overflow box name and an editable seven-day limit](images/settings-inventory.png)

*Workshop v0.34.0+r1. With Allow new stacks, Stash can start another stack in a matching box. Workshop remembers empty locations for seven game days here.*

Choose a [stash mode](stash.md#choose-a-stash-mode), overflow box name and how long Workshop remembers empty boxes. Remote transfers default to off. Configure the Stash and Restock shortcuts under **Settings > Shortcuts**.
