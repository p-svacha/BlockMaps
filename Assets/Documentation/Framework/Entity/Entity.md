---
aliases: [Entities]
---
Everything that stands on [[Node|nodes]]: rocks, trees, characters, items, [[Door|doors]], [[Ladder|ladders]].

- Defined by an `EntityDef` ([[Def]]): size, look, if it blocks movement and [[Vision]].
- Extra behaviour comes from [[Component|components]].
- Belongs to an [[Actor]].
- **Origin node**: the south-west corner of its footprint. **Occupied nodes**: all nodes it stands on.
- All occupied nodes must be connected without height gaps. If the terrain changes and they aren't anymore, the entity is removed.

Code: `Entity.cs`, `EntityDef.cs`, `EntitySpawner.cs` (random placement)
