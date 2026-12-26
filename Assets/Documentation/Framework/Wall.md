---
aliases: [Walls]
---
One wall piece on a side or corner of a single [[Coordinates|cell]]. Independent of [[Node|nodes]].

- **Shape** (`WallShapeDef`): solid, corner, window... Decides if it can be seen through.
- **Material** (`WallMaterialDef`): how it looks and how hard it is to [[Climbing|climb]].
- Walls above each other form a [[Wall Column]].
- [[Block Wall|Block walls]] are the special walls around solid ground.

Not the same as a [[Fence]], which belongs to a node.

Code: `Wall.cs`
