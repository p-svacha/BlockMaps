---
aliases: [Node Tags, Tag, Tags]
---
A simple text label on a [[Node]], for example `NO_SPAWN`. A node can have any number of them.

Tags let [[World Generation|world generators]] mark areas without knowing who uses them. The generator only sets the tag, each project decides what it means. So the same generator works in the [[Block Editor]] and in [[Capture The Flag]].

- Random [[Entity]] placement can avoid nodes with certain tags.
- Terrain smoothing can skip them.
- Tags are saved with the world.

Code: `BlockmapNode.AddTag()`, `BlockmapNode.HasTag()`, `NodeTags.cs`, `EntitySpawnProperties.ForbiddenNodeTags`
