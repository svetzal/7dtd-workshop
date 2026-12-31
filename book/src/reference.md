# Settings and shortcuts

Play locally with Easy Anti-Cheat off and no other players connected.
Close other windows and press **Alt+J**. The game keeps running.
On macOS, use **Option** for every **Alt** shortcut.

| Keys | Action |
| --- | --- |
| Left / Right | Switch between Home, Crafting, Inventory, Bases and Settings |
| Up / Down | Move one page within the current view |
| Alt+Up | On the forge plan, rescan and cycle through reserve percentages |
| Alt+Backslash | On the forge plan, start or stop automatic loading, fuelling and ignition |
| Alt+K / Alt+L | Open the Stash or Restock preview when Workshop is closed |
| Alt+Down | Refresh the current inventory preview or reload Workshop on other tabs |
| Esc or Alt+J | Close Workshop |

![Shortcut settings with Alt+K for Stash and Alt+L for Restock](images/settings-shortcuts.png)

*Workshop v0.26.0. Click a preview shortcut to change its key or turn it off.*

By default the scan uses a 15 m sphere around the player and checks block centres in loaded chunks.
It reads player-placed storage owned by the local player. It skips busy boxes, world loot
and drones. Only Inventory can use explicitly selected vehicle cargo.

Click a section to return to its last panel in this world session. The second
row selects a panel within the section.

| Section | Panels |
| --- | --- |
| Home | Loadout readiness, submitted orders and workstation activity |
| Crafting | Plan, Progress, Forges |
| Inventory | Stash, Restock, Storage, Loadouts, Find, Organize |
| Bases | Locations, Workstations |
| Settings | Crafting, Inventory, Shortcuts |

## Crafting settings

![Crafting settings with a 15 m radius, Storage first, As selected and At base](images/settings-crafting.png)

*Workshop v0.26.0. Storage first controls where ingredients come from. At base controls where you can receive finished items.*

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

## Inventory settings

![Inventory settings with Expand selected and remote transfers off](images/settings-inventory.png)

*Workshop v0.26.0. With Expand, Stash can start another stack in a matching box. Workshop remembers empty locations for seven game days here.*

Choose a [stash mode](stash.md#choose-a-stash-mode), overflow box name and how long Workshop remembers empty boxes. Remote transfers default to off. Configure the Stash and Restock shortcuts under **Settings > Shortcuts**.
