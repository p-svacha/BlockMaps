Finds the cheapest path between two [[Node|nodes]] with A* over the [[Navmesh]].

Paths are specific to a [[Moving Entity]], since costs and usable [[Transition|transitions]] depend on it. A path only uses what an [[Actor]] knows ([[Actor Memory]]), normally the one of the moving entity. A **path search** can also be limited to explored nodes.

The real world is checked before each step while walking. If something unknown is in the way, or the step costs more than planned, the entity stops there or looks for another way.

To find everything around a node, the path search spreads out from it, closest nodes first. It can be paused and continued, so a big [[World]] never causes a lag.

Code: `Pathfinder.cs`, `PathSearch.cs`, `NavigationPath.cs`, `PathStep.cs`
