WHERE TO GET TEXTURES
- https://polyhaven.com/textures
- https://ambientcg.com/

WHAT TO DOWNLOAD
1K, JPG, single files (no Blend, glTF, MaterialX, EXR or packed AO/Rough/Metal).
Put them in a new folder here.

WHERE THE FILES GO IN THE MATERIAL
Easiest is to duplicate an existing material in Materials/NodeMaterials (surfaces) or Materials/WallMaterials (walls).

Polyhaven          ambientCG             Slot in material
Diffuse (diff)     _Color                Texture
Normal GL (nor_gl) _NormalGL             Normal Map (Normal Strength 0 = flat)
Rough (rough)      _Roughness            Roughness Texture
AO (ao)            _AmbientOcclusion     Ambient Occlusion Map (tick "Use Ambient Occlusion?")
Metal (metal)      _Metalness            Metallic Map (only metals have one, else leave the slot empty)
Displacement       _Displacement         Height Map (optional, only has an effect with Height Power > 0)

- Use Normal GL, not DX (with DX, bumps look like dents).
- Color: set it to about the average color of the texture. It is shown when textures are turned off.
- Clear slots that still have a texture of the material you duplicated.
- Surfaces that blend into others (SurfaceRenderType.Default_Blend) also have to be in BlendSurfaceReferenceMaterials and need 1024x1024 textures.

USE IT IN THE GAME
Add a SurfaceDef (GlobalSurfaceDefs.cs) or WallMaterialDef (GlobalWallMaterialDefs.cs) with the name of the material as MaterialName.
