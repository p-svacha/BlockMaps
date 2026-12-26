Refreshes everything after the [[World]] changed, only around the change. Spread over 3 fixed updates:

1. Remove [[Entity|entities]] that lost their footing, rebuild [[Block Wall|block walls]] and [[Wall Column|wall columns]], redraw the [[Chunk|chunks]].
2. Update [[Navmesh]] and entity positions.
3. Update [[Vision]].

The result is therefore not there immediately. Use the callback to react to it.

Code: `World.UpdateWorldSystems()`
