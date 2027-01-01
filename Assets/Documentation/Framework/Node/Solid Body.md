---
aliases: [Solid Column, Block]
---
The solid mass below a [[Node]], reaching from the node down to a flat bottom altitude.

- The node is always the top of the body.
- The outside faces are [[Block Wall|block walls]], created automatically.
- If the bottom is the map bottom, the node is a [[Ground Node]].

- Several bodies can be stacked on one [[Coordinates|coordinate]] with space between them. A tunnel is just such a space.

Bodies are built and removed in blocks of one altitude step:
- A block merges with the body below and above it. On a slope it fills the slope up flat.
- Removing a block in the middle splits the body in two. The upper part keeps everything standing on it.
- Entities, walls or water in the way prevent building. Entities on top or water next to it prevent removing, except entities that follow the ground (hedges, [[Fence|fences]]).

Changing the shape of the node does the same: raised fully into the body above, they merge. Flattened down to its own underside, it disappears.

Code: `World.BuildBlock()`, `World.RemoveBlock()`
