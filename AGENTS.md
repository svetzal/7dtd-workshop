# Working on Workshop

Read [CONTRIBUTING.md](CONTRIBUTING.md) for the Mac setup, screenshot procedure and packaging details.
Run commands at the repository root.

## Design a panel

1. Explore the player task in [Workshop.fig](docs/ui/Workshop.fig) with OpenPencil.
   Open the repository copy and save edits there. Each page matches a main tab
   (Home, Crafting, Manage or Settings). Keep the layouts for each panel together
   on its page. Name frames for the panel and state, such as Forges · Manual and
   Forges · Auto. Update existing frames in place and remove superseded concepts.
2. Check that the game exposes the data and actions the design needs. Identify
   any changes to game behaviour before coding. The mockups show design intent.
   Implement the agreed interaction in Workshop and test it in a solo world.
   Keep ET and the guide aligned with what the mod actually does.
3. Follow the capture procedure below after implementation. Use reviewed in-game
   screenshots for documentation and marketing. Keep mockups out of player
   instructions, release images and the mod ZIP.

## Start a change

1. Check the branch and local changes with `git status -sb`. Identify any unfinished work before you sync.
2. On a clean main, run `git fetch && git pull --rebase origin main`. Stop if there is a conflict.
3. Check the current behaviour and the player's steps before changing it. Add a test for the outcome, including failure cases.
4. Update the [player guide](book/src/SUMMARY.md) and [changelog](CHANGELOG.md) with each change that affects players.
   Put changes under Unreleased until release time.
5. Run the checks below. Stop if a check fails. Review the diff and commit only the relevant files directly to main. Push without a pull request.

## Build and test

Use the .NET 8 SDK. Keep tests deterministic and independent of the game, files and network.
Pass a fixed time to tests that depend on time. Use the Mac integration checks for game behaviour.

```sh
dotnet run --project tests -c Release
dotnet build Workshop.csproj -c Release
./integration/check.sh
python3 package.py
python3 -B -m unittest discover -s capture
python3 book/build.py
git diff --check
```

The Mac build needs the Steam game files. Set `GameDir` to the folder that contains `7DaysToDie.app` for a custom installation.
The integration checks use the game's Intel Mono runtime. Report any checks you could not run.

For inventory changes, test the preview and the transfer together. Check slot locks, loadout quantities and full boxes.
If a source becomes unavailable, check that the player can refresh and retry without losing or duplicating items.

## Keep both local mods current

After every development change, keep **Workshop** and **Workshop Observer** installed from the latest tested source on Stacey's Mac.
This applies between releases, even when only one mod changed. Preserve Observer recordings and keep Observer out of the player ZIP.

1. With the game closed, run both `./install.sh` and `./observer/install.sh` at the repository root.
   Use the same `GameDir` for both. The Observer installer runs its own checks.
2. Compare the installed files in `Mods/Workshop` and `Mods/WorkshopObserver` with the builds and source files each installer copies.
   Use `cmp` on both DLLs, WorkshopPlans.bytes, both manifests and the Workshop configuration files.
   Version numbers alone cannot identify changes between releases.
3. Report both installed versions and whether the next launch will use the latest builds.

During play, run `./install.sh` for planner changes in `src/`. It replaces `WorkshopPlans.bytes` atomically.
Open Workshop or press **Alt+Down** outside Inventory to reload the planner. In Inventory, that shortcut normally refreshes the preview.
Run `./observer/check.sh` to build Observer. Compare it with the installed copy without replacing its loaded DLL.

The first install, Observer updates and changes to the Workshop loader, XML or localization require the game to close.
The game reads manifests at startup. If an update needs a restart, say which files are pending and ask Stacey to save and quit.
Once the game closes, finish both installs and check the files before reporting that the game is ready.

Start a solo world with Easy Anti-Cheat off. Check for **Observer recording**.
Press **Alt+J** to open Workshop. On macOS, use **Option** for **Alt**.
Check the version and session revision in the header. Exercise the changed panel in the game.

