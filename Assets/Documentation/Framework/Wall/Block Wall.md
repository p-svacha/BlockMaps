---
aliases: [Block Walls, Cliff]
---
The outside faces of a [[Solid Body]], for example the cliff between a high and a low [[Ground Node]]. They are real [[Wall|walls]], but created automatically.

- Default material is the cliff material of the [[World]]. Single walls can get another one (middle click with the wall tool), which is saved in the [[Node]].
- When a node is raised, new walls take the material of the topmost one on that side.
- Always solid, no windows.
- Take over the [[Vision]] state of the node on top and the node in front.
- Hitting one with a vision ray explores both of these nodes.

Code: `DynamicNode.RebuildBlockWalls()`
