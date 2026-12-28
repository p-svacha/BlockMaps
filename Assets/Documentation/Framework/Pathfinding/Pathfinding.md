Finds the cheapest path between two [[Node|nodes]] with A* over the [[Navmesh]].

Paths are specific to a [[Moving Entity]], since costs and usable [[Transition|transitions]] depend on it. It can be limited to nodes the [[Actor]] has explored, and nodes can be forbidden.

To find everything around a node, a **path search** spreads out from it, closest nodes first. It can be paused and continued, so a big [[World]] never causes a lag.

Code: `Pathfinder.cs`, `PathSearch.cs`, `NavigationPath.cs`
