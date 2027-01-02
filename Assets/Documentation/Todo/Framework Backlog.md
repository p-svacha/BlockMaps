
## General
- Move away completely from built-in render pipeline and go to URP
- Update GitHub repository readme

## Bugs
- In RoomPerspective cutoff mode, sometimes the edge of walls that should be invisible because of perspective still get rendered because adjacent wall does too (fog of war overlap)
- fix: water fill algorithm should stop after a while (like 1000 tiles?)

## Known issues
- Camera MSAA Anti-Aliasing is causing black pixel artifacts on air node mesh seams that use the surface shader
	- so MSAA is turned off for now
- Surface blending in SurfaceShader isn't perfect (but good enough so it's usually not noticable)

## Misc
- find better solution for z fighting (instead of offset)
- Remove old helpers that nothing uses anymore, like `World.DoFullyOverlap()`, `EntityManager.MakeEntity()`, `Entity.GetLocalPosition()` or `MeshBuilder.CarveHoleInPlane()`
- Generated meshes and materials of removed entities (like hedges or colored characters) stay in memory until the scene changes. Should be destroyed together with the entity
- Transitions for hopping: check if the highest possible entity height is included (`Navmesh.CreateHopTransitions()` stops one below)

## Vision
- Make vision radius of entities based on their dimensions (so i.e. 2x2 entities dont only use their origin node as source, giving more vision in that direction)
- Increase vision slightly when looking at things lower than you

## Diagonals _(big maybe, probably not feasible in a way so the code stays human-understandable)_
- Allow diagonally cut nodes
- A node can be cut diagonally (either one direction or the other, not both)
- The two sides can have different surfaces
	- One side can also be completely empty
- This would lead to a lot of necessary changes in many systems, but it would open put many possibilities
- Some things that would have to figured out first
	- One what surface does a character stand when on a diagonal one, priorities?
	- What surface does count for a diagonal transition that runs along the edge?
	- Would need to allow diagonal fences if one half is empty, else it would feel lacking
	- Would maybe need diagonal climbing, else it would feel lacking probably
	- Would probably also need to allow diagonal walls (also inside and outside, both sides)

## Entities that don't need or block their whole footprint
Goal: entities that don't need ground on all nodes below them and/or don't block all of them. Only rough ideas for now.
- Foundations: an entity can define which of its nodes are foundations
	- Only the nodes on the foundations get blocked
	- Only foundation nodes next to each other need to be connected, but there can be several separate groups (like the two ends of a bridge)
	- The max. altitude difference of the ground still counts
- remove/make optional requirement that footprint needs to be fully connected. If it's not, then these just don't get added to occupied nodes
	- i need this i.e. so that rocks can clip into cliffs
	- THEN ALSO CHECK in blockmapnode.isImpassable if another nearby entity blocks this node according to its origin, size and shape
- Maybe this can also be solved by simply finally using the EntityPlacementType.FreeFloating, where entities float in 3D space and pathfinding impact gets resolved from there. Needs some analysis for sure how to best tackle this issue.

