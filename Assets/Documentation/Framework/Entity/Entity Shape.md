The exact shape of an [[Entity]] within its dimensions. Only needed if it isn't a simple box.

- **Heights**: single [[Node|nodes]] can be lower than the rest, or not part of the entity at all (height 0).
- **Blocked parts**: what is blocked for [[Pathfinding]] on each node: the **center** (nobody can stand there), **sides** and **corners**. A blocked side also blocks its two corners. Only for entities that don't already block everything, like the [[Door]], the [[Fence]] and the [[Ladder]].
- **Nodes**: where you can walk on the entity ([[Entity Node]]). Either the whole top with one [[Surface]], or single nodes with their own altitudes, for example for a slope.

It turns and mirrors together with the entity. Blocked parts count for its full height. A character that hops high enough gets over it.

Code: `EntityShape.cs`, `EntityDef.Shape`, `Entity.Blocks()`
