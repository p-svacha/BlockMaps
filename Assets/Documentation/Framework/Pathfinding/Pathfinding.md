Finds the cheapest path between two [[Node|nodes]] with A* over the [[Navmesh]].

Paths are specific to a [[Moving Entity]], since costs and usable [[Transition|transitions]] depend on it. It can be limited to nodes the [[Actor]] has explored, and nodes can be forbidden.

Code: `Pathfinder.cs`, `NavigationPath.cs`
