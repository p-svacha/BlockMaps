---
aliases: [Transitions]
---
A one-way connection from one [[Node]] to a neighbour. Each knows who can use it, what it costs and how the [[Moving Entity]] moves along it.

- **Walk**: edges are at the same height. Also diagonal.
- **Door**: walk through a closed [[Door]] and open it on the way.
- **Hop**: jump up or down to a neighbour, also over something low.
- **Single climb**: climb up *or* down to a node at another height.
- **Double climb**: climb up and down again, over a [[Wall]] or [[Fence]].

Walking costs depend on the [[Surface]], the slope and entities on the node.

Code: `Pathfinding/Transition`
