---
paths:
  - "Assets/Scripts/BlockmapFramework/**"
  - "Assets/Scripts/Helper/**"
---

# Framework reference

Paths are relative to `Assets/Scripts/BlockmapFramework`.

## Coordinates

- `WorldCoordinates` is a `Vector2Int`: its `y` is Unity's z (north). Altitude is a separate int; one altitude step is `World.NodeHeight` = 0.5 units. Wall cells are `Vector3Int(x, altitude, y)`.
- Chunks are 16x16 nodes. `LocalCoordinates` are within the chunk.
- Worlds are generated as a square starting at (0,0) (`NumNodesPerSide`), but `World.AddChunk` can extend them in any direction. Code working on existing worlds must handle negative coordinates and non-rectangular shapes: use `MinX/MaxX/MinY/MaxY` and `IsInWorld`.
- `Direction`: None, N, E, S, W, NE, NW, SE, SW. Sides are N/E/S/W, corners the rest. Node altitudes are `Dictionary<Direction, int>` over the 4 corners.
- `Parcel` is a rectangular 2D area (position + dimensions), used for generation and local updates.

## World elements

- `World` (`Base/World.cs`): owns id-keyed dictionaries of everything, hover state (`HoveredNode`, `HoveredEntity`, `NodeHoverMode8`...), actions, getters. Regions: Init, Update, Systems Update, Navmesh, Actions, Draw, Getters, Save / Load.
- Nodes: `BlockmapNode` > `DynamicNode` (shape can change), `WaterNode` (belongs to a `WaterBody`), `EntityNode` (belongs to an `Entity`, see below). A `DynamicNode` with `HasBody` is the top of a solid column reaching down to a flat `BottomAltitude`; without a body it is a thin floating "air node". The "ground node" (`IsGround`) is the one whose body reaches the map bottom, exactly one per coordinate (`GetGroundNode`). Bodies are changed in blocks of one altitude step with `World.BuildBlock` / `RemoveBlock`, which merge and split them. Two bodies never touch flatly, they are merged instead.
- `Wall` = `WallShapeDef` + `WallMaterialDef` on a side or corner of a 3D cell, independent of nodes. Walls stacked on the same side are grouped into a `WallColumn` (split at floors, gaps and see-through changes), which is derived state and not saved.
- Block walls: the outside faces of a `DynamicNode`'s solid body are also `Wall`s (`IsBlockWall`, `DynamicNode.BlockWalls`). They are generated automatically (`RebuildBlockWalls`), not saved, not in `World.Walls` and not found by `GetWall(s)`. Default material is `World.CliffMaterial`, single walls can be changed with `World.SetBlockWallMaterial` (saved in the node).
- `Entity` > `MovingEntity` (needs `Comp_Movement`, must be 1x1, max height 5). `Ladder` is an entity with its own class, doors are normal entities with `Comp_Interactable`. `OriginNode` is the SW corner.
- Entity nodes: defined in `EntityDef.Shape` (`TopSurface` for the whole top, `Nodes` for exact ones), created and removed by `World` together with the entity (`Entity.EntityNodes`, `CreateEntityNodes()`, `RemoveEntityNodes()`, which also removes everything on them). Saved like all nodes, `Entity.PostLoad()` adds missing ones. They have no mesh: hovering goes through the collider of the entity, `IsVisibleBy` / `IsExploredBy` are those of the entity, and `VisionCalculator` never aims at them. Entities with nodes can't move, leave the world, have states or become invisible. Whether a node fits somewhere: `World.IsSpaceFreeForNode()`.
- `Actor`: owner of entities and of a vision state. Id 0 is Gaia (neutral), 1 and 2 are the players.
- `Zone` (set of coordinates per actor, `ForbidsOwnEntities` keeps out entities of its actor, except the ones already inside when it was added, checked in `IsPassable(entity)`, `Transition.CanPass()` and `EntitySpawner`; can be removed at runtime with `World.RemoveZone()`), `Room` (nodes + interior walls).

## Updating the world

Each change updates the world immediately, so everything except the vision is up to date when the call returns. There are different ones depending on what changed:

