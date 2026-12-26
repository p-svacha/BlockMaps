---
aliases: [Entities]
---
Every object in the world that isn't terrain, [[Wall]] or [[Fence]]: rocks, trees, characters, items, [[Door|doors]], [[Ladder|ladders]].

- Defined by an `EntityDef` ([[Def]]): size, look, if it blocks movement and [[Vision]].
- Extra behaviour comes from [[Component|components]].
- Belongs to an [[Actor]].
- **Placement type**: where it is.
	- **Attached to node**: stands on one or more [[Node|nodes]]. The normal case.
	- **In inventory**: held by another entity, see [[Inventory]].
	- **Free floating**: anywhere in the air. Planned, not used yet.

Entities attached to nodes:
- **Origin node**: the south-west corner of its footprint. **Occupied nodes**: all nodes it stands on.
- All occupied nodes must be connected without height gaps. If the terrain changes and they aren't anymore, the entity is removed.

Code: `Entity.cs`, `EntityDef.cs`, `EntitySpawner.cs` (random placement)
