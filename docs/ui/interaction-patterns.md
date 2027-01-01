# Workshop interaction audit

The most costly inconsistency is uncertainty about what a click will do.
Choosing a destination, saving a loadout target and moving an item are three different
decisions. Put the consequence beside the control before the player commits.

This review covers Home, Loadouts, Stash, Restock, Storage, Organize, Bases,
the shared picker and Crafting Plan. It combines a source walkthrough with three
completed solo Observer sessions. The recordings predate the equipment changes.
They show accepted clicks and outcomes. They cannot establish which choices
were visible or why a player paused. No recordings belong in this document.

## What happened in play

| Player goal | Evidence | Interpretation |
| --- | --- | --- |
| Put four kinds of seed in one box | From opening Stash to applying it, 17 clicks in about a minute. Four **Store here** actions preceded the transfer of seven seeds. | A variation on giving an Engine a home. Repeating the same destination choice is expensive. The recording cannot establish whether **Pin to box...** was available. |
| Add a supply and leave | One selection, then **+10**, **+10**, **−**, Preview and Apply in about 26 seconds. | Starting at one is predictable but awkward for round numbers. Preserve the short path for a single item. |
| Pack an Auger for base work | Two visits to **Find / add...**, seven forward clicks and visits to Organize, Storage and Toolbelt. No saved target. | The former eligibility rule made success impossible. This supports the specialist equipment journey. It does not show that search itself failed. |
| Retry preparation | Two sessions had three failed attempts followed by Refresh and Apply. | Changed previews should identify the difference and leave the revised plan ready for review. Recheck this after the automatic refresh change. |

## What to check in play

- Select four seed types, choose a box and back out. Check that no rule changed.
  Save the destination and check the seven seeds stay in the bag until Stash.
- Type 20,000 for tokens, choose **Up to**, remove the target and undo the removal.
  Check that 16,265 tokens cause no shortage.
- Change a destination before applying Organize. Check the old and new boxes
  and confirm nothing moved before retrying.
- Discard a base edit. Clear a search and return to the previous selection.

## Priorities from the original audit

| Priority | Current difference | Proposed convention | Check in play |
| --- | --- | --- | --- |
| 1 | [Stash](../../src/InventoryWindow.cs) says **Pin to box...**. Storage says **Store here**. Both save a destination. Neither moves the stack immediately. | Use **Pin to box...** to open the picker and **Pin here** when the box is known. Offer one destination for selected unmatched stacks. Show how many rules will change. | Assign four seed types to one box without leaving Stash. Before Apply, verify all seven seeds remain in the bag. Check recovery when the box fills. |
| 2 | [Loadouts](../../src/LoadoutWindow.cs) saves edits immediately, [Bases](../../src/BaseWindow.cs) has **Save changes**, and storage rules save immediately. A preview can look like the step that saves a rule. | Mark immediate editors **Changes save immediately**. Reserve **Save** for drafts and **Apply** for inventory changes. Keep **Submit plan** for queueing work. | Change a target and press Escape. Reopen and verify the target persisted and no materials moved. Repeat with a base draft. |
| 3 | Supplies removes a target at zero. Toolbelt and [Crafting Plan](../../src/PlanWindow.cs) stop at one. Plan also accepts a typed quantity. | Give quantity editors a common minimum and direct entry. Keep **Remove** explicit. Prevent accidental removal of a chosen tool. | Set 20 and 20,000 without repeated clicks. Subtract 100 from a target of one. Confirm the target survives. |
| 4 | Loadouts, Stash and Restock retain a fresh preview after a change. [Organize](../../src/StorageOrganization.cs) asks for a manual refresh. | Show what changed, rebuild the preview, then require a second Apply. Keep the selected base and relevant row visible. | Change a destination between preview and Apply. Confirm zero writes, a reason and one safe retry. |
| 5 | The [picker](../../src/PickerWindow.cs) uses **X** for search and **Back** to leave. [Stock](../../src/StockWindow.cs) uses **Clear**. Selectors, category text and buttons signal more choices differently. | Label search reset **Clear**. Use an ellipsis for a picker and an action verb for an immediate change. Show how to recover when no items qualify. | Start with no eligible tools, then try a misspelled search. Each state should explain the appropriate next step. |

## Equipment decisions in this change

Keep the existing Supplies row, quantity controls and **Remove** action.
**Carry** gives the total. **Choose** fills a place with a specific tool.
**Use any** releases that choice without reducing the total. Reserve the word
**Pin** for storage destinations in this workflow. A loadout with two chosen tools
cannot be reduced to one until the player releases a choice.

Test with two Augers, one modified. Choose the modified one and increase Carry
to two. Check the proposed moves, Apply, then Stash. Repeat with the second
Auger unavailable. Verify partial progress, the remaining shortage and that the
toolbelt stays intact. Track detours, repeated destination choices and manual
refreshes. A receipt alone does not establish that the player achieved the goal.
