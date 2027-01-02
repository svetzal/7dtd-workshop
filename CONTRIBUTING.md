# Working on Workshop

## Keep the player guide current

When you change what players see or do, update the relevant task in
[the player guide](book/src/SUMMARY.md) and the [changelog](CHANGELOG.md)
in the same commit. Include a specific recovery step for new warnings.
For new screens, capture a solo game without private information. Add the
image to `book/src/images/` with alt text and a caption naming the build.

Use Python 3.9 or later and mdBook 0.5.4. Run these commands at the repository root.

```sh
python3 book/build.py
python3 -m http.server 8000 --directory book/book
```

Open <http://localhost:8000/>. The build checks rendered links, images,
chapter inclusion and version labels. It reads the version from `ModInfo.xml`.
Use `GITHUB_REF=refs/tags/v<version>` with the actual version to test the release label locally.

Pushes to main check the guide. The **Build Workshop** workflow can publish
a preview from main with **preview_guide** before the first GitHub release.
For a release tag, the guide must pass before the ZIP publishes. Only after
the release succeeds does GitHub Pages deploy the matching guide.
The published site is <https://vetzal.ca/7dtd-workshop/>.

### Capture guide examples for a release

Run this check on the Mac with the local Steam game, .NET 8 SDK, Xcode
command line tools, Python 3.9+ and ImageMagick 7. Quit the game before
installing the developer add-on. From the repository root, run

```sh
./capture/build.sh
game="${GameDir:-$HOME/Library/Application Support/Steam/steamapps/common/7 Days To Die}"
mkdir -p "$game/Mods/WorkshopGuide"
cp dist/WorkshopGuide/{ModInfo.xml,WorkshopBases.txt,WorkshopStashRules.txt,WorkshopGuide.dll} "$game/Mods/WorkshopGuide/"
```

The add-on compiles the panels into a separate namespace. It has its own
example bases, storage rules, inventory and orders. The normal Workshop loader can
stay installed. Rebuild the add-on for each candidate. The release ZIP
does not include it.

1. Start a solo test world with Easy Anti-Cheat off. Use the same display
   resolution, language and Workshop shortcuts as the reference captures.
   Stand somewhere safe. The game continues to run.
2. Close all menus and Workshop. Press **F8** once and stay in the game.
   The add-on draws these examples.

   | Section | Examples |
   | --- | --- |
   | Home | First arrival, returning from a hunt, ready loadout, stopped order, expedition countdown, Stash, combined vehicle Stash, Restock and Find |
   | Crafting | Blocked and ready repair kit plans, order review and recovery, progress, forge reserves, Auto-load and dew collector transfers |
   | Manage | Box list, contents, accepted categories, Organize, loadout preview, Supplies, Toolbelt, Bases and Workstations |
   | Settings | Crafting, Inventory and Shortcuts |

   It hides the crosshair during capture and restores its previous state
   on completion or cancellation. It reads the panel rectangle after three
   repaints per scene. The example orders and transfers stay in memory.
   The add-on draws the submit and forge controls separately. Check them
   against the player version after a loader change.
3. Check the game log for `[WorkshopGuide] Screenshots saved`. If the
   capture stops, close other windows and retry. Each run gets a new
   directory in `Mods/WorkshopGuide/shots`. Only completed runs have a
   `version.txt` marker.
4. Run `python3 capture/review.py` and open the reported HTML file. It
   compares the latest complete run to `book/src/images`. To compare two
   captures, run `python3 capture/review.py NEW_FOLDER --baseline OLD_FOLDER`.
   The report flags changed dimensions and counts changed pixels outside
   the build label for equal-sized images. Review the version manually.
5. Check the framing, legibility, icons, warnings and examples. Check for
   any unrelated overlays or private information before copying files.
   Update the corresponding PNG files, alt text and captions together.
   Use `plan.png` for the blocked repair kit order. Use `plan-ready.png`
   for the same order with enough water. The separate `plan-empty.jpg` illustrates how to start a plan.
6. Build the guide and review it before tagging. Quit the game and move
   `WorkshopGuide` out of `Mods` when finished. Save any captures you want
   to keep first.

Run `python3 -B -m unittest discover -s capture` to check the comparison
mask. The capture build checks the sample data and panel bounds in the
game's Mono runtime. Only an in-game capture checks the rendered result.

