
## General
- Move away completely from built-in render pipeline and go to URP

## Bugs
- In RoomPerspective cutoff mode, sometimes the edge of walls that should be invisible because of perspective still get rendered because adjacent wall does too (fog of war overlap)
- fix: water fill algorithm should stop after a while (like 1000 tiles?)
- fix arc for hop transitions - arc always has a height of 1 and going further down/up is just straight

## Known issues
- Camera MSAA Anti-Aliasing is causing black pixel artifacts on air node mesh seams that use the surface shader
	- so MSAA is turned off for now
- Surface blending in SurfaceShader isn't perfect (but good enough so it's usually not noticable)
- Vision flips between seeing and not seeing single things after a world update, if the rays go exactly between two diagonal hedges or walls (probably because both are hit at the same distance)

## Misc
- find better solution for z fighting (instead of offset)

## Vision
- Make vision radius of entities based on their dimensions (so i.e. 2x2 entities dont only use their origin node as source, giving more vision in that direction)
- Increase vision slightly when looking at things lower than you

## Diagonals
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

## World update
- Look at the whole [[World Update]]: why it needs FixedUpdate and several steps, and if there is a simpler way
	- A lot of time was already invested in this, it never worked without FixedUpdate and the steps
	- It is a long chain where each step needs the one before: meshes change, new colliders get created from them, entities get moved on top of the new colliders, then vision rays need all colliders to be up to date
	- First write down the full chain (what needs what), then decide
	- Goal would be an update that is done within one tick. Then the match in [[Multiplayer]] would no longer have to pause for doors and traps
- In the framework rework regarding ActorMemory and everything along with it we already implemented temporarily moving vision colliders to the last seen position to have an memory-acccurate vision preview
	- The code there might be relevant, because there we have to move colliders and shoot rays at the new colliders at the same time too
	- It works within one tick there with `Physics.SyncTransforms()`. Check first if the steps are only needed because Unity destroys the old meshes at the end of the frame, so their colliders are still there

## Performance
- Increase performance of detecting climb transitions on empty perlin map
	- maybe also other steps
	- Goal: 512 x 512 map (32 chunks) in 10 seconds preferred, 20 max. Now it takes like 50

## Nodes and walls
- Fences should be entities - climbability should be an inherent part of entities
	- Make any entity climbable on its sides (also for crates, containers and so on), fences are then the first to use it
	- Climbing should then ask entities, instead of checking fences and ladders separately
	- [[Entity Shape]] is the preparation for it, hedges already show how to draw them and how they work with [[Actor Memory]]
	- First measure how much slower many entities are than fences. Fences also follow slopes, and there can be several on one node
- 45° angles for walls and surfaces, would be make round shapes and corners way nicer
- stairs should have more steps when steeper (narrower therefore), step height should be constant
- New cover layer for Nodes (for EcosystemSimulation)
	- New CoverLayerDef
	- nodes can have different layers stacked on top of each other
	- examples are AutumnLeaves, Snow, Moss
- dig/tunnel?

## Entities clipping into terrain
- remove/make optional requirement that footprint needs to be fully connected. If it's not, then these just don't get added to occupied nodes
	- i need this i.e. so that rocks can clip into cliffs
	- THEN ALSO CHECK in blockmapnode.isImpassable if another nearby entity blocks this node according to its origin, size and shape
- Maybe this can also be solved by simply finally using the EntityPlacementType.FreeFloating, where entities float in 3D space and pathfinding impact gets resolved from there. Needs some analysis for sure how to best tackle this issue.

## Entity nodes
- So that entities are not always just blocking: crates, containers, logs and cars to walk on
- Do it right after climbable entities (see fences in nodes and walls), since most of them need climbable sides too
- Order: things that stand still, then elevators and platforms that stop at fixed places, then things that move freely
- [[Actor Memory]]: who remembers the entity also remembers its nodes. Transitions to removed nodes have to stay until the actor notices it
- If the entity gets removed or moved, characters and items on top fall onto the node below
- Nodes only have whole altitude steps, so things in between (car roofs, logs) need a small offset for how high characters stand
- make it possible to define invisible EntityNodes per entity
	- `List<EntityNodeData>`, where key is the local cell and value is the node altitudes
	- Can be defined up to 1 higher than entity height (like a crate has height 2, but a node could be defined at (0/2/0) with altitude (0,0,0,0) to make it walkable on top)
	- if it is forbid placing airnodes there
	- maybe an easy option to just add entity nodes everywhere at the top of the entity
	- EntityNodeData: Vector3Int pos, `Dictionary<Direction, int>` altitude, SurfaceDef surface
	- vision of entity node is based on entity
- add HoveredEntityNode to world
	- make it possible to add fences/other entites on EntityNodes
