Which parts of its [[Node|nodes]] an [[Entity]] blocks for [[Pathfinding]]. Most entities don't need one, they block everything (rocks) or nothing (bushes).

- Possible parts: the **center** (nobody can stand there), each **side** and each **corner**. A blocked side also blocks its two corners.
- Defined for each node of the entity. It turns and mirrors together with the entity.
- Counts for the full height of the entity. A character that hops high enough gets over it.

Used by the [[Door]] and the [[Ladder]], which both block one side.

Code: `EntityShape.cs`, `EntityDef.Shape`, `Entity.Blocks()`
