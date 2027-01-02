
Editor improvements:
- pipette: press a button when hovering a wall/air node/fence etc. to instantly switch selection to that tool and select the attributes of the object
- allow draggin in:
	- air node tool (+ solid block tool) once merged
	- procedural entity tool
- camera height (target y) should be pannable with y and x (y to lower, x to go higher), swiss keyboard so keys next to each other
- Pressing 'v' in editor should cycle through vision cutoff modes.
- Ctrl+V should cycle through active vision actor
- show more movement attributes in character tool as readonly fields
- in select & move tool, add checkbox to ignore undiscovered nodes for selected character's actor
- bug: in the select&move tool, when teleporting while moving, the move doesnt stop
- Add tooltips to many attribute selection in tools UI (like vision preview i.e.)
- Rework Alt hover info to be less huge and less chaotic

## Entity Tools
- Since there exist more and more objects, the standard selection panel starts to overflow (already did happen in spawn object tool), so we need some system for categorization.
	- Probably main categories with tabs  
	- Then subcategories within the tabs
	- Also a way to filter or search would be nice
	- Take a look at how tab navigation works in TournamentSimulator project, could use the same or a similar one here
	- This should then be applied to all selections (walls & surfaces, etc.)
- Merge "Procedural Object" and "Place Interactables", as both have variable heights.
	- Requires new tab system, maybe "Ladder tool" could be merged into this too?
	- Interacting / changing states could be a new general option independet from current tool
- Merge "Build Air Node" and "Build Blocks" into one tool, since the UI is exactly the same. (even though underlying technical stuff differs quit a bit)
	- Simply have a checkbox if it should be solid, and if checked, also show selection for wall types for the solid part
	- If checked, also add a new "height" parameter for how big the underyling solid block should be (shift + scroll)

## Wall Tool
- Fix icons for ShapeDefs, currently just white squares
- Add option to create multi-height wall at once (just more walls above with same attributes)

## Water Tool
- water should recognize walls as a wall for water bodies too (not just terrain)
	- make max depth a const 3
	- make shoreheight based on mouse pointer y coordinate (so you can click on walls too and it adds the water up until that height)

## Spawn Object Tool
- Show most important entityDef attributes as readonly values
	- same way as moving entities
	- IsPassable, BlocksVision, Dimensions, MaxGroundAltitudeDifference
	- for all entity tool type