- same with invisible EntityWalls for climbability
	- `List<EntityWallData>`
	- EntityWallData = Vector2Int + Direction + WallMaterialDef
- Allow entites to have their own nodes
- Add static entities that include navmesh nodes (like a container or bridge)
- Allow static entities to be able to allow having moving entities on them
	- requires jumping update
	- add container

## Entity shape
What works now: [[Entity Shape]]. Still open:
- Walking diagonally past an entity that only blocks the center of its node (like trees)
	- The shape can already block only the center, but diagonals are built from the straight connections, so they are still missing there
	- Changes how all maps play, so try it separately
- Different blocked parts per altitude (now they count for the full height of the entity). Needed for arches
	- if an entity is on a decimal-height (so not exactly on an altitude, i.e. on a slope), the blocked parts of each altitude always count for 2 altitudes. so i.e. if an entity is 1x1 with height 2, and the lower cell blocks s wall and the higher cell blocks n wall, and then this entity is placed on a slope, then 3 cells are affected by it: (from bottom) cell 0 and 1 block s wall, and cell 1 and 2 block n wall
- Vision hitbox per cell [Full/None/Wall_N/E/S/W]

## Procedural Entities
- Clearly define what a procedural entity is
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
- Clean up batch rendered entities
- Move fence system to batch-rendered entities
	- Only if it cleanly works.
	- Since fences follow nodes it might be a bit more challenging
	- Might also require these first:
		- Entity vision hitboxes per cell
		- Entities can be climbable per cell wall
- They already work pretty well in general
- Need a solution for highlighting (i.e. in CTF later how is it displayed nicely in ability targeting when hovering an entity that is part of a batch render)
- Maybe one mesh per altitude level is no longer needed and we can make the same system like the wall meshes with vertex visibility.
	- Then we could have one mesh per chunk.

## Air Nodes
- Maybe one mesh per altitude level is no longer needed and we can make the same system like the wall meshes with vertex visibility.
	- Then we could have one mesh per chunk.


## Interactable entities
One general system for everything that a [[Moving Entity]] can use to change its state. What works now: [[Interactable]]. Planned next steps:
- Later: use the [[Sliding Gate]] on maps
- Later: elevators and moving platforms (need entity nodes)
- Only for entities right at the way, no levers far away

- Generated door meshes should not use world space textures (because they move)

## Entities
- Static entities types: Like high grass, maize, foliage, debris, puddle
	- multiple static entities per node: one per type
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

## Pathfinding & Navmesh
- Animation system for walking / climbing entities
	- silly with just hopping from one side to the other with slight rotation would probably already look fun
- Add flying entities
	- fleight height = fixed altitude
- New pathfinding transition: Jumping
	- makes transition OVER nodes (up to 4 apart / 3 in between, with altitude limits according to max hop up / max hop down)
	- like this horizontal gaps can be closed (i.e. from roof to roof), or allows for jumping characters (with better jump than movement)
	- goes together with max hop up distance, and max hop down distance for altitude changes between jump source and target
	- Currently it feels like the biggest weakness of the navmesh system that you can't jump over tile gaps (i.e. from roof to roof if there is a 1 tile gap in between)
	- You can only jump to nodes you actively see
-  Allow climbinging starting and stopping on slopes (uneven nodes)
	- Calculate climb distance according to center height of where climb starts/ends
- Maybe: Split climbing transitions into steps, so characters can stop mid climb
	- 1 step per altitiude/climbable piece
	- Would require some invisible, vertical nodes
	- Would need to find a good UX solution to hover these nodes
	- While being at such a node, the moving entity should block all of these nodes above it as usual (so not 2 characters can not go into each other)
	- Cost calculation should be easier as the new ClimbingTransition would also be only across a single wall piece or fence piece
	- This would also allow characters to climb things where they can't get anywhere on top and just stick to the wall
		- in CTF this would maybe be OP as you could just get virtual immunity by sticking onto a wall

## Destruction
- Add generic destruction animation that can be applied to all entities based on their model
	- entity model shatters, the debris then disappears
	- entity gets removed completely and world systems are updated (navmesh, vision, etc.)
	- basically just a version of existing entity removal with an animation
- Removed things need to stay drawn for an actor that explored them, until they see the node again. Else you instantly notice when something gets destroyed far away
	- Works for all entities, including hedges (see [[Actor Memory]])
	- Missing for walls: [[Actor Memory]] should remember removed ones too, with a vision collider that is only active in the vision preview
	- Missing for fences: solved once they are entities
	- Not planned for nodes of the terrain (air nodes, blocks), so they shouldn't be destroyable during a game

## Water
- Water shader (very small transparency, moving, foam when hitting terrain)
- Water flowing in one direction
- Waterfall