## Review a player journey

For solo play tests, developers can install [Workshop Observer](observer/README.md) separately.
It starts recording local events when you enter a solo world. Press **Option+F9** to stop.
Keep Observer and its recordings out of the Workshop release ZIP.

1. Read the goal and the journey in ET. If a guide example works better, try it in play and update ET first.
   Keep one interaction for each player decision. Repeat an interaction when the player must check again.
2. Match each interaction in `capture/journeys.json` to the F8 scenes in viewing order.
   Choose one checkpoint image per step. Write a check that a reviewer can answer from that screen.
3. After F8, run `et list journeys --all --json | python3 -B capture/review.py --journeys`.
   Keep the local ET configuration private. The command compares step order and creates a local
   report and draft run files beside the PNGs. Older sets can have gaps.
4. Open the report. Cover the instructions and predict the next action. Check the cost, destination,
   result and way back. Compare the path with a real playthrough. Record any difference.
5. Inspect every image for overlays and private details. Copy the draft to `JOURNEY.reviewed.json`
   in the same folder. Replace each REVIEW with `passed` or `failed` for the visual check.
   Add the observed problem to a failed check. Omit missing evidence. Keep the original positions.
6. Check `et runs show JOURNEY --json` before replacing the desktop run. Keep stronger play evidence.
   Run `et runs publish JOURNEY /absolute/path/JOURNEY.reviewed.json --json` with the journey ID.
   Read the run back. Check each position, interaction and `has_image`. A visual result covers only the example screen.
7. For a guide tour, put `<!-- journey first_haul review_haul -->` before the corresponding step in Markdown.
   Use the actual journey and interaction IDs for each step. Explain what the player needs and how to check the result.
   Copy only useful reviewed images to `book/src/images`. Run `python3 book/build.py` to check the order and links.
   The site builds without access to ET or local captures.

## Build a distribution ZIP

Record changes under **Unreleased** in the [changelog](CHANGELOG.md).
Before a release, set the version in `ModInfo.xml` and move the changes under
a heading such as `## [0.13.0] - 2026-12-29`. Keep an empty Unreleased heading
above it. Commit and push to `main`, then push the matching tag (for example,
`git tag -a v0.13.0 -m "Workshop 0.13.0"` and `git push origin v0.13.0`).
After the build passes, GitHub publishes that entry with the verified ZIP.
Pushes to `main` and manual runs never create a mod release. The workflow
runs the .NET tests and compiles against the 7 Days to Die 3.5 dedicated server
assemblies downloaded from Steam. The ZIP contains only the Workshop loader,
planner, manifest, window patch, localization file and MIT license. The Mac integration checks
below still require the installed game.

To build the same package locally with the Mac game references, run these commands.

```sh
dotnet run --project tests -c Release
dotnet build Workshop.csproj -c Release
python3 package.py
```

Find the ZIP in `dist/`.

## Build and install on macOS

The local install script and integration checks use the macOS game layout.
The release ZIP is the same for all platforms. See the [player guide](book/src/start.md)
for installation paths. On a Mac keyboard, press **Option** for **Alt**.

Use the .NET 8 SDK and the Steam installation on this Mac. Quit the game for the
first install or when changing the loader, UI XML, localization or manifest. Run `./install.sh` to test,
build and install. For another installation, set `GameDir` to the directory containing
`7DaysToDie.app`. To uninstall, quit and move the Workshop directory out of Mods.

### Update during play

1. Edit the planner, survey or window in `src/`. Run `./install.sh` while playing.
2. If Workshop is closed, press **Alt+J**. Otherwise, switch to Home and
   press **Alt+Down**. In Inventory, **Alt+Down** normally refreshes the preview.
3. Check the loaded version at the right of the header, after Auto. The suffix
   `+r1` counts successful code loads in this session. Forges shows chunk
   coverage for a saved base instead of the counter. A refresh keeps the selected reserve and tab index, and
   returns to the first row. An identical build only refreshes the snapshot.

