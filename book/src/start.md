# Getting started

You get back to base with a full backpack, no bandages and several boxes to search.
Workshop uses your storage rules and saved loadout to put loot away and pack for the next trip.
If supplies run short, it can make missing ingredients and share work across your stations.

This guide covers solo play in 7 Days to Die 3.5 (b16).

## Install Workshop

Use the same [Workshop release ZIP](https://github.com/svetzal/7dtd-workshop/releases) on all three platforms. Choose the ZIP under **Assets** for your game version. The source archives require a build.

| Platform | In-game testing | Default Mods folder |
| --- | --- | --- |
| Windows | Expected to work, unverified | `%APPDATA%\7DaysToDie\Mods` |
| Linux | Expected to work, unverified | `~/.local/share/7DaysToDie/Mods` |
| macOS | Tested in solo play | `~/Library/Application Support/7DaysToDie/Mods` |

Quit the game before you install, update or remove Workshop. Keep only one installed copy.

For a new installation, use the [user data location](https://community.thefunpimps.com/threads/so-about-that-harmony-mod-and-the-new-mod-folder-location.36794/) in the table.
If you set `-UserDataFolder`, use the `Mods` folder there instead.

- On Windows, paste the path into File Explorer.
- On Linux, paste the path into your file manager's location bar.
- On macOS, paste the path into Finder's **Go > Go to Folder**.

Create `Mods` if it is missing. For an update, open the folder that already contains Workshop, even in the Steam game folder.
Move the old `Workshop` folder out of `Mods`. To uninstall, stop here.

1. Extract the ZIP into `Mods`.
2. Check for `Mods/Workshop/ModInfo.xml`. If you see `Workshop/Workshop`, move the inner folder up one level.
3. Start a solo world with Easy Anti-Cheat off.
4. Close other windows.
5. Press **Alt+J** to open Workshop. Press **Esc** to return to the game.

On macOS, use **Option** wherever this guide says **Alt**. For example, press **Option+J** to open Workshop.

## Find your way around

Use **Home** for daily tasks. Open **Manage** to change your boxes, loadouts or bases.

## Try your first stash

You need room for more loot. Stash can put Wood in a box that already holds Wood.
You can try this without a saved base or loadout.

Stand beside a box that contains Wood. Carry Wood in an unlocked backpack slot.
In this example, the box holds 200 Wood and the unlocked slot holds 30.
If you want to keep some Wood, put five more in a locked slot.

<!-- journey first_haul review_haul -->

1. Open **Home > Stash**. Check that **Backpack** and **Nearby** are selected.
2. Look under **Moving** for 30 Wood and the name of your box.
3. If you locked a slot, expand **Keeping**. Check that the five Wood will stay with you.

![Stash preview with 30 Wood moving to Materials and five staying in a locked slot](images/first-keeping.png)

*Workshop v0.30.0. Both rows show Wood. The zero under Moving tells you which stack stays.*

**Apply stash** moves eligible items on every page of the selected category, including collapsed groups.
Check the other moves first.

<!-- journey first_haul stash -->

Select **Apply stash**. Check the quantity under **Moved** and the box name under **Destination**.

![Stash receipt showing 30 Wood sent to Materials and one backpack slot freed](images/first-receipt.png)

*Workshop v0.30.0+r1. The bottom line tells you how much space you gained. The box now holds 230 Wood.*

If an item has no destination, [choose a box for it](stash.md#give-an-engine-a-home).

[Pin your first base](bases.md) to keep using its location after you walk away. [Save a loadout](loadouts.md) to keep supplies in your backpack.

## Read the Home panel

Before you leave base, check **Home** for missing gear, stopped orders and stations that need attention.
Select the loadout name to search or use the arrows to switch loadouts. This changes your Stash and Restock targets immediately.
Select **Prepare loadout** to fill gaps in your loadout or **Progress** to investigate a delay.

![Home showing the Hunting loadout ready, one planned job and one active order](images/home.png)

*Workshop v0.30.0. Hunting has both supplies ready. Select Craft plan to review the draft or Progress to follow the active order.*

Workshop opens on **Home** unless you have a draft, in which case it opens
**Crafting > Plan**. Home refreshes once per second. It counts submitted
orders across all bases once each, including orders waiting for ingredients.
The workstation counts cover the selected base only.

**Prepare loadout** opens the active loadout preview. Check what you carry now,
then review the proposed moves and crafting before you apply them. A queued
item counts toward readiness only when it reaches your backpack or its saved
toolbelt slot. To open the same preview from backpack Stash or Restock, choose **Change options**. Select **Prepare loadout**.

Use **Manage > Bases** to select a base. **Workstations** shows its
player-placed stations and refreshes once per second. Check queue time, fuel
and the idle shutoff policy. A red row means work is waiting with the fire
off. Stations in use hide their queue details.

## What do you want to do?

- [Prepare for your next trip](loadouts.md#prepare-with-one-shortcut) with **Alt+P**.
- [Unload loot and restock](stash.md) or [find an item](find.md).
- [Organize boxes](storage.md) or [save a base](bases.md).
- [Craft a batch](crafting.md), [check its progress](progress.md) or [run your forges](forges.md).
- [Diagnose a warning](help.md) or [look up a shortcut](reference.md).
