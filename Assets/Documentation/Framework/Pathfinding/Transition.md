---
aliases: [Transitions]
---
A one-way connection from one [[Node]] to a neighbour. Each knows who can use it, what it costs and how the [[Moving Entity]] moves along it.

- **Walk**: edges are at the same height. Also diagonal.
- **Interact**: something [[Interactable]] is in the way, like a closed [[Door]]. Use it first, then walk.
- **Hop**: jump up or down to a neighbour, also over something low. Uses the same arc as a [[Flight]].
- **Single climb**: climb up *or* down to a node at another height.
- **Double climb**: climb up and down again, over a [[Wall]] or [[Fence]].

Walking costs depend on the [[Surface]], the slope and entities on the node.

Code: `Pathfinding/Transition`