- Terrain: `UpdateWorldSystems(parcel)` (`UpdateFullWorld()` for everything) removes entities whose footprint is no longer connected, rebuilds block walls and wall columns, redraws the meshes, then updates node centers, navmesh and entity positions (not of entities that are moving).
- Entity or wall: `UpdateWorldSystems(entity)` / `(wall)` only updates the navmesh, what is drawn and the vision, the terrain stays the same. Call it after changing what an entity blocks. Inside `World` there is an overload with the nodes an entity was on, for removing it.
- Vision is only collected (`UpdateEntityVisionDelayed()`) and calculated once at the end of `World.Tick()`.

The colliders have to be up to date for this: reuse a `MeshCollider` instead of replacing it, and deactivate a GameObject before `Destroy()`, because Unity only destroys at the end of the frame and rays would hit the old one too. After changing colliders, `Physics.SyncTransforms()` is needed before shooting rays.

`World.Initialize()` updates the full world once after generating or loading. Before that there is no navmesh, vision or passability (`EntitySpawner` handles this with `inWorldGen`).

## Entity lifecycle

- `World.SpawnEntity(...)`: `OnCreate` (creates comps, calls `OnCompInitialized` per comp), `OnCreated`, `preInit` callback, `Init` (`OnStartInitialization` ... `OnInitialized`), register (`OnRegister`). On load: `ExposeDataForSaveAndLoad`, `PostLoad` (`OnRegister`, `OnPostLoad`), `Init`.
- Subclasses override these hooks plus `OnTick()` and `Render(alpha)`, and cache their comps in `OnCompInitialized`.
- Comps react to what happens to their own entity through empty virtual hooks in `EntityComp` (`Tick()`, `OnEntityEntered()` when a moving entity reaches the center of one of its nodes, `OnRemoved()`), forwarded by `Entity`. Add new hooks there the same way when needed. Use C# events only to inform others.
- To randomly place entities use `EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(world) { Def, PositionProperties, Actor, ... })`.
- To place entities with the mouse use the same with `EntitySpawnPositionProperties_CenteredOnPosition`, and an `ObjectModel` for the green/red preview. `SpawnObjectTool` is the example.
- Two entities can share a node if they don't take up the same part (center, sides, corners) of it: `Entity.TakesUp()`, checked with `World.IsNodePartFree()`. Entities on node sides take up what they block, all others the center and the sides between their nodes, and with `EntityDef.IgnoresCollisions` nothing. Entities that are invisible for the placing actor (`Entity.IsInvisibleFor()`) never block.
- `Comp_States` (`Entity.States`, null if none): entity with several `EntityState`s, each with its own blocked parts, model rotation, offset and `PositionType` (altitude, null = from the render properties). The vision colliders move along when the state changes. `EntityDef.Dimensions` must include the nodes that any state needs. `ChangeState()` animates, `StateIndex` changes at the end together with the navmesh. `SetState()` changes it immediately. `LastSeenInfo.StateIndex` is what an actor knows. Use it for anything that can look or block differently, whoever changes it.
- `Comp_Interactable` (`Entity.Interactable`, null if none): lets characters change the state (icon, cost, skill, labels), always together with `Comp_States`. Content in `InteractableEntityDefs`, each needs an `Icon` (`Resources/UI/InteractableIcons`).
- To remove an entity during a tick use `World.MarkEntityToBeRemovedThisTick(e)`.
- `WorldPosition`/`WorldRotation` are the simulation state. Rendering interpolates from the `Prev` values.
- Attachments: `Entity.SetAttachments()` draws models, each with a color, on the `AttachmentPoints` of the entity's `EntityRenderProperties` (models look towards -z, several points per type are possible, chosen with `pointIndex`), or scatters many small models over the whole surface (`AttachmentProperties.Scatter`, `ScatterMeshGenerator`, needs no point). `GetAttachmentPosition()` returns where one is. Purely visual and not saved. `LastSeenInfo` remembers them for actors that don't see the entity anymore.
- Flights: `Entity.ShowFlight()` lets a standalone entity fly in an arc from a position to where it already is. Purely visual and not saved, only shown if the active vision actor sees the start and target node. The curve is `Arc`, which `HopTransition` also uses (there the entity really moves, by ticks).
- Render types: `NoRender`, `StandaloneModel`, `StandaloneGenerated` (function building a mesh), `Batch` (1x1, merged per chunk). Batch entities can have `PositionType.FollowGround` (`Def.FollowsGround`: hedges, fences): bottom and top follow the shape of the node, which can still be reshaped or removed with them on it. Use `GetMinAltitude(node, side)` / `GetMaxAltitude(node, side)` / `GetTopAltitudeAt(node)` for exact altitudes.

