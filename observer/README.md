# Workshop Observer

Use this developer add-on to compare a normal solo haul with one you unload through Workshop.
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

## What the record means

Observer samples about ten times per second and writes changes only. Elapsed time includes
pauses. Backpack and open loot container totals can miss swaps of equal quantities.
Container events follow the game's active loot container, which can include world loot.
The recorder cannot tell which items moved or who initiated a change.

Observer reads the running Workshop view without patching it. It tracks panels, planner
revisions, Stash and Restock previews, warnings and receipts. Unmatched counts include
only stacks marked **No matching storage**. Immediate shortcuts can skip the visible
receipt. Very short states can fall between samples. Other panels supply navigation
context only.

The report compares Stash previews and positive receipts with the two-step haul paths
in [the capture map](../capture/journeys.json). It cannot establish intent, confirm the
guide's exact items or recognize every detour. It does not contact Epilogue Tracker.

## Privacy and recovery

Leaving the world stops recording. Observer writes only to `~/.workshop-observer/` and has no network
client. It omits names, positions, item identifiers, text input, images and audio.
Delete the JSONL and HTML files there to discard a session. To uninstall, quit the game
and remove `Mods/WorkshopObserver`. Recordings remain until you delete them.

If the error indicator appears, check disk access and run `./observer/check.sh` against
the matching Workshop checkout. Changes to private Workshop fields can break observation.
The report can read complete events from an interrupted recording. After fixing the issue,
press **Option+F9** to start a fresh recording.

## Verify in play

Run `./observer/check.sh` for the Mono transfer and offline report checks. In the game,
check the controls above, a blocked preview, a refresh, one successful receipt and a manual
box visit. Reload the planner and check the revision. Leave the world while recording and
confirm the next solo session starts with the indicator on. Confirm the shortcut creates
no recording in multiplayer.
