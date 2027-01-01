- Editor-Bug: Decreasing tool size in ground sculpting doesn't remove overlay over previous chunks
- add "connector tool" where you can set a start node, an end node and a connection algorithm
	- the two nodes are then connected according to the algorithm
	- could work very similar to MapGenFeatureDef just with different starting inputs
- water tool rework:
	- water should recognize walls as a wall for water bodies too (not just terrain)
	- make max depth a const 3
	- make shoreheight based on mouse pointer y coordinate (so you can click on walls too and it adds the water up until that height)
- Show entity stats in static entity tool in editor
	- same way as moving entities
	- IsPassable, BlocksVision, Dimensions, MaxGroundAltitudeDifference
	- for all entity tool types

Editor improvements:
- pipette: press a button when hovering a wall/air node/fence etc. to instantly switch selection to that type
- air node drag
- proc entity drag
- fence drag (same side along direction, i.e. if placed east you can drag along x axis and always place east)
- camera height (target y) should be pannable with y and x (y to lower, x to go higher), swiss keyboard so keys next to each other
- Pressing 'v' in editor should cycle through vision cutoff modes
- show interaction skill in character tool
- in select & move tool, add checkbox to ignore undiscovered nodes for selected character's actor
- bug: in the select&move tool, when teleporting while moving, the move doesnt stop

## Entity Tools
- Since there exist more and more objects, the standard selection panel starts to overflow (already did happen in spawn object tool), so we need some system for categorization.
	- Probably main categories with tabs  
	- Then subcategories within the tabs
	- Also a way to filter or search would be nice
	- Take a look at how tab navigation works in TournamentSimulator project, could use the same or a similar one here
	- This should then be applied to all selections (walls & surfaces, etc.)
- Merge "Spawn Object" and "Place Interactables" into one general tool to place new entities.
	- Requires new tab system, maybe "Ladder tool" too?
- Merge "Build Air Node" and "Build Blocks" into one tool, since the UI is exactly the same. (even though underlying technical stuff differs quit a bit)
	- Simply have a checkbox if it should be solid, and if checked, also show selection for wall types for the solid part
	- If checked, also add a new "height" parameter for how big the underyling solid block should be (shift + scroll)

## Wall Tool
- Fix icons for ShapeDefs, currently just white squares
- Add option to create multi-height wall at once (just more walls above with same attributes)

