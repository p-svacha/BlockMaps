A **water body** covers a connected group of [[Ground Node|ground nodes]] up to its shore height. Each covered ground node gets a **water node** on top, which is a normal [[Node]] for moving (swimming) and [[Vision|vision]].

- Water spreads from the start node to all lower neighbours. It can't be placed where it would get too deep.
- Swimming entities are half below the surface, so they fit below things that are too low for them on land. Getting in and out of the water needs the full height.
- Only looks at the terrain, not at [[Wall|walls]].
- Entities and [[Air Node|air nodes]] below the surface are removed.

Code: `WaterBody.cs`, `WaterNode.cs`
