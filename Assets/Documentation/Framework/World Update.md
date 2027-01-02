Refreshes everything after the [[World]] changed, only around the change. Only what the change can affect gets updated:

- **Terrain**: remove [[Entity|entities]] that lost their footing, rebuild [[Block Wall|block walls]] and [[Wall Column|wall columns]], redraw the [[Chunk|chunks]], update [[Navmesh]] and entity positions.
- **Entity or [[Wall]]**: only the [[Navmesh]] and what is drawn. All entities that were changed, removed or have fallen since the last update are done together.

All of this is done immediately. Only the [[Vision]] is collected and updated once at the end of the tick.

Code: `World.UpdateWorldSystems()`
