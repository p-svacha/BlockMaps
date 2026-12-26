## Solid blocks
- [x] Merge ground and air nodes into one concept
- [x] [[Wall Column|Wall columns]]
- [x] [[Block Wall|Block walls]] replace cliffs
- [ ] Block tool: solid blocks anywhere, splitting and merging bodies, undersides, [[Vision Cutoff]] for ground (done, to be tested)
- [ ] [[Vision Cutoff]] can leave holes where a slope touches a body that is cut

## Wall instancing
- [ ] change wall instancing to be global for whole world instead of per chunk (compare performace)
- [ ] if performance is still bad (below 80 FPS on fy_pool_parcel), combine visible and fog of war buckets into one and set fog of war flag per instance (?)
- [ ] if still bad, combine materials into same bucket and change texture to array that can the be set
- [ ] fix color mode on walls
- [ ] port walltool preview to gpu instancing
- [ ] remove WallMeshGenerator
- [ ] remove Chunk.WallMeshes
- [ ] remove WallMaterialDef.RenderFunction
- [ ] adjust readme

## Next
- [ ] find better solution for z fighting (instead of offset)
- [ ] node material shader performance
- [ ] make walls and fences to entities
- [ ] entities have climbable property for every cell edge
