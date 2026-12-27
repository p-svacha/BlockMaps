A [[Node]] that isn't flat. Its **steepness** is the biggest altitude difference between two corners next to each other (max. 4).

Straight slopes with certain [[Surface|surfaces]] (concrete, sidewalk, street) are **stairs**.

Each [[Moving Entity]] has a max. steepness for slopes and one for stairs. It can't enter steeper nodes at all, neither up nor down.

Code: `BlockmapNode.Steepness`, `IsStairs()`
