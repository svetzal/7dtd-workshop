# Track and recover orders

Your Repair Kit order can be halfway through its work before the first kit appears.
**Progress** groups the Glue, Duct Tape and final assembly under the order you submitted.
You can see which step is running, what it needs next and which station to check if it stops.

## Check your hand crafts

If you start 20 Stone Arrows, **Home** shows how many arrows you still need to craft.
Open **Crafting > Progress** and select **Player** to see the queue in crafting order.
Each row shows the remaining quantity and estimated time for that batch.
The time at the top covers the whole queue.

The queue includes jobs you start in the game and jobs Workshop starts for you.
Switching bases does not change it. Use the game's crafting window to cancel a hand craft.
Finished and cancelled batches leave the list. Check your inventory for the items you made.

## Follow an order

Workshop opens **Crafting > Progress** when every order queues. If any
order fails, Plan stays open with the results. Click **Progress** to check
the orders that started. The count includes active workstation orders and each batch in the player queue.
It excludes ingredient jobs and stopped or completed orders.

Below the player queue, the list shows one row per workstation order. Select an order to see its ingredient tree. Use **+**
or **-** to expand or collapse a branch.

Click a crafting step to see its
station queues. **Tree** returns to the same page. **Final stations** shows
the assembly queues. Orders without intermediate steps open on their stations.

![Progress shows 8 of 12 Glue crafts complete and the Repair Kit order at 16%](images/progress.png)

*Workshop v0.35.0+r1. Six Glue were already in stock. Workshop needs to craft 12 more. The progress bar counts that work before the first kit is ready.*

Percentages weight completed crafts by recipe time. A shared ingredient job
counts once. Estimates use the longest active station queue, including work
ahead, plus the time for later steps run in sequence. Parallel work in later
steps can shorten the estimate. The plan header counts completed orders.
Jobs that could not start stay in Plan.

## When an order stops

If a station becomes unavailable between stages, **Auto retry** keeps the order
waiting. Return within range or free a queue slot or make room in **Output**. Workshop
checks again during active play when pickup is allowed.

For a stopped order, Workshop checks the remaining work against current stock.
If you reopen a stopped order, select **Resume** to check stock again.

For example, a Steel Pickaxe needs 15 Duct Tape. You had one when you
submitted the order, so Workshop planned to make 14. If that one goes missing,
Workshop shows the cost of making one more.

- To use your own Duct Tape, put one in your backpack and select **Resume**.
- To spend more materials, check the extra ingredients first. Select **Craft extra + resume**.
  Workshop checks the cost again and continues the same order.

If a raw material is missing, supply it and select **Resume**. You do not need to submit another pickaxe.

### Finish a stopped Repair Kit order

<!-- journey recover_order check_order -->

You have two orders running. Workshop cannot confirm that it picked up the Glue for your Repair Kits.
**Home** shows the stopped order first. Select **Review order** to open it in Progress.

![Home shows a warning to check Output and a Review order button for the stopped Repair Kit order](images/order-stopped.png)

*Workshop v0.30.0+r1. The progress bar includes the Glue you already made. The Repair Kits still need Duct Tape.*

<!-- journey recover_order resume -->

1. Read the [warning about unconfirmed ingredient pickup](images/order-review.png). Open the workstation that made the Glue and check **Output**.
2. Take any Glue you find. Check your backpack and replace any missing ingredients.
3. Select **Resume** to check the order again.

<!-- journey recover_order check_order -->

Expand **Duct Tape** in the Repair Kit order. Check that the count increases.
You can finish the original order without submitting another one.

![The resumed order is at 30% with 3 of 18 Duct Tape crafts complete](images/order-resumed.png)

*Workshop v0.35.0+r1. Glue is complete. The kit count stays at zero while Workshop makes Duct Tape.*

Progress reads queues once a second while the tab is open. **Unavailable** keeps
the last count when a station is busy, outside the scan area or unloaded. Pin the
base to keep its stations in range while travelling.

When an entry leaves the queue, Workshop checks for the expected quantity in
**Output**. **Unconfirmed** means Workshop could not confirm that the station finished the job. Collecting
items before the check can cause this. Other sources of the same item can also
affect the count.

## Recover a plan

Workshop saves drafts in `WorkshopDraft.bin` and unfinished orders in
`WorkshopOrders.bin` in the world's save folder. Drafts keep their quantity,
tier and base assignment. You still need to click **Submit plan**. Completed
orders drop out of Progress on the next load after pickup.

When you reopen the world or load a new build, Workshop looks for the original
station and checks its queue and **Output**. Return within range for a Nearby
order. If Workshop cannot match the work, check the station named in Progress.

For an interrupted handoff between stages, check whether the next stage already started before you resume.
**Resume** checks the queue and **Output** again. It does not place a second order.

If your build did not save orders, collect any remaining items from **Output** at each workstation.