## Defs

- Load order in every project's start: `ClearAllDatabases()`, `AddAllGlobalDefs()`, project-specific `DefDatabase<T>.AddDefs(...)`, `ResolveAllReferences()`, `OnLoadingDone()`, `MaterialManager.InitializeBlendableSurfaceMaterial()`.
- A Def that reads `XDefOf.Y` in its initializer needs Y to be loaded earlier. Use a `GetDefs()` method rather than a static list in that case.
- `[DefOf]` classes are bound by reflection: field name must equal `DefName`, and there is one per Def type and project.
- Domain reload is off when entering play mode, so static fields keep their value while project defs are created again. Never store defs from a `GetDefs()` method in a static field, use a getter (`=>`) instead.
- `Base/Def` is the def system, `Defs/` has all framework def types and the shared content (`Global*Defs` classes). Project content goes in that project.
- `Def.Validate()` is strict: it throws on every setup that a system doesn't support, so a valid Def works everywhere. Add a check there for each new limitation.
- `Label` is lowercase (`LabelCap` for display, `LabelCapWord` for names of entities).
- Variants use the copy constructor: `new EntityDef(HumanBase) { ... }`. **When adding a property to `EntityDef`, `EntityRenderProperties` or a `CompProperties`, also add it to the copy constructor / `Clone()`**, else it is silently lost in derived defs.
- New Def type: `XDef : Def`, `XDefOf`, `XDefs` (files: see `CLAUDE.md`), and `AddDefs` in the project's start (or `AddAllGlobalDefs`).

## Movement attributes

Everything pathfinding needs to know about an entity is a virtual getter on `MovingEntity` (`CanMove`, `CanSwim`, `ClimbingSkill`, `MaxHopUpDistance`, `MaxSlope`, `WalkingAptitude`...), by default read from `CompProperties_Movement`. Projects override the getters to calculate them, e.g. `CtfCharacter` from skills. Skills and modifiers themselves belong to the project. Aptitudes divide the cost. `RoughGroundAptitude` only divides what slow surfaces and entities (`MovementSlowdown`) cost more than normal ground, read the result with `BlockmapNode.GetMovementSpeedModifier(entity)`. `InteractionAptitude` divides the cost of interactables (`Comp_Interactable.GetCost(user)`).

## Navmesh and pathfinding

