Stairs and bridges that the [[World Generation|world generator]] builds, in any width and style.

- **Stairs** lead from any altitude down to the ground, for example from the doors of a [[Shack]].
- **Bridges** lead over water, with stairs on both ends. They are straight, diagonal or curved, chosen at random, but the stairs are always straight. They have a random height. Small characters can swim below the highest ones. Some have a ladder on the side.
- Both have [[Fence|fences]] on the sides, on bridges up to 2 high. Above the terrain they are made of either [[Solid Body|solid blocks]] or [[Air Node|air nodes]], chosen at random.
- **Paths** wind randomly through the world and cross water with a bridge. Where it's too steep, like at a cliff, the terrain becomes a ramp. If the water is too wide, they end at the shore.
- A bridge can also be placed in the [[Block Editor]], as a feature on water.

The chance of each bridge shape is set in the style of the bridge (`WalkwayStyle.BridgeShapes`).

Code: `WalkwayGenerator.cs`, `PathGenerator.cs`