## Review the guide

Start each feature with a problem the player recognises. Explain how Workshop solves it and what the player still needs to do.
Then show the controls and steps. Use a concrete example when the result is hard to predict.

Use both skills in the technical-writing plugin on the changed chapters and their surrounding tasks.

1. Use `remove-agent-ornamentation` to cut repetition and vague claims. Keep concrete examples, game terms and recovery steps.
2. Use `simplified-technical-english` to check procedures and warnings. Put each warning before the action it affects.
   Run the skill's `scripts/ste_check.py` with Python on each chapter. Check the meaning and the exact control labels by hand.
3. Build with Python 3.9 or later and mdBook 0.5.4. Run `python3 book/build.py`.
   Serve the result with `python3 -m http.server 8000 --directory book/book`. Follow the changed tasks at <http://localhost:8000/>.

For each release candidate, follow the [capture procedure](CONTRIBUTING.md#capture-guide-examples-for-a-release).
Quit the game before installing the separate developer add-on from `./capture/build.sh`.
In a solo world, close all menus and Workshop. Press **F8** once. Run `python3 capture/review.py` after capture.

Inspect the comparison for layout errors, overlays and private information. Replace outdated images with reviewed captures.
Update the alt text and caption with the actual build shown. Keep WorkshopGuide out of the player ZIP.

## Review player journeys

Keep the Epilogue Tracker (ET) model current when Workshop’s behaviour changes.
Describe what Workshop does today, including limits and recovery steps. Mark implemented
work as created even when the experience needs improvement. Record verification separately
when you have evidence. An unverified interaction or one without a journey is not a backlog
item by itself. Track gameplay problems separately as players identify them.

Start with a player goal in ET or a task in the guide. Walk through it before reading the instructions.
Record where you had to guess, what you risked spending and how you knew you were done.
Check the recovery path too. For example, can you find **Choose a box...** after selecting an unmatched item in Stash?

Keep the ET steps, [capture map](capture/journeys.json) and guide in the same order.
After F8, run `et list journeys --all --json | python3 -B capture/review.py --journeys`.
Follow the [journey review procedure](CONTRIBUTING.md#review-a-player-journey) before attaching images.

F8 shows example states. Test the actions separately in play.
Use clear paths for introductory tours. Put detours in troubleshooting until the controls explain the next step.

## Release on request

Pushes to main and manual builds do not publish a mod release. A version tag starts publication.
Check [the workflow](.github/workflows/build.yml) and [packaging checks](package.py) if the release process changes.

1. Set the semantic version in `ModInfo.xml`. Use a major, minor or patch increment appropriate to the change.
2. Move the release notes under `## [X.Y.Z] - YYYY-MM-DD` in CHANGELOG.md. Use the actual version and release date.
   Leave an empty `## [Unreleased]` above it.
3. Run the full checks and review the guide. Test the tag locally in the same shell.

```sh
version=$(xmllint --xpath 'string(/xml/Version/@value)' ModInfo.xml)
tag="v$version"
GITHUB_REF="refs/tags/$tag" python3 book/build.py
GITHUB_REF_TYPE=tag GITHUB_REF_NAME="$tag" python3 package.py
unzip -t "dist/Workshop-$version.zip"
```

4. Commit the release files and push main. Check that the working tree is clean and main matches origin/main.
   Never move an existing release tag. Push only the new annotated tag.

```sh
git tag -a "$tag" -m "Workshop $version" &&
git push origin "$tag"
```

5. Check `gh run list --workflow build.yml` and `gh release view "$tag"`. Do not cancel or wait on workflow runs.
   Report a pending build as pending. The workflow builds with the Steam server assemblies and publishes the ZIP before the guide.
   Confirm the ZIP and notes on GitHub and the matching version on [Pages](https://vetzal.ca/7dtd-workshop/) before reporting publication.
