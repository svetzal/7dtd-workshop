# Run forges and dew collectors

For empty jars and water, see [Run dew collectors](#run-dew-collectors).

## Run your forges

You have plenty of Iron in storage, but you need Forged Iron for Repair Kits.
The raw Iron has to melt in a forge before you can craft the bars.
With several forges running, you can spend a lot of time checking inputs and carrying fuel.

**Forges** shows what each forge can take and how much your base can supply.
Turn on **Auto-load** to let Workshop load small batches, add fuel and light the forges.
You choose how much material to keep in each storage box.

Open the forge and check **Smelting**. The Iron count shows how much you can use to craft bars.
Check **Tools** for any tool the recipe requires. Then [submit a crafting job](crafting.md) for Forged Iron.
If you chose **Leave in Output**, collect the bars from **Output** at the forge.

## Check the next load

Press **Alt+J**. Open **Crafting > Forges** to see the next proposed load.

Auto-load starts off for new bases and for older saves without an Auto-load setting.
After you enable it at a saved base, it resumes when you enter that solo world.
You do not need to open Workshop. **Nearby** starts off each session.
The preview leaves the station queues and storage unchanged.

Each material box shows the unlocked total in accessible storage at the selected base.
The smaller **Usable** count shows what remains after the reserve for each box.
Both counts exclude your backpack and materials already in forges.

While Forges is open, Workshop updates the counts, melt times, fuel and proposed loads every second, even with Auto-load off.
Workshop keeps your page selected while it still has forges.

## Start or stop Auto-load

Auto-load can relight a forge you put out by hand if material remains. Stop Auto-load before you work on a forge yourself.

1. Under **Keep / box**, choose **0%**, **25%** (default), **50%**, **75%** or **100%**.
   If Auto-load is on, the next load uses the new reserve.
2. Check the proposed loads.
3. Click **Auto-load OFF** at the top right to start. The switch moves right and reads **Auto-load ON**.
4. Press **Esc** to close Workshop and resume character control. Auto-load keeps running.

![Forges shows Auto-load on, a 25% reserve and 900 usable Iron for four forges](images/forges.png)

*Workshop v0.35.0+r1. Of 1,200 Iron in storage, Auto-load can use 900. The first forge has 24 Iron loaded and space for another batch of 40.*

Every two seconds, Workshop checks the forges and storage within the selected radius.
With Nearby, walking away stops new transfers to out-of-range forges. Returning resumes them. An open game window or a paused game suspends transfers.
A planner reload keeps Auto-load running at each enabled base.

If another player joins or a transfer fails, Workshop pauses Auto-load.
When you are back in solo play, open **Crafting > Forges** and read the reason.
For an error, check the game log and press **Alt+Down** to refresh.
Select **Turn off** to clear the pause. Check the reserve and proposed loads
before you select **Auto-load OFF** to restart.

Only unlocked storage slots supply plain raw materials, coal and wood. Workshop uses
coal first, then wood, crediting the burn time already in each forge. It skips busy forges,
forges by water and forges holding other inputs. With no usable fuel the proposed load
stays in the box. With some fuel, the forge can start and wait for more.

On the Forges panel, click **Auto-load ON** to stop transfers. **Alt+Backslash** also toggles Auto-load.
Existing loads stay in place.
Outside saved bases, Nearby Auto-load turns off only the forges it lit during
the current run, while they are idle and in range.

## Reserve per box

If you also need wood for building, set a reserve so Auto-load leaves you some.

Workshop keeps the selected fraction of one full stack of each material in each box.
The same rule applies separately to coal and wood. At 25%, a stack size of 6,000 gives a reserve of 1,500 Iron per box.
A box with 1,580 Iron can supply 80 in total across all forges and future passes.
A box with 900 supplies none. Adding more iron makes the surplus available again.

Locked stacks count toward the reserve and stay untouched. At 100%, Workshop keeps
one stack and uses the excess. At 0%, it can use every eligible item.

## Small batches

A full stack of Iron can fill a slot under **Smelting** while your forge runs low on Clay Soil.
Small batches give Workshop a chance to change materials each time a slot empties.

Each empty slot gets up to 50 items or two minutes of estimated melting time,
whichever comes first. For example, five seconds per item allows 24 items.
A loaded slot stays as it is until empty, even if its stack is small. Refresh with
**Alt+Down** to see what would go into newly available slots.

Workshop uses Iron, Clay Soil, Brass, Lead, Crushed Sand and Small Stone from eligible boxes.
The forge lists Crushed Sand as Sand under **Smelting**. It gives forges with fewer choices first pick, favours different
materials in each forge and prioritizes the lowest reserve in that forge. It counts
smelted units and pending inputs together.

Ties favour materials assigned fewer
slots in this pass, then lower combined reserves across nearby forges. The planner
shares scarce items across selected slots and counts both slots against each forge's
material cap. It skips busy forges. The two-minute limit applies to proposed additions.
Existing loads and crafting queues can keep a forge busy longer.

The plan shows the extra fuel needed for smelting and crafting as equivalent
amounts of wood or coal, rounded up per forge. Compare those figures with the
unlocked fuel above the reserve. The preview assumes enough fuel for the full load.

[Configure idle shutdown at a saved base](bases.md#idle-stations).

## Run dew collectors

A collector stops when it runs out of empty jars or has no room for water.
Workshop can refill the jars and move finished water into storage while you are away.

1. Put empty jars in unlocked slots in your own storage boxes within the base radius.
2. Put a sample of **Murky Water** or **Water** in the destination box for each type you collect.
   You can also [set a storage rule](storage.md) if Stash allows new stacks.
3. Open **Crafting > Dew collectors** and select the base. Check **Next transfer** for each collector.
4. Click **Auto OFF** to start. Check **Last transfer** for the number of jars loaded and water stored.
5. Click **Auto ON** to stop. Jars already in the collectors stay there.

![Dew collectors at Home with Auto off. Two collectors have water to store and the third is waiting for water.](images/dew.png)

*Workshop v0.35.0+r1. Turn on Auto to load three empty jars and store three jars of water. The third collector already has two empty jars.*

Workshop checks every five seconds during active solo play. It supplies one jar per collector
before it adds a second for double yields. It leaves your backpack alone.
Saved bases remember Auto. **Nearby** follows you and resets when you quit.

If water stays in a collector, check the Stash rules and make room in the destination box.
With **Existing stacks only**, leave a partial stack of the same water type in an unlocked slot.
Close any open container. Workshop tries again on the next check.
If Auto pauses after an error, check the game log, click **Turn off**, then click **Auto OFF**.
