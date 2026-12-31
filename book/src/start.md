# Getting started

Workshop organizes storage, prepares loadouts, distributes crafting jobs and runs player-placed forges in 7 Days to Die 3.5 (b16).
It has no dependency on Nearby Storage. Both mods can stay installed.

## Install Workshop

Use the same [Workshop release ZIP](https://github.com/svetzal/7dtd-workshop/releases) on all three platforms. Choose the ZIP under **Assets** for your game version. The source archives require a build.

| Platform | In-game testing | Default Mods folder |
| --- | --- | --- |
| Windows | Expected to work, unverified | `%APPDATA%\7DaysToDie\Mods` |
| Linux | Expected to work, unverified | `~/.local/share/7DaysToDie/Mods` |
| macOS | Tested in solo play | `~/Library/Application Support/7DaysToDie/Mods` |

Quit the game before installing or updating Workshop.

- **For a new installation**, use the [user data location](https://community.thefunpimps.com/threads/so-about-that-harmony-mod-and-the-new-mod-folder-location.36794/) in the table. Paste the path into File Explorer on Windows, your file manager's location bar on Linux, or **Go > Go to Folder** in Finder on macOS. If you set `-UserDataFolder`, use the `Mods` folder there instead. Create `Mods` if it is missing.
- **For an update**, open the `Mods` folder that already contains Workshop, even if it is in the Steam game folder. Move the old `Workshop` folder out of `Mods` first. Keep only one installed copy.

Extract the ZIP into that `Mods` folder. Check for `Mods/Workshop/ModInfo.xml`.
If you see `Workshop/Workshop`, move the inner folder up one level.

Start a solo world with Easy Anti-Cheat off. Close other windows and press **Alt+J**. Press **Esc** to return to the game.

On macOS, use **Option** wherever this guide says **Alt**. For example, press **Option+J** to open Workshop.

To uninstall, quit the game and remove only the `Workshop` folder from `Mods`.

## Try your first stash

Stand beside a storage box you own. Leave a partial stack of wood in the box and carry some wood in an unlocked backpack slot.

1. Open **Inventory > Stash**. Check the base and **From Backpack**.
2. Find Wood. Compare **Held** with **Moving** and check the destination. Review the other pages too. Apply covers all pages in the current filter.
3. Choose **Apply stash**. The receipt shows where each stack went.

[Pin your first base](bases.md) to keep using its location after you walk away. [Save a loadout](loadouts.md) to keep supplies in your backpack.

## Read the Home panel

![Home showing the Hunting loadout ready, one planned job and one active order](images/home.png)

*Workshop v0.26.0. Hunting has both supplies ready. Select Plan to review the draft or Progress to follow the active order.*

Workshop opens on **Home** unless you have a draft, in which case it opens
**Crafting > Plan**. Home refreshes once per second. It counts submitted
orders across all bases once each, including orders waiting for ingredients.
The workstation counts cover the selected base only.

**Prepare** opens the active loadout preview. Check what you carry now,
then review the proposed moves and crafting before you apply them. A queued
item counts toward readiness only when it reaches your backpack or its saved
toolbelt slot. You can also open Prepare from backpack Stash and Restock.

Use **Bases > Locations** to select a base. **Workstations** shows its
player-placed stations and refreshes once per second. Check queue time, fuel
and the idle shutoff policy. A red row means work is waiting with the fire
off. Stations in use hide their queue details.

## What do you want to do?

- [Unload loot and restock](stash.md) or [find an item](find.md).
- [Organize boxes](storage.md) and [prepare for a trip](loadouts.md).
- [Craft a batch](crafting.md), [check its progress](progress.md) or [run your forges](forges.md).
- [Diagnose a warning](help.md) or [look up a shortcut](reference.md).
