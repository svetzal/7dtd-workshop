# Set up a base

1. Stand at the centre of a base. Open **Bases**. If you are editing a saved
   base, click **New base**. Enter a unique name and choose a radius.
   Click **Pin base here**.
2. Select a location on the left to rename it, change its radius or manage
   its forges. Each saved base keeps its own reserve. Auto starts off each
   session. You can run it at several bases at once.

![Locations showing Home with a 15 metre radius and idle shutdown on](images/bases.jpg)

*Workshop v0.24.0. The selected radius belongs to Home. Set the default for new bases in Settings.*

## Choose where to craft

1. In **Crafting > Plan**, select an order and click its location above the details.
   Each row shows the estimated time and inputs, or a reason the job cannot
   start. Select a location to assign it, even if you need to fix a shortage.
   **Nearby** uses the area around your player.
2. Choose **Auto** to compare saved bases. With no saved bases it uses Nearby.
   **Fastest** prefers the shortest estimate. Otherwise Workshop prefers fewer
   input units, then the shorter estimate. **As selected** keeps your recipe.
   Times for multistage jobs are estimates and exclude travel and pickup delays.
3. Submit the plan. Each order in **Progress** shows its location. Its ingredient
   jobs and assembly stay there even when you select another base in Forges.

Each location uses the stations and boxes inside its own radius. The backpack
remains available according to **Job ingredients**. The preview counts a shared
slot only once, even when two radii overlap. Automatic location selection runs
in plan order and checks again at submission. A manual assignment never switches
to another location to fill a shortage.

Workshop keeps the relevant chunks active while comparing a plan, viewing
forges, running Auto or tracking work and pickup. It releases idle locations.
A radius up to 15 m requires 9 active chunks. Larger radii require 25. Loading
several bases at once can affect game performance.

Workshop stores names, positions, radii, reserves and idle shutdown settings in the world's
`WorkshopBases.txt`. It imports the previous single pin as **Home Base**.
To move a base, remove it and pin the new location. Finish orders and turn off
Auto before resizing or removing a base. Reassign any proposals before removal.

## Add a second base

Stand at your outpost and save it under a different name. Choose a radius that covers its storage and stations. Open Plan and compare the same job at both locations. If the outpost has a workbench but lacks ingredients, assign the order to the base that has both. Workshop keeps each order and its intermediate steps at one location.

## Idle stations

Workshop turns off player-placed fuel-burning stations after 10 idle seconds
at each saved base. This includes fires you light by hand, even with forge
Auto off. To leave fires burning, open **Bases**, select the base, switch
**Turn off idle stations after 10 seconds** to **OFF** and click **Save changes**.
New and existing bases default to ON. If bases overlap, OFF wins.

A campfire or chemistry station must have an empty crafting queue. A forge
must also have empty smelting inputs. Using a station or starting work resets
its timer. Workshop checks loaded stations once a second during solo play.
It does not keep distant chunks loaded for this check. When you return to an
unloaded base, idle stations get a fresh 10 seconds.
