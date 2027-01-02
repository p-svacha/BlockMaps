What a [[Node]] is made of (grass, sand, concrete...). Defined in a `SurfaceDef` ([[Def]]):

- How it looks. Neighbouring surfaces can blend into each other.
- How fast you walk on it (max. 1, else [[Pathfinding]] breaks).
- Whether it is passable at all.
- Whether its [[Slope|slopes]] are stairs.
- Whether only an [[Entity Node]] can have it, like the bark of a log.

Code: `SurfaceDef.cs`
