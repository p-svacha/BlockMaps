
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

## Misc
- find better solution for z fighting (instead of offset)

## Vision
- Currently there are 2 main issues with vision
	- It is not very performant, sometimes there's slightly noticeable FPS spikes when updating vision
	- It is too strict. Often things, that feel like should be visible from a characters perspective, are not. Mostly due to the 1-ray-rule per object. It should be a bit more lenient
- Walls adjacent to vision blocking entities should be visible if node is visible
	- maybe make walls on explored nodes also explored by default
- Vision blind spots: single nodes or wall columns sometimes stay hidden although they should be visible, because only their center is checked
	- shoot more rays at other points of the node / wall column, but only if the first one missed (idea was retired before because of performance)
	- Especially big entities should have multiple rays shot at them
	- nodes maybe shoot nodes at corners too?
- Make vision system optional
	- i.e. Ecosystem sim won't need it / can't afford its performance cost
- Make vision radius of entities based on their dimensions
- Currently, vision rays ALWAYS use Raycast.All. Check if that is really needed.
	- When thinking about it, checking vision on a vision-blocking object, Raycast should be enough. Either you hit the desired object and it is visible, or you don't and it is not.
		- This would go hand in hand with changing the vision system, so that vision is really checked for individual objects, and Look could no longer give vision to a random other thing when actually checking for a different thing. Because currently you might get vision to something, just because another thing is where it is and the ray to there hits the first thing. Or that was the case, not sure if it still is.
	- RaycastAll is still needed for see-through things ofc.
	- Also because vision updates can be kinda slow at times right now with many elements in range
- When standing on a rooftop at the very edge, inner walls below you on the same coordinate aren't visible currently. This feels wrong. Standing at an edge with a wall underneath you, that wall should be visible.
	- Also the node adjacent below should be visible for climb down (already is if right adjacent, so is ok)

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

## Performance
- Increase performance of detecting climb transitions on empty perlin map
	- maybe also other steps
	- Goal: 512 x 512 map (32 chunks) in 10 seconds preferred, 20 max. Now it takes like 50

## Nodes and walls
- Fences should be entities - climbability should be an inherent part of entities
	- Do it after the interactable entities. [[Entity Shape]] is the preparation for it, hedges already show how to draw them
	- Climbing should then ask entities too, instead of checking fences and ladders separately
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

## Interactable entities
One general system for everything that a [[Moving Entity]] can use to change its state, and that changes the [[Navmesh]] and [[Vision]] with it. Replaces the special code of the [[Door]]. Planned steps:
- Component for interactable entities
	- A state = rotation + position offset (both from the original position), and its own [[Entity Shape]] only if it really needs one
		- Door: same shape, other rotation. Sliding gate: same shape, other offset
		- The entity must count as being on all nodes that any of its states needs
	- Changing the state: animation (just moves from the old rotation and offset to the new ones), then navmesh + vision update at the end, then callback. Locked while moving
	- One vision collider per state, so the ones of the door are no longer special
	- Settings: duration, cost, required interaction skill (new attribute of moving entities, like climbing skill)
	- The door transition becomes a general "interact first, then walk" transition, whenever another state would free the way. So characters can also close an open door that blocks their way
	- Only for entities right at the way, no levers far away
- Sliding gate, 2-3 tiles wide: proves that the system is general
- One general interact ability in [[Capture The Flag]] instead of "use door", and interacting in the [[Block Editor]]
- Later: elevators and moving platforms (need entity nodes)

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

## Pathfinding & Navmesh
- Animation system for walking / climbing entities
	- silly with just hopping from one side to the other with slight rotation
- Add flying entities
	- fleight height = fixed altitude
- New pathfinding transition: Jumping
	- makes transition OVER nodes (up to 4 apart / 3 in between, with altitude limits according to max hop up / max hop down)
	- like this horizontal gaps can be closed (i.e. from roof to roof), or allows for jumping characters (with better jump than movement)
	- goes together with max hop up distance, and max hop down distance for altitude changes between jump source and target
	- Currently it feels like the biggest weakness of the navmesh system that you can't jump over tile gaps (i.e. from roof to roof if there is a 1 tile gap in between)
-  Allow climbinging starting and stopping on slopes
	- Calculate climb distance according to center height of where climb starts/ends

## Destruction
- Add generic destruction animation that can be applied to all entities based on their model
	- entity model shatters, the debris then disappears
	- entity gets removed completely and world systems are updated (navmesh, vision, etc.)
	- basically just a version of existing entity removal with an animation

## Water
- Water shader (very small transparency, moving, foam when hitting terrain)
- Water flowing in one direction
- Waterfall

## Possible project ideas with the framework
- EcosystemSimulation3D
- Solo/Squad RPG (like CDDA)
- Ironmon-like roguelike