- `World.Navmesh` (`Pathfinding/Navmesh.cs`) decides which transitions exist and creates them, updated by the world update. New transition types are created there. Passability and headspace belong to the node.
- Each node holds `Transitions` to other nodes: `AdjacentWalkTransition`, `InteractTransition` (an interactable entity like a closed door is in the way and gets changed first, if `MovingEntity.InteractionSkill` is enough; not in `WalkTransitions`), `HopTransition`, `SingleClimbTransition`, `DoubleClimbTransition`. Each implements passability, cost and the per-tick entity movement.
- What an entity blocks: everything (`EntityDef.Impassable`) or only some parts of its nodes (`EntityDef.Shape.BlockedParts`: center, sides, corners, defined for rotation N). Always ask with `Entity.Blocks(node, part)`, don't check for special entity types.
- `Transition.CanPass(entity)` only checks the entity (skills, headspace, zones). Everything about the world is decided when the navmesh creates it.
- Transitions are recreated on navmesh updates. `BlockmapNode.Transitions` is the real world, `GetTransitions(actor)` what the actor knows (`ActorMemory` keeps the old ones of unseen changes, see `UnseenNavmeshChange`). Movement costs work the same: `GetMovementCost(entity, knownBy)`, null = real. `NavigationPath.KnownBy` is whose knowledge a path and its cost are based on. `BlockmapNode.MovementSlowdown` (shrubs) is part of the navmesh, so it only changes together with it. Rules use the real ones, everything that plans or is shown to the player uses the known ones. Same for `IsPassable(entity, knownBy)`. Bots can use the real ones where nobody would notice.
- Each unseen navmesh change has a cause (`UnseenNavmeshChange.Cause`): an actor notices it when they see that entity or wall, or notice that it's gone. Without a cause (terrain) when they see the node.
- `IClimbable`: walls (including block walls) and `ClimbableEntitySide`, which is one side of an entity whose Def has `ClimbProperties` (fences, ladders). Such entities are climbable on every side they block. Entities that follow the ground only where the side is flat.
- `Pathfinder.GetPath(entity, from, to, knownBy)` returns a `NavigationPath` or null, based on what the actor `knownBy` knows (default: the one of the entity). Move entities with `Comp_Movement.MoveTo(node)` (finds another way if something unknown blocks it) / `MoveAlong(steps)` (stops there) and the event `OnStopMoving` (also fired when stopped before the target, can be right away). Each `PathStep` only has the next node and the planned cost, the real transition is looked up when it starts. `WalkedCost` is what it really cost. `Stop()` ends a movement immediately, clean only when a node is reached. `StopAtNextNode()` can be called anytime (`MovingEntity.CanStopOn()` decides which nodes are allowed).
- `PathSearch` finds the cheapest paths from one node to everything around it, closest first. `Continue()` takes limits (cost, number of nodes, target) and can be called again to search further. Everything that needs more than one known target uses it (`IsInRange()`, `GetNodesInRange()`, possible moves in CTF). Create a new one after changes in the world. It takes `knownBy` too, or `useRealWorld` for rules that must be the same for everyone.
- Headspace: compare it with `Entity.GetRequiredHeadspace(node)`, not with `Height`, because swimming entities need less.
- Surface speed modifiers must be in (0, 1], otherwise A* breaks.

## Vision

