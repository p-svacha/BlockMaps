---
aliases: [Node Overlays]
---
A texture drawn on top of [[Node|nodes]], for example to show where a character can move or what is hovered in the [[Block Editor]]. The circle around a selected [[Entity]] is one too.

- Follows the shape of the nodes and never appears on anything else.
- The texture is repeated on every node or drawn once over an area.
- If a node is covered by [[Water]], the overlay is drawn on the water too.
- Unexplored nodes are skipped.

Entities and walls are highlighted with an [[Object Model]] instead.

Code: `NodeOverlay.cs`
