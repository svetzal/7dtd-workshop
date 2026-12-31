# Workshop

Workshop organizes storage, prepares loadouts, distributes crafting jobs and runs player-placed forges in 7 Days to Die 3.5 (b16).

[Player guide](https://vetzal.ca/7dtd-workshop/) · [Releases](https://github.com/svetzal/7dtd-workshop/releases) · [Changelog](CHANGELOG.md)

## Install and play

Use the same Workshop ZIP for Windows, Linux and macOS. We've tested
Workshop in-game on macOS. We expect it to work on Windows and Linux,
but haven't verified either in-game.

Quit the game and extract the release ZIP into the `Mods` folder for your
platform. See [installation paths and update instructions](book/src/start.md#install-workshop).
Check for `Mods/Workshop/ModInfo.xml`. GitHub source archives require a build.

Play locally with Easy Anti-Cheat off and no other players connected.
Close other windows and press **Alt+J** (**Option+J** on macOS). The game keeps running.

- [Try your first stash](book/src/start.md#try-your-first-stash) before you [set up a base](book/src/bases.md).
- [Choose a box for an item](book/src/stash.md#give-an-engine-a-home) or [unload a vehicle](book/src/stash.md#unload-your-backpack-and-a-vehicle-together).
- [Prepare an expedition](book/src/loadouts.md#prepare-with-one-shortcut) with Alt+P.
- [Set up backpack shortcuts](book/src/reference.md#backpack-shortcuts) for Stash and Restock.
- [Organize storage](book/src/storage.md) and [prepare a loadout](book/src/loadouts.md).
- [Submit crafting jobs](book/src/crafting.md) and [run forges](book/src/forges.md).
- [Troubleshoot an order or transfer](book/src/help.md).

The guide in this repository follows `main`. Check the version on the published
guide against the version in Workshop. See [Contributing](CONTRIBUTING.md)
for source builds, local installation, testing and releases.

## Workshop Observer (developers only)

[Workshop Observer](observer/README.md) is a separate mod for developers who compare manual unloading with Workshop Stash.
**The Workshop release ZIP does not include Observer.** Players only need Workshop.

If you install Observer separately, it starts recording when you enter a solo world.
It saves inventory counts, container visits, Workshop clicks, loadout names, item IDs,
crafting decisions and receipts to `~/.workshop-observer/` on your computer.
It sends no data over the network. Press **Alt+F9** (**Option+F9** on macOS) to stop recording.

## License

Workshop is available under the [MIT License](LICENSE). The license covers
Workshop's original code and documentation. Game assets shown in screenshots
belong to their respective owners.
