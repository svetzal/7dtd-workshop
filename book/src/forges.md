# Run your forges

Automation starts off. Press **Alt+J**, then **Crafting > Forges** to see the next proposed load.
Under **Keep / box**, choose **0%**, **25%** (default), **50%**, **75%** or **100%**.
The highlighted button shows the current reserve. Choosing another reserve refreshes
the preview and stops Auto. Clicking the selected button leaves Auto alone.
Click **Auto OFF** at the top right to start. The switch moves right and reads **Auto ON**.
All pages capture the mouse. Press **Esc** to close Workshop and resume character control.
**Alt+Backslash** also toggles Auto.
Each material box shows the unlocked total in the selected base's accessible
storage. The smaller Auto count shows how much remains available after each
box's reserve. Both counts exclude your backpack and materials already in forges.
While Forges is open, these counts, melt times, fuel and proposed loads refresh every second,
even with Auto off. The preview leaves the station queues and storage alone.
Workshop keeps your page selected while it still has forges.

![Four forges with Auto on and a 25% reserve per box](images/forges.png)

*Workshop v0.26.0. Of 1,200 Iron in storage, Auto can use 900. The first forge has 24 Iron loaded and space for another batch of 40.*

Every two seconds, Workshop checks the forges and storage within the selected radius. Closing
Workshop keeps automation running. In local mode, walking away stops new transfers to out-of-range
forges. Returning resumes them. An open game window or a paused game suspends transfers.
If another player joins, the world changes, the reserve changes, new code loads or an
update fails, start again with **Alt+Backslash**.

Only unlocked storage slots supply plain raw materials, coal and wood. Workshop uses
coal first, then wood, crediting the burn time already in each forge. It skips busy forges,
forges by water and forges holding other inputs. With no usable fuel the proposed load
stays in the box. With partial fuel it can start and wait for more. It can relight a
manually extinguished forge while material remains. Stop automation before manual work.
Avoid running Nearby Storage forge actions at the same time.

Click **Auto ON** to stop transfers. Existing loads stay in place.
Outside saved bases, Nearby Auto turns off only the forges it lit during
the current run, while they are idle and in range.

## Reserve per box

Workshop keeps the selected fraction of one full stack of each material in each box.
The same rule applies separately to coal and wood. At 25%, a box with 1,580 iron
and a stack size of 6,000 can supply 80 iron across all forges and future passes.
A box with 900 supplies none. Adding more iron makes the surplus available again.
Locked stacks count toward the reserve and stay untouched. At 100%, Workshop keeps
one stack and uses the excess. At 0%, it can use every eligible item.

## Small batches

Each empty slot gets up to 50 items or two minutes of estimated melting time,
whichever comes first. For example, five seconds per item allows 24 items.
A loaded slot stays as it is until empty, even if its stack is small. Refresh with
**Alt+Down** to see what would go into newly available slots.

Workshop uses iron, clay soil, brass, lead, crushed sand (glass) and small stone
from eligible boxes. It gives forges with fewer choices first pick, favours different
materials in each forge and prioritizes the lowest reserve in that forge. It counts
smelted units and pending inputs together. Ties favour materials assigned fewer
slots in this pass, then lower combined reserves across nearby forges. The planner
shares scarce items across selected slots and counts both slots against each forge's
material cap. It skips busy forges. The two-minute limit applies to proposed additions.
Existing loads and crafting queues can keep a forge busy longer.

The plan shows the extra fuel needed for smelting and crafting as equivalent
amounts of wood or coal, rounded up per forge. Compare those figures with the
unlocked fuel above the reserve. The preview assumes enough fuel for the full load.

[Configure idle shutdown at a saved base](bases.md#idle-stations).