- Ray-based against dedicated vision collider layers. Per actor: `Visible`, `FogOfWar` (explored), `Unrevealed`. Targets implement `IVisionTarget`. `VisionCalculator` shoots the rays (each one is aimed at one target and can only reveal that one, everything else it hits can only block it; entities are aimed at through `Entity.VisionColliders`) and collects what an entity sees (`VisionData`), `Entity.UpdateVision()` applies it. `World.VisionMode` (saved, `SetVisionMode()`): `Off` (everything visible for everyone, nothing calculated or remembered), `SingleRay`, `MultiRay` (default, more rays for everything missed) or `XRay` (distance check only). For speed, the first rays are shot together (`ShootRays()`, uses all CPU cores), and additional ones are skipped if the same collider is in the way again (`LookPast()`). `Entity.SetVisionModeOverride()` (starting value from the `EntityDef`, null = same as the world, never `Off`) changes it for one entity. Read `Entity.VisionMode`. Visibility checks for an actor start with `World.SeesEverything(actor)`.
- Walls are seen per `WallColumn`: seeing one wall reveals the whole column, which also has the vision collider. The vision state itself is stored in the walls, so it survives rebuilding the columns. Block walls are also revealed by the node on top and the node in front of them, and seeing one explores these nodes (`WallColumn.ExploredNodes`, not the node on top if a wall stands on that edge). Nodes hit from below are only explored (`VisionCalculator` orders nodes before things starting at the same height, then the target).
- Removed walls (`Wall.IsRemoved`) stay known for all actors that explored them (`IsExploredBy`) until they see the place, so walls don't need `ActorMemory`. Each has its own `WallColumn` (`IsRemoved`) in `Chunk.WallColumns`, with a collider on `Layer_RemovedWallCollider` that only previews and mouse hovering hit. They are not in `World.Walls` and not found by `GetWall(s)`; for drawing use `GetWallKnownBy(actor, ...)`. `World.HoveredWall` can be one.
- Vision cutoff also cuts solid bodies (`DynamicNode.IsHiddenByVisionCutoff`), `WallMeshGenerator` closes them with a flat face.
- `World.ActiveVisionActor` is whose view is rendered; null means everything is shown.
- `World.ShowVisionPreview(entity, node)` / `HideVisionPreview()`: draws what an entity would see from a node (`Entity.GetVisionFrom()`). Can be called every frame. Only `GetVisibility()` of nodes and walls uses it, to choose between `Visible` and `FogOfWar`. Never use it for rules or AI. It is based on what the actor knows: `VisionCalculator` ignores everything unexplored (`IsIgnored()`), and for the time of the calculation, the vision colliders of entities are where and in the state the actor last saw them (`ActorMemory.GetOutdatedInfos()`). Inside of it, get everything about other entities through its getters (`GetEntitiesOn()`, `GetOccupiedNodes()`, ...), never directly.
- `Entity.VisibilityMode` (starting value from the `EntityDef`, changed with `SetVisibilityMode()`): `Normal`, `Invisible` (only seen by its own actor, and by entities with `SeesInvisible` that have it in their vision) or `Revealed` (seen by everyone). Ask with `IsVisibleBy(actor)` / `IsHiddenFrom(actor)`. Rules that must be the same for all clients use `IsInvisibleFor(actor)`, which ignores who sees it. `CurrentVision.SeesInvisible` is what counts, so call `UpdateVision()` when `SeesInvisible` changes.
- `Actor.Memory` (`ActorMemory`): where and how the actor last saw each entity (`LastSeenInfo`). Changed with `Remember()` / `Forget()`, corrected in `OnNodesSeen()` when the remembered place is seen. Also has the old navmesh (see pathfinding). `EntityDef.ExploredBehaviour` decides what happens if the entity isn't there anymore (`ForgetWhenGone` default, set `KeepLastSeen` for characters).
- Removed entities (`Entity.IsRemoved`, `IsInWorld` is false) keep their model until no actor remembers them. `World.HoveredEntity` can be such an entity. `World.GetEntitiesKnownBy<T>(actor)` includes them, `GetAllEntities()` doesn't. Same for batch entities (hedges): `Chunk` draws the ones that the active vision actor knows, where they last saw them, and redraws them when that changes. `OriginNode` is null after `World.RemoveEntity()`. Held items are dropped and a running state change ends.
- Entities without a position have no `OriginNode` and no `OccupiedNodes`: `EntityPlacementType.OutsideWorld`, used by inventories (`Holder` is set, `IsInInventory`) and `World.TakeOutOfWorld()` / `PutIntoWorld()`. Check with `Entity.IsInWorld`.
- Entities that are only explored may already be elsewhere or have no position anymore. For everything shown to the player, use `GetLastSeenInfo(actor)`.

## Rendering

