# Set up a base

With **Nearby**, the boxes and stations Workshop can use change as you walk.
Save a base to keep the same group of boxes and stations together.
Workshop measures the radius from the point you pin, even when you move.

For example, you can leave your forges running at Home and assign a crafting job to an outpost.

[Remote transfers](reference.md#inventory-settings) control whether you can stash and restock at a distant base.

## Save a location

1. Stand at the centre of your base.
2. For your first base, select **Pin my first base** on **Home**. For other bases, open **Manage > Bases**.
3. If you are editing a saved base, click **New base**.
4. Enter a unique name.
5. Choose a radius that includes the boxes and stations you want to use.
6. Click **Pin base here**.

Select a location on the left to rename it, change its radius or manage its forges.
Select **Save changes** to keep your edits or **Discard** to restore the saved values.

Each saved base keeps its own reserve and Auto-load setting.
When you enter the solo world, Workshop resumes Auto-load at each base where you enabled it.
**Nearby** starts off each session.

![Home shows Saved and a 15 m radius beside the list of bases](images/locations.png)

*Workshop v0.34.0+r1. Home covers 15 m. Select Outpost to change its radius without changing Home.*

## Choose where to craft

Your outpost may have a workbench while all your Duct Tape is at Home.
Compare the locations before you submit the order to find one with both.

1. In **Crafting > Plan**, select an order.
2. Select **Compare bases**. Each row shows estimated time and inputs or the reason the job cannot start.
3. Select a location or choose **Auto**. You can assign a location even if you need to fix a shortage.
4. Submit the plan. **Progress** shows the location for each order. Selecting another base in Forges leaves the order and its ingredient jobs at their assigned location.

To skip the comparison, use the arrows beside the location or select its name and search.

**Nearby** uses the area around you. **Auto** compares saved bases. If you have no saved bases, Auto uses Nearby.

**Fastest** prefers the shortest estimate. Otherwise Workshop prefers fewer input units, then the shorter estimate.
**As selected** keeps your recipe. Estimates exclude travel and pickup delays.

Each location uses the stations and boxes inside its own radius. The backpack
remains available according to **Job ingredients**. The preview counts a shared
slot only once, even when two radii overlap. Automatic location selection runs
in plan order and checks again at submission. A manual assignment never switches
to another location to fill a shortage.

Workshop keeps the relevant chunks active while comparing a plan, viewing
forges, running Auto-load, tending dew collectors or tracking work and pickup. It releases idle locations.
A radius up to 15 m requires 9 active chunks. Larger radii require 25. Loading
several bases at once can affect game performance.

Workshop stores names, positions, radii, reserves, Auto-load, dew collector Auto and idle shutdown settings in the world's
`WorkshopBases.txt`. It imports the previous single pin as **Home Base**.

Before you resize or remove a base, finish its orders and turn off both forge Auto-load and [dew collector Auto](forges.md#run-dew-collectors).
Reassign any planned jobs before removal.
To remove a location, select **Remove base**, then **Remove this base** or **Cancel**. To move a base, remove it and pin the new location.

## Add a second base

A second base lets you manage a separate workshop without moving the first one.
Repeat the [setup steps](#save-a-location) at your outpost with a different name.
Use **Manage > Workstations** to check which stations the new radius covers.
The **Player** row shows your [personal crafting queue](progress.md#check-your-hand-crafts) at every location.
It shows **Idle** when your queue is empty.

![Home has six stations. The forge is smelting and the workbench has two jobs](images/workstations.png)

*Workshop v0.32.0+r1. An empty queue can still mean a busy forge. Check Activity before you turn it off.*

## Idle stations

A fire can keep burning fuel after the last batch finishes. Idle shutdown saves fuel when you leave a station unattended.

Workshop turns off player-placed fuel-burning stations after 10 idle seconds
at each saved base. This includes fires you light by hand, even with forge
Auto-load off. New and existing bases default to ON. If bases overlap, OFF wins.

## Leave fires burning

1. Select the base in **Manage > Bases**.
2. Set **Turn off idle stations after 10 seconds** to **OFF**.
3. Click **Save changes** to use the new settings. To keep the previous settings, click **Discard**.

A campfire or chemistry station must have an empty crafting queue. A forge
must also have empty smelting inputs. Using a station or starting work resets
its timer. Workshop checks loaded stations once a second during solo play.
It does not keep distant chunks loaded for this check. When you return to an
unloaded base, idle stations get a fresh 10 seconds.
