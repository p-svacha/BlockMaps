An [[Entity]] on one side of a [[Node]]. There can be one on each side.

- Blocks its side and can be [[Climbing|climbed]], except where the ground is sloped.
- Follows the slope of the node, and keeps doing so when the shape of the node changes.
- Doesn't block [[Vision]]. Always seen together with its node.
- A single post on a corner closes the gap between two fences. It is its own [[Def]].

Code: `FenceEntityDefs.cs`, `MeshGen_WoodenFence.cs`
