# Plan a crafting job

Start in the **game's Crafting window**. Workshop opens the plan after you add a recipe and press **Alt+J**.

1. Select a recipe on the crafting screen. Click the hammer at the far
   right of the recipe title. Right-click that hammer to undo the last addition.
2. If you want another job, add another recipe. Each click adds an independent job for this solo world.
3. Close crafting. Press **Alt+J** and select a job on the left. Type 1 to 32,767
   crafts or use the step buttons. Workshop recalculates the ingredient totals and
   station split. The [Forged Iron example](images/crafting-forged-iron.png) shows
   the game counter stuck at one. Workshop can use smelted units in nearby forges.
   Click the location above the job details to compare bases or assign this job.
   Plan refreshes once a second while a plan is open.
   Click **×** on any planned job to remove it. Workshop recalculates the
   remaining jobs. Orders already in Progress keep running.
4. Click **Submit plan**. Check the result for each job. Queued jobs leave the plan.
   Fix shortages and click again to retry only the remaining jobs.

![Empty Plan panel with instructions for selecting a recipe](images/plan-empty.jpg)

*Workshop v0.24.0. If Plan is empty, close Workshop and select a recipe in the game first.*

## Compare recipes

The number you enter counts crafts of the recipe you selected. Workshop compares
unlocked recipes that produce the exact same quantity and tier in whole crafts.
For example, two campfire paint batches yield 500 paint. A chemistry station
can make that quantity in one batch. If you ask for just 250 paint, Workshop
keeps the campfire recipe. Progress counts the actual crafts queued.

The comparison uses one recipe per job. Workshop checks fuel separately and skips
recipes that lack stock, tools, queue slots or output space. Craft shows the best
two feasible choices when available. Each job reserves its inputs and station
capacity for the preview. Submission checks live conditions again, so the winner
can change.

## Craft ingredients automatically

When a job needs ingredients, Submit starts each ready branch of the
recipe tree. Workshop checks stock again after each stage reaches the backpack.
For example, it can make Glue at a chemistry station while a workbench makes
Cloth Fragments. After pickup it makes Duct Tape, then Repair Kits. Each stage
uses finished ingredients first. If a recipe has several routes, Workshop tries
alternatives when an ingredient, tool or station is missing.

Choose **At base** or **Remote** pickup and allow backpack ingredients. Leave space in
unlocked slots. Follow the submitted jobs in Progress. Workshop checks fuel,
output space, queue slots and live supplies again before each stage. Later
stages do not reserve stock.

Forge recipes use existing smelted units. Use Forges to replenish those units.
Workshop stops a branch if it encounters a cycle, reaches 32 levels or exhausts
the search budget of 512 recipe choices per tree.

## Check requirements

![Plan for 20 Repair Kits showing a shortage of four Water under Duct Tape and Glue](images/plan.png)

*Workshop v0.26.0. Follow the red Water row up the tree. Workshop needs 12 Water to make the missing Glue for Duct Tape. With eight in stock, add four more Water before submitting the order.*

![The same Repair Kit plan with 24 Water available and 12 required](images/plan-ready.png)

*Workshop v0.26.0. With enough Water, the warning clears. Submit the plan once. Workshop makes 12 Glue and 18 Duct Tape before it assembles the kits.*

Select a job that cannot run to see its ingredient tree. **Have / Need** counts
usable stock after earlier jobs and other branches of the tree. **Make** shows
the missing quantity. For example, ten First Aid Bandages need ten Aloe
Cream and ten Bandages. If you have three Aloe Cream, the tree shows the
leaves for seven more. When the game supplies unlock details, the warning
shows the required skill level, your current level and the magazine to read.

Workshop rescans for each job and uses the ingredient priority in Settings. Submitted jobs can use unlocked ingredients and fuel below
the forge Auto reserve. Lock slots to protect them. Forge recipes spend the assigned forge's smelted units.
Workshop loads coal then wood as needed and lights fuelled stations. Check fires after crafting.

Workshop checks recipe unlocks, tiers, tools, output space and queue slots. Each
craft goes to an eligible player-placed station with the least time remaining.
Stations in use are skipped. The preview estimates the split. Submission checks
the current stock and queues again. If the full job cannot run, it stays pending
and Workshop tries the next job. Scrap, wildcard, quest and challenge recipes
and recipes consuming quality items require manual crafting.
Submitted work stays in the game's normal station queues.

The [selected recipe](images/crafting-bandage.png) and [Inspect](images/crafting-inspect.png)
screenshots show the original UI with Nearby Storage. Workshop adds its button to
the recipe header so the existing toolbar stays clear. The Inspect panel has no button.

[Follow your order in Progress](progress.md).
