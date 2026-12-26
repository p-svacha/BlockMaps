- **[[Node|Nodes]], [[Fence|fences]], small [[Entity|entities]]**: combined into few meshes per [[Chunk]].
- **[[Wall|Walls]]**: GPU instanced, so the same mesh is drawn many times.
- **Other entities**: own GameObject with a Blender model ([[Making Entity Models]]) or a generated mesh.

[[Block Wall|Block walls]] are drawn 2 mm inside the block, so everything else on the edge is in front of them (no z-fighting).

Code: `MeshBuilding`, `ChunkWallInstancedRenderer.cs`, `Shaders`
