# Workshop Observer

Use this developer add-on to investigate a solo loadout or compare manual transfers with Workshop.
Leave the game's **0_TFP_Harmony** mod installed. Observer uses it to watch Workshop actions.
You can run Observer without Workshop for the manual session. The player ZIP contains neither
Observer nor its recordings.

## Record a haul

1. Quit 7 Days to Die. From the repository root on the Mac, run `./observer/install.sh`.
   The script checks the build and installs only WorkshopObserver. It respects `GameDir`.
2. Start a solo world with Easy Anti-Cheat off. Recording starts automatically.
   Look for **Observer recording** at the top left. Use **Fn** too
   if your keyboard uses the function keys for media controls.
3. Unload a haul. Press **Option+F10** when you have to guess or do extra work.
   Look for **bookmarked**. Keep recording while you finish any manual steps.
4. Press **Option+F9** to stop. Press it again to start a new file.
   If you stop, recording stays off through respawns until you restart it or enter another solo world.
5. Run `python3 observer/report.py` and open the printed HTML path. Pass an earlier
   JSONL path as an argument to review that session instead. Each run replaces the
   corresponding HTML report. Select a flagged moment to jump to its timeline row.

For a comparison, start with a similar number of occupied slots and use the same boxes.
Check the time to the last relevant change and the number of container visits. Check what
was left after Stash. A visit after a receipt is a reason to look closer, not proof of a problem.

If a Workshop callback fails during a planner reload, **observer.gap** marks the
gap in the timeline. Recording continues. Check later actions before you infer
what the player did during the gap.

## Compare sessions with ET

Run `python3 -B observer/report.py --stage mid` to label the latest recording.
Choose `early`, `mid`, `late` or `unclassified`. The label stays beside the JSONL in a local
`.stage` file. Pass a JSONL path to label or review an earlier recording.
Reports compare finished sessions in the same folder and stage. Unlabelled sessions form their own group.

The report reads `et list journeys --all --json` from the project root. No recording goes to ET.
Use `--offline` to skip the lookup. If ET is unavailable, the report uses the local capture map.
New or changed ET step sequences need an evidence mapping before they count.

For **Switch gear for a different job**, Observer needs an earlier loadout name, a
different selection, an applied exchange and a matching result. **View details**
is evidence of checking the result. A player who leaves after reading the summary
will show a partial journey even if they packed everything they needed.

Expand a journey name to read the scenario. Follow the step links to inspect the timeline.
Matches cover the observed sequence. Verify the intended goal and outcome with the player.
For example, a backpack transfer can match the first haul after the player has built several bases.
A partial sequence can mean a missing observation. Loadout saves can match a later ready receipt
in the same recording. Other sequences reset on closing Workshop or reloading the planner.

Review three or more consecutive clicks, backtracking and manual container visits for friction.
Three distinct actions or panels within two minutes, including a recorded action, form a possible
new path when they recur in two finished sessions. Check these against existing journeys.
Retirement review requires three starts in separate finished sessions with another matched journey
for the same ET goal and no matches for the candidate. Review the evidence before changing ET.

## What the record means

Observer samples about ten times per second and writes changes only. Elapsed time includes
pauses. Backpack and open loot container totals can miss swaps of equal quantities.
Container events follow the game's active loot container, which can include world loot.
The recorder cannot tell which items moved or who initiated a change.

Observer uses Harmony to observe Workshop methods during a recording. A **button** event
means Workshop accepted a click. The panel is the last sampled panel. Unlabelled selectors
use a generic label and the control position within Workshop. Keyboard shortcuts can run
actions without a button event.

## Investigate a missing craft

1. Select the loadout and open **Preview loadout**. Bookmark the moment and select **Apply loadout**.
2. In the local report, find **loadout.apply**. Check **spend**. An immediate shortcut can
   disallow spending even with **Craft missing** on.
3. Expand **loadout.scan** to see the saved supply targets, toolbelt, settings and preview.
   **loadout.saved** shows edits. **Up to** targets do not request refills.
4. Check **craft.checked** for attempts and their errors. A station check can fail before a
   player craft succeeds. Ingredient quantities here describe the recipe passed to the check.
   **craft.proposed** shows the proposed batch. **craft.skipped** gives the planner's reason.
5. Check **loadout.applied** for committed slot changes. Grid numbers identify inventories within
   that transfer only. **craft.queued** confirms submission, not completion. **craft.failed** or
   **loadout.failed** shows a failure. **loadout.result** contains Workshop's receipt.

A preview can repeat when Workshop checks the inventory again on Apply. A skipped craft can
mean an existing job is already queued. The report links skipped crafts and failures at the top.
Earlier recordings cannot provide these details.

The report compares Stash previews and positive receipts with the two-step haul paths
in [the capture map](../capture/journeys.json). It cannot establish intent, confirm the
guide's exact items or recognize every detour. The recorder itself never contacts ET.

## Privacy and recovery

Leaving the world stops recording. Observer writes only to `~/.workshop-observer/` and has no network
client. Recordings and reports contain loadout names, item identifiers, quantities, settings, button
labels and Workshop messages. Those messages can include names you chose. Treat the files as
private. Observer does not capture raw keystrokes, screenshots or audio.
Delete the JSONL and HTML files there to discard a session. To uninstall, quit the game
and remove `Mods/WorkshopObserver`. Recordings remain until you delete them.

If the error indicator appears, check disk access and run `./observer/check.sh` against
the matching Workshop checkout. Changes to Workshop methods or fields can break observation.
The report can read complete events from an interrupted recording. After fixing the issue,
press **Option+F9** to start a fresh recording.

## Verify in play

Run `./observer/check.sh` for the Mono transfer and offline report checks. In the game,
check the controls above, a blocked preview, a refresh, one successful receipt and a manual
box visit. Reload the planner and check the revision. Leave the world while recording and
confirm the next solo session starts with the indicator on. Confirm the shortcut creates
no recording in multiplayer.
