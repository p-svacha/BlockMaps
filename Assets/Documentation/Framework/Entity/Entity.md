---
aliases: [Entities]
---
Every object in the world that isn't terrain or [[Wall]]: rocks, trees, characters, items, [[Fence|fences]], [[Door|doors]], [[Ladder|ladders]].

- Defined by an `EntityDef` ([[Def]]): size, look, if it blocks movement ([[Entity Shape]]) and [[Vision]].
- Can be made climbable with a few values, see [[Climbing]].
- Extra behaviour comes from [[Component|components]].
- Belongs to an [[Actor]].
- **Placement type**: where it is.
	- **Attached to node**: stands on one or more [[Node|nodes]]. The normal case.
	- **Outside of the world**: still exists, but is nowhere until it is placed again. Nobody sees it and it sees nothing. For example everything in an [[Inventory]].
	- **Free floating**: anywhere in the air. Planned, not used yet.

Entities attached to nodes:
- **Origin node**: the south-west corner of its footprint. **Occupied nodes**: all nodes it stands on.
- All occupied nodes must be connected without height gaps. If the terrain changes and they aren't anymore, the entity is removed.
- When placing with the mouse, the footprint is centered on the mouse. With an even size (2x2) it depends on the hovered part of the node to which side it extends.

Code: `Entity.cs`, `EntityDef.cs`, `EntitySpawner.cs` (random placement)