- Nodes and batch entities: combined meshes per chunk (nodes per layer, batch entities per altitude; `BatchEntityMesh` knows the entity of each triangle for hovering), built with `MeshBuilder` in `MeshBuilding/Generators`. Per-node values (visibility, zones) are arrays in material property blocks, read by the node shaders in `Shaders/`. Node layer = index from bottom to top on its coordinate (`Chunk.DynamicNodes`), layer 0 is ground. Each `NodeMesh` has max 1 node per coordinate.
- Air nodes are drawn as thin slabs hanging below their altitude (`NodeMeshGenerator`), purely visual.
- Standalone entities: fog of war and player color are a tint, which only works for materials with an entity shader (`_TintColor`).
- Walls: one `WallMesh` per chunk, built by `WallMeshGenerator` and redrawn in `Chunk.SetVisibility` (not in `DrawMeshes`): unrevealed walls are left out, fog of war is stored per vertex in UV2 and read by `WallShader`. Identical solid/corner walls above each other in a column are drawn as one piece. Block walls are only single faces drawn slightly inside the block to avoid z-fighting. The mesh has no collider, `WallColumn` has the vision colliders.
- `ObjectModel`: the meshes, materials and transforms of any entity (as the active vision actor knows it), wall, or something that could be placed, no matter how it is drawn in the world. `Draw(material)` shows it for one frame with `Graphics.DrawMesh`, which shows mirrored models inside out, so the materials for it need `Cull Off`. Owners reuse one instance: `Clear()`, `Add()`, `Draw()` each frame, and `Clear()` at the end, because it owns generated meshes. Used for previews (`DrawPreview()`) and highlights, so mesh generators never need to know what they are used for.
- `World.SetHighlighted(target, HighlightType)`: draws a tint over an entity or wall (`Strong` = pulsing, `Weak` = steady and light, for everything that can be chosen) as long as the active vision actor knows it. Highlight all walls of a `WallColumn` to highlight the column.
- `World.DestroyObjects(targets, hitFrom)` removes entities and walls like `RemoveObject()` and lets them shatter. For things that get destroyed during a game, use it instead of removing. `ShatterEffect` cuts the `ObjectModel` into `ShatterPiece`s, which are drawn with `Graphics.DrawMesh`, have no colliders and use unsynced randomness. Only created for what the active vision actor sees right now, so nothing may depend on them. Terrain can't be destroyed, because actors don't remember removed nodes.
- `NodeOverlay`: draws a texture in a color on nodes, for all node highlights, the hovered node in the editor tools and the circle around a selected entity. Either once per node or once over an `area` (`Rect` in world coordinates). It uses a copy of the node surfaces, so it follows their shape and works for every node type. Skips hidden nodes and includes the water on covered nodes. Everything that shows an overlay has its own instance, calls `Draw()` once per frame (never twice with the same instance) and `Clear()` at the end. `isOnTop` for markers over other overlays.
- Lines and markers in the world (path preview, `NavmeshVisualizer`) use `MaterialManager.LineMaterial`. Never `Sprites/Default`: entity shaders are in the transparent queue, so anything else there is hidden or not depending on the camera angle.
- `World.NodeVersion` increases when nodes are redrawn. Use it to know when something made from node surfaces is outdated.
- Material folder conventions are in `_readme.txt` files in `Assets/Resources/Materials/*`, the Blender model workflow in `Assets/Documentation/Guides/Making Entity Models.md`.

## Save / load

`SaveLoadManager` uses one method, `ExposeDataForSaveAndLoad()`, for both directions, with `SaveOrLoadPrimitive/Def/Reference/...(ref field, "label")`. Values must be fields (passed by `ref`). The XML reader only moves forward, so **order matters and new or reordered entries break existing save files**. Classes need an empty constructor. Rebuild derived state in `PostLoad()`.

## World generation

- `WorldGenerator` subclasses return a list of steps from `GetGenerationSteps()`; one step runs per `UpdateGeneration()` call. Use `TerrainShaper.ApplyHeight()` (terrain with steep slopes and cliffs in masked areas), `TerrainFunctions` (`SmoothOutside()` around a parcel, `SmoothAlong()` for ramps along nodes), `ScatterEntities()`, the heightmap helpers and `UltimateNoiseLibrary` noises.
- Use `UnityEngine.Random` only, since it is seeded (multiplayer relies on identical maps). Each step runs inside the `RandomStream` of the generator, so random values used elsewhere between two steps change nothing. Use a `RandomStream` for everything that has to be the same for the same seed. `HelperFunctions.GetRandomEnumValue` is not seeded.
- New generators must be added to `BlockEditor.Generators` (and `CtfMatch.WorldGenerators` for CTF).
- `ParcelWorldGenerator` splits the map into parcels filled by `ParcelGenerator`s (XCOM-like). `MapGenFeatureDef` is a placeable feature such as the shack. Stairs and bridges: `WalkwayGenerator.GetStairs()` / `GetBridge()` plan them (null = not possible), `Build()` builds the plan in a `WalkwayStyle`, out of solid blocks or air nodes (`Walkway.IsSolid`). `WalkwayStyle.BridgeShapes` has the weight of each bridge shape (straight, diagonal, curved). Paths that cross water with bridges: `PathGenerator.DrawPath()`, then once `MakePathsWalkable()` for ramps through steep terrain, after everything else that changes the terrain.
- Place everything by the normal rules: entities with `EntitySpawner.TrySpawnEntity()`, and `BuildWall()` (returns null), `BuildLadder()` and others of `World` refuse what is not possible. Call `node.RecalculatePassability()` before checking a ladder, because it is not up to date during generation.
- Tag nodes with `NodeTags.NO_SPAWN` where nothing should spawn, for example places that can't be reached.
