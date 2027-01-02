---
aliases: [Nodes]
---
A walkable tile. [[Entity|Entities]] stand on nodes and move between them.

- Has one altitude per corner, so it can be flat or a [[Slope]] (max. 4 steps).
- Has a [[Surface]].
- Can have [[Node Tag|tags]].
- Several nodes can be above each other on the same [[Coordinates|coordinate]].
- Holds the [[Transition|transitions]] to other nodes, which make up the [[Navmesh]].

Types:
- **Dynamic node**: the normal node, shape can be changed. With a [[Solid Body]] it is the top of something solid, without one it is an [[Air Node]]. The lowest one is the [[Ground Node]].
- **Water node**: surface of [[Water]].
- **[[Entity Node]]**: part of an entity, like the top of a crate.

Code: `BlockmapNode.cs`, `DynamicNode.cs`, `WaterNode.cs`, `EntityNode.cs`
