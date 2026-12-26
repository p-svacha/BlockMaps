The root object that contains everything: [[Node|nodes]], [[Wall|walls]], [[Fence|fences]], [[Entity|entities]], [[Water|water bodies]], [[Actor|actors]], [[Zone|zones]] and [[Room|rooms]].

- Split into [[Chunk|chunks]].
- Every change goes through it: `CanBuildX` checks, `BuildX` / `RemoveX` does it. All actions are documented in `IWorld`.
- After a change, a [[World Update]] refreshes meshes, [[Navmesh|navmesh]] and [[Vision|vision]] around it.
- Also knows what the mouse is currently hovering.

Code: `World.cs`, `IWorld.cs`
