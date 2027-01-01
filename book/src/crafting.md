# Plan a crafting job

You need 20 Repair Kits, but your Duct Tape is running low and one workbench is busy.
A craft plan checks what you can make with the supplies and stations at each location.
Workshop can make missing ingredients first and split a batch across available stations.

Add the finished item to your plan. You can check shortages and change the quantity before Workshop uses any materials.

## Add a recipe

Start in the game's Crafting window. Each click on the hammer adds a separate job to this world's plan.

1. Select a recipe.
2. Click the hammer at the right of the recipe title. Right-click it to undo the last addition.
3. Close the crafting window.
4. Press **Alt+J**.
5. Select a job on the left.
6. Click the outlined number beside **Crafts**. Type a number from 1 to 32,767 and press **Enter**.
   For example, type `500` for 500 crafts. The step buttons also change the quantity.
7. Select **Compare bases** to check time and costs. Click the location name to search for a base.

Plan updates once a second. Workshop recalculates the ingredients and the work for each station.
In the [Forged Iron example](images/crafting-forged-iron.png), the game counter stays at one.
Workshop can use smelted units in nearby forges.

Click the trash icon to remove a planned job. Orders in Progress keep running.
Select **Undo removal** before you edit or submit the plan to restore the job in its original position.

Workshop saves the draft automatically. If the location, ingredients or availability change
when you select **Submit plan**, Workshop shows the change and queues nothing.
Review the new plan before you submit again.

## Craft without a workbench

For a recipe you can make by hand, check the station assignment in **Plan**.
If no workstation at that location can take the order, Workshop tries **Player**.
All locations share your personal queue.

**Submit plan** requires enough ingredients for the full quantity.
If you can make only eight of 20 arrows, change the quantity to eight before you submit.
To keep a target of 20 across trips, use [a loadout](loadouts.md#craft-a-shortfall).

## Submit the plan

Submitted jobs can use unlocked ingredients and fuel below the forge Auto-load reserve. Lock slots to protect those items.
For automatic ingredient crafting, allow backpack ingredients and choose **At base** or **Remote** pickup.
Leave space in unlocked backpack slots.

1. Click **Submit plan**.
2. Check the result for each job. Queued jobs leave the plan.
3. Fix any shortages.
4. Click **Submit plan** again to retry the remaining jobs.

![Empty Plan panel with instructions for selecting a recipe](images/plan-empty.jpg)

*Workshop v0.24.0. If Plan is empty, close Workshop and select a recipe in the game first.*

## Compare recipes

Two recipes for the same item can use different amounts of material or take different amounts of time.
In **Settings > Crafting**, choose **Fewer inputs** to save materials or **Fastest** to finish sooner.
Choose **As selected** to keep the recipe you picked.

The number you enter counts crafts of the recipe you selected. Workshop compares
unlocked recipes that produce the exact same quantity and tier in whole crafts.
For example, two campfire paint batches yield 500 paint. A chemistry station
can make that quantity in one batch. If you ask for just 250 paint, Workshop
keeps the campfire recipe. Progress counts the actual crafts queued.

The comparison uses one recipe per job. Workshop checks fuel separately and skips
recipes that lack stock, tools, queue slots or space in **Output**. Craft shows the best
two feasible choices when available. Each job reserves its inputs and station
capacity for the preview. Submission checks live conditions again, so the winner
can change.

## Craft ingredients automatically

You only need to order the Repair Kits once. Workshop follows the ingredient tree and starts each step that has what it needs. Workshop checks stock again after each stage reaches the backpack.

For example, it can make Glue at a chemistry station while a workbench makes
Cloth Fragments. After pickup it makes Duct Tape, then Repair Kits. Each stage
uses finished ingredients first. If a recipe has several routes, Workshop tries
alternatives when an ingredient, tool or station is missing.

Follow the submitted jobs in Progress. Workshop checks fuel,
space in **Output**, queue slots and live supplies again before each stage. Later
stages reserve ingredients for that order at the same base. Other Workshop
orders can use the surplus. You can still move or use those items yourself.
If you do, [check the order in Progress](progress.md#when-an-order-stops).

Forge recipes use existing smelted units. Use Forges to replenish those units.
Workshop stops a branch if it encounters a cycle, reaches 32 levels or exhausts
the search budget of 512 recipe choices per tree.

## Check requirements

If a job cannot start, the first missing ingredient may be something Workshop can make.
Follow its branches until you find the red warning.
For example, **Water / Short 5 for Glue** means you need five more Water to make Glue.
If another job also lacks Water, the message below the tree names that job.

If no recipe for a component can run, Workshop prefers one that only needs supplies.
It shows the recipe with the fewest missing item types.

For example, Advanced Bellows need five Duct Tape. If you have enough Bones but no Water
or Super Corn, check the Glue branch. Add five Water to an unlocked slot and press **Alt+Down**
to refresh the plan.

<!-- journey repair_kits plan_batch -->

![Compare bases above a plan for 20 Repair Kits with a shortage of four Water under Glue](images/plan.png)

*Workshop v0.34.0+r1. Follow the red Water row up the tree. Workshop needs 12 Water to make the missing Glue for Duct Tape. With eight in stock, add four more Water before submitting the order.*

![Outlined Crafts field set to 20 Repair Kits with 24 Water available and 12 required](images/plan-ready.png)

*Workshop v0.34.0+r1. With enough Water, the warning clears. Workshop needs to make 12 Glue and 18 Duct Tape.*

<!-- journey repair_kits start_batch -->

Select **Submit plan** once. Open **Crafting > Progress** and select the Repair Kit order.

![The order for 20 Repair Kits shows 0 of 12 Glue crafts complete. Duct Tape is waiting](images/kits-started.png)

*Workshop v0.32.0+r1. Duct Tape waits for Glue. You can follow both under the same order.*

<!-- journey repair_kits check_order -->

Check the Glue row again. In the [next view](images/progress.png), eight of the twelve crafts are complete.
The order still shows zero finished kits. Workshop must make the Duct Tape first.

Select a job that cannot run to see its ingredient tree. **Have / Need** counts
usable stock after earlier jobs and other branches of the tree. **Make** shows
the missing quantity. For example, ten First Aid Bandages need ten Aloe
Cream and ten Bandages. If you have three Aloe Cream, the tree shows the
leaves for seven more. When the game supplies unlock details, the warning
shows the required skill level, your current level and the magazine to read.

Workshop rescans for each job and uses the ingredient priority in Settings.
Forge recipes spend the assigned forge's smelted units.
Workshop loads coal then wood as needed and lights fuelled stations. Check fires after crafting.

Workshop checks recipe unlocks, tiers, tools, space in **Output** and queue slots. Each
craft goes to an eligible player-placed station with the least time remaining.
Stations in use are skipped. The preview estimates the split. Submission checks
the current stock and queues again. If the full job cannot run, it stays pending
and Workshop tries the next job.

Scrap, wildcard, quest and challenge recipes
and recipes consuming quality items require manual crafting.
Submitted work stays in the game's workstation or player queue.

If you cannot find the hammer, select a [recipe](images/crafting-bandage.png).
Look at the right end of its title. The [Inspect panel](images/crafting-inspect.png)
has no hammer.

[Follow your order in Progress](progress.md).
