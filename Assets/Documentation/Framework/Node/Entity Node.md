---
aliases: [Entity Nodes]
---
A [[Node]] that belongs to an [[Entity]], like the top of a crate. It can be walked on like any other node.

- Defined in the [[Entity Shape]], flat or as a slope, like the windshield of a car. It has to match the model, because nothing is detected automatically.
- Not drawn itself. The model of the entity is what you see.
- Appears and disappears together with its entity. Everything standing on it then falls down ([[Falling]]).
- Visible and explored exactly when its entity is ([[Vision]]). If the entity disappears unseen, its nodes are still remembered too ([[Actor Memory]]).
- To get up, the entity needs to be low enough to hop on or have sides that can be climbed ([[Climbing]]).
- Other entities can be placed on it, also another crate.

Entities with nodes can fall, but not move in other ways or have [[Entity State|states]].

Code: `EntityNode.cs`, `EntityNodeProperties.cs`, `World.CreateEntityNodes()`
