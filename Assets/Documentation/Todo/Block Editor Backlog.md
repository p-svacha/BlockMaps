- [ ] Editor-Bug: Decreasing tool size in ground sculpting doesn't remove overlay over previous chunks
- [ ] add "connector tool" where you can set a start node, an end node and a connection algorithm
	- the two nodes are then connected according to the algorithm
- [ ] water tool rework:
	- water should recognize walls as a wall for water bodies too (not just terrain)
	- make max depth a const 3
	- make shoreheight based on mouse pointer y coordinate (so you can click on walls too and it adds the water up until that height)
- [ ] Show entity stats in static entity tool in editor
	- same way as moving entities
	- IsPassable, BlocksVision, Dimensions, RequiresFlatTerrain

Editor improvements:
- [ ] pipette: press a button when hovering a wall/air node/fence etc. to instantly switch selection to that type
- [ ] wall height
- [ ] wall tool: click on existing wall to change shape/material (as long as side is valid for selected shape)
- [ ] air node drag
- [ ] proc entity drag
- [ ] fence drag (same side along direction, i.e. if placed east you can drag along x axis and always place east)
- [ ] tunnel (convert ground node with all walls, entites etc to air node and create new grass ground node 1 below)
- [ ] camera height (target y) should be pannable with y and x (y to lower, x to go higher), swiss keyboard so keys next to each other
