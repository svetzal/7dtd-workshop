# Getting started

You get back to base with a full backpack, no bandages and several boxes to search.
Workshop uses your storage rules and saved loadout to put loot away and pack for the next trip.
If supplies run short, it can make missing ingredients and share work across your stations.

This guide covers solo play in 7 Days to Die 3.5 (b16).
Each screenshot shows the build used to capture it. The version at the top of the page identifies the release this guide covers.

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

Workshop opens on **Home**. If you have a draft, it opens **Crafting > Plan** instead. Select **Home** to return.

- **Stash loot** previews what you can put away.
- **Restock supplies** shows what you can take from storage.
- **Find an item** shows which boxes hold it.

You can use all three before you save a base or loadout. Open **Manage** to change your boxes, loadouts or bases.

![Home with Stash loot, Restock supplies and Find an item above the first loadout prompt](images/first-home.png)

*Workshop v0.30.0+r1. Nearby uses the area around you. Select Stash loot to see where your items will go.*

## Start with one empty box

Stand beside your box. **Nearby** works without a saved base.
To save this location, select **Pin my first base** on **Home**.
Enter a name. Check the radius. Select **Pin base here**.

Lock the backpack slots you want to keep before you stash.

1. Select **Stash loot** on **Home**.
2. Select **Use this box** for general storage. If several boxes have room, select **Choose a box...**. Select one box.
3. Check the new preview on every page. Select **Apply stash**.

The box now takes [loot without a destination](stash.md#general-storage).
You can still pin individual items to other boxes.

## Stash into a box that already holds Wood

You need room for more loot. Stash can put Wood in a box that already holds Wood.

Stand beside a box that contains Wood. Carry Wood in an unlocked backpack slot.
In this example, the box holds 200 Wood and the unlocked slot holds 30.
If you want to keep some Wood, put five more in a locked slot.

<!-- journey first_haul review_haul -->

1. Open **Home > Stash loot**. Check that **Backpack** and **Nearby** are selected.
2. Look under **Moving** for 30 Wood and the name of your box.
3. If you locked a slot, expand **Keeping**. Check that the five Wood will stay with you.

![Stash moves 30 Wood to Materials and leaves five Wood in a locked slot](images/first-keeping.png)

*Workshop v0.33.0+r1. The locked stack stays in your backpack. **Pin to box...** changes the destination of the other stack.*

**Apply stash** moves eligible items on every page of the selected category, including collapsed groups.
Check the other moves first.

<!-- journey first_haul stash -->

Select **Apply stash**. Check the quantity under **Moved** and the box name under **Destination**.

![Stash receipt showing 30 Wood sent to Materials and one backpack slot freed](images/first-receipt.png)

*Workshop v0.30.0+r1. The bottom line tells you how much space you gained. The box now holds 230 Wood.*

If an item has no destination, [choose a box for it](stash.md#give-an-engine-a-home).

[Pin your first base](bases.md) to keep using its location after you walk away. [Save a loadout](loadouts.md) to keep supplies in your backpack.

## Before you leave base

Check **Your next trip** on **Home**. Select **Save my first loadout** to [save what you carry](loadouts.md#save-a-loadout).
If you already have a loadout, select its name to switch. Your selection changes Stash and Restock targets immediately.

Select **Prepare** to preview missing supplies and toolbelt changes. A queued item counts toward readiness only when you receive it.

Home shows stopped orders first. Select **Review order** to [check the problem](progress.md#when-an-order-stops).
Select **Progress** to follow an order. The bar includes work on ingredients.
If you also have a draft, [Craft plan](images/home.png) opens it without interrupting the order.

The base name and radius at the top apply to **Workstations**. Orders can come from any base.
If work is waiting at an unlit station, select **Workstations** to find it.
Open that workstation, check **Fuel** and select **Turn On**.

## What do you want to do?

- [Prepare for your next trip](loadouts.md#prepare-with-one-shortcut) with **Alt+P**.
- [Unload your backpack and vehicle together](stash.md#unload-your-backpack-and-a-vehicle-together).
- [Restock supplies](stash.md#preview-a-transfer) or [find an item](find.md).
- [Resume a stopped Repair Kit order](progress.md#finish-a-stopped-repair-kit-order).
- [Organize boxes](storage.md) or [save a base](bases.md).
- [Craft a batch](crafting.md), [check its progress](progress.md) or [run your forges](forges.md).
- [Diagnose a warning](help.md) or [look up a shortcut](reference.md).