The loader in `host/` owns the game callbacks, keyboard controls and view contract.
It calls the current view's background update during active solo play. The reloadable
code owns pickup timing and delivery. The loader reads `WorkshopPlans.bytes` on demand. The installer replaces
that file atomically. Install only trusted builds, since the code runs inside the game.
A failed load or scan leaves the prior snapshot marked stale. Correct the build and
refresh again. On a first-load failure, check the game log and retry with Alt+Down.
A successful scan does not guarantee that a changed renderer will draw correctly.

Mono retains loaded code until exit. Restart after a long series of changes if memory
use grows. Set the Workshop release in `ModInfo.xml` using semantic versioning
(`major.minor.patch`). The planner build reads that version. A version bump alone
can load during play. The game updates its mod listing on restart. Other manifest
changes and changes to the loader, contract or startup hooks require a restart. This workflow does not reload other mods.

### Verify hot reload outside the game

Run `./integration/check.sh` on the Mac with the command line developer tools and
Rosetta available. It starts the game's bundled Intel Mono runtime in a separate process,
loads two builds with the same assembly name, checks failure recovery and instantiates
the production view. A separate check uses the game's stack and grid types with a
small in-memory item registry and a stand-in for Unity's profiler marker. It checks
transfers and rollback. The checks do not launch Unity or open a save.

## In-game checks

1. Open Workshop and verify that Craft plan has both the base and submission controls.
2. Select Forges under Crafting. Press Right five times and check Inventory, Bases, Settings, Home and the return to Forges.
3. Add crushed sand with the recipe hammer. Check the proposed split across nearby cement mixers.
   Submit the plan and compare Progress with the mixer queues. Close Workshop,
   reopen it and check that the counts advance. Check the backpack after the last craft finishes.
4. Use a long craft plan to check paging. Check that opening inventory closes
   the overlay. Compare stack counts and queues before and after scanning an idle base.
5. Check that the frame is centred and the reserve, Auto, pin and submit buttons
   respond within their visible edges. Watch a burning forge with Auto off. Check that
   fuel and melt times decrease without pressing **Alt+Down**. Turn Auto on and
   watch the next load appear. Compare the forge plan with every forge in range. Check that Small batches leaves loaded slots alone.
   Cycle the reserve and verify that only surplus items are available. Compare the estimate with a timed melt under uninterrupted
   burning. Confirm that refreshing the preview leaves inventory and ignition unchanged.
6. Check the latest game log for `[Workshop]` and any scan errors.
7. With the overlay open, change a visible label in `src/Overlay.cs`, run `./install.sh`
   and refresh. Check the new label and revision. Refresh again without rebuilding
   and check that the revision stays the same. Restore the label, reinstall and refresh.
8. In a disposable solo world, test a cold empty forge with iron, clay and no fuel.
   Start automation. Check that nothing moves. Add coal or wood above the reserve, close the box and
   check for ignition and corresponding withdrawals. Check locked stacks and compare
   raw counts plus smelted units by weight. Walk out of range until the batch ends.
   Return and check that loading resumes. Stop automation and check that it stays off.
9. Check the Auto switch with the mouse and shortcut. Confirm that the switch,
   header and actual transfers agree. Check that clicking does not attack or turn
   the camera. Switch tabs and check that the camera stays still. Close each page with Esc
   and check that camera control returns without pausing. Press Esc again to pause. Check that Alt+J still works.
10. Put raw meat in an unlocked backpack slot and fuel in a campfire. Submit charred
    meat with no meat in storage. Check delivery with Workshop closed. Repeat with
    a full pack and make room to check the retry. Pin the base, leave its radius
    and compare At base and Remote. Check the saved options after restarting.
11. With a cooking pot at a campfire and a chemistry station nearby, add two
    campfire paint crafts. Compare As selected and Fewer inputs. Queue work at
    the chemistry station and check the Fastest estimate. Verify that Output
    or backpack receives exactly 500 paint.
12. Below Medical level 5, plan ten First Aid Bandages with 40 Aloe Leaves and
    100 Cloth Fragments. Check the skill level, Medical Journal hint and both
    ingredient branches. Submit and verify that stock and queues stay unchanged.
    Raise Medical to 5 and refresh. With backpack ingredients and automatic
    pickup enabled, check for Ingredients first. Submit once. Check Progress
    for ten cream and ten bandages, followed by ten First Aid Bandages.
    Confirm that only one final batch enters the workbench queues.
