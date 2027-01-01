- **[[Node|Nodes]], small [[Entity|entities]] (hedges, [[Fence|fences]])**: combined into few meshes per [[Chunk]].
- **[[Wall|Walls]]**: combined into one mesh per [[Chunk]]. Hidden walls are left out and explored ones are darkened, so the mesh is redrawn when the [[Vision]] changes.
- **Other entities**: own GameObject with a Blender model ([[Making Entity Models]]) or a generated mesh.

[[Block Wall|Block walls]] are drawn 2 mm inside the block, so everything else on the edge is in front of them (no z-fighting).

Code: `MeshBuilding`, `Shaders`
