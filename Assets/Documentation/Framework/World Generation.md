A **world generator** is a list of steps that are run one after another, for example heightmap, surfaces, mesas, shrubs. The [[World Update]] for the full world runs once at the end.

- Generators place everything by the same rules as everyone else. What doesn't fit isn't built.
- Same seed = same world. Multiplayer relies on this, so only use `UnityEngine.Random`. Random values used by something else in the meantime change nothing (`RandomStream`).
- The terrain can have some areas with steep [[Slope|slopes]] and cliffs, for example in the forest.
- Generators can mark nodes with a [[Node Tag]], which projects can then react to.
- A **feature** is something that can be placed anywhere, like a [[Shack]] or a bridge (see [[Walkway]]).
- A **world modifier** is a single step that can be applied to an existing world in the [[Block Editor]].

Existing generators: Flat, Void, Simple Perlin, Forest, Desert, Pool Day.

Code: `MapGeneration`, terrain in `TerrainShaper.cs` and `TerrainFunctions.cs`