## Entity nodes
- So that entities are not always just blocking: crates, containers and cars to walk on. Crates and cars are only used in the editor for now, not on CTF maps
- Decided: models have to match their nodes (no detection), only whole altitudes, [[Falling|falling]] does no damage
- What works now: [[Entity Node]], used by crates, cars and logs
- Later: hollow entities to walk into, under and onto (containers, arches, bridges). Needs blocked parts per altitude ([[#Entity shape]]), nodes inside, a camera cutoff for their roofs, and for some of them [[#Entities that don't need or block their whole footprint|foundations]]
- Later: elevators and moving platforms

## Destroying air nodes
- So that the Sledgehammer can break bridges, floors and roofs (not solid blocks)
- Falling already works ([[Falling]]). Missing:
	- [[Actor Memory]] for air nodes: removed ones stay drawn and known until someone sees their place, like [[Wall|walls]]. Best as one rule together with the [[Entity Node]]
	- A model for nodes, for highlighting and shattering
	- [[Bot AI|Bots]] have to know when it is worth it

## Entity shape
What works now: [[Entity Shape]]. Still open:
- Walking diagonally past an entity that only blocks the center of its node (like trees)
	- The shape can already block only the center, but diagonals are built from the straight connections, so they are still missing there
	- Changes how all maps play, so try it separately
- Different blocked parts per altitude (now they count for the full height of the entity). Needed for arches
	- if an entity is on a decimal-height (so not exactly on an altitude, i.e. on a slope), the blocked parts of each altitude always count for 2 altitudes. so i.e. if an entity is 1x1 with height 2, and the lower cell blocks s wall and the higher cell blocks n wall, and then this entity is placed on a slope, then 3 cells are affected by it: (from bottom) cell 0 and 1 block s wall, and cell 1 and 2 block n wall
- Vision hitbox per cell [Full/None/Wall_N/E/S/W]
- Climbability per side, or even per cell (first version: an entity can be climbed on every side it blocks)

## Procedural Entities
- Clearly define what a procedural entity is and change implementation accordingly if needed
	- Currently there is just the hedge
	- I think it means any entity that with the following criteria:
		- Has it's mesh generated at runtime
		- Has dynamic dimensions in at least axis
			- Def defines which axis' are variable and the limits
			- or example hedge simply has a variable height
			- Later a shipping container for example could have variable everything
	- Procedural is independent from EntityRenderType!
		- So for example hedge has render type Batch
		- The shipping container would then probably have StandaloneGenerated

## Batch-Rendered entities
- Maybe one mesh per altitude level is no longer needed and we can make the same system like the wall meshes with vertex visibility for visibility and fog of war.
	- Then we could have one mesh per chunk.

## Interactable entities
One general system for everything that a [[Moving Entity]] can use to change its state. What works now: [[Interactable]]. Planned next steps:
- Later: use the [[Sliding Gate]] on maps
- Later: elevators and moving platforms (need entity nodes)
- Only for entities right at the way, no levers far away

- Generated door meshes should not use world space textures (because they move)

## Ladder as a normal entity
- Climbing it is already general (`ClimbProperties`). Special is only that it knows the node it leads to (`Target`), which decides its height and removes it when that node disappears
- Goal: only the bottom node, a side and a height, like a [[Fence]]. Then the `Ladder` class, `SourceLadders` and `TargetLadders` aren't needed anymore
- Ladders don't need to know about there top node, they can also exist as floating leading to nowhere.
	- With that they should no different from a "normal" entitiy and not need any extra handling
- Ladders should also be allowed on water
- "Use Ladder" in CTF would then look for climbs over an entity like that, instead of for ladders

## Entity collision
Which entities can share a [[Node|node]], see [[Entity]]. Now there is room for one entity in the center, and bushes ignore collisions.
- Static entities types: Like high grass, maize, foliage, debris, puddle
	- multiple static entities per node: one per type

## Entities
- More static entities (see following for inspiration):
	- project zomboid streams
	- fallout tactics streams
- Rework shader for entities
	- Allow option to use uv space instead of world space
		- Apply this to doors
- Make a list of material indexes colorable in editor
	- Save color in new attribute Color in entity and EntityData
	- all materials with an index present in the list will be given that color
	- Use for cars

## Def
- Somehow add a general validation method to detect when a Def type wasn't added to the DefDatabase, even though it is needed for another Def (so maybe make that a Def subclass can define a list of required other Def subclasses and if one them is empty when the first Def is added, throw a legible error)

## Climbing
-  Allow climbinging starting and stopping on slopes (uneven nodes)
	- Calculate climb distance according to center height of where climb starts/ends
	- This also includes climbing over sloped fences
- Generalize CostUp and CostDown and add it as a general attribute to ClimbingCategory (maybe make that to a Def?)
	- So the category strictly defines the cost of climbing too
	- right now it can be very hard to understand what costs how much and why
- Maybe: Split climbing transitions into steps, so characters can stop mid climb
	- 1 step per altitiude/climbable piece
	- Would require some invisible, vertical nodes
	- Would need to find a good UX solution to hover these nodes
	- While being at such a node, the moving entity should block all of these nodes above it as usual (so not 2 characters can not go into each other)
	- Cost calculation should be easier as the new ClimbingTransition would also be only across a single wall piece or fence piece
	- This would also allow characters to climb things where they can't get anywhere on top and just stick to the wall
		- in CTF this would maybe be OP as you could just get virtual immunity by sticking onto a wall

## Pathfinding & Navmesh
- Animation system for walking / climbing entities
	- silly with just hopping from one side to the other with slight rotation would probably already look fun
- Add flying entities
	- fleight height = fixed altitude
- (maybe) New pathfinding transition: Jumping
	- makes transition OVER nodes (up to 4 apart / 3 in between, with altitude limits according to max hop up / max hop down)
	- like this horizontal gaps can be closed (i.e. from roof to roof), or allows for jumping characters (with better jump than movement)
	- goes together with max hop up distance, and max hop down distance for altitude changes between jump source and target
	- Currently it feels like the biggest weakness of the navmesh system that you can't jump over tile gaps (i.e. from roof to roof if there is a 1 tile gap in between)
	- You can only jump to nodes you actively see

## Water
- Water shader (very small transparency, moving, foam when hitting terrain)
- Water flowing in one direction
- Waterfall