using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The model of one or more objects (entities or walls) the way the active vision actor knows them, or of something that could be placed.
    /// <br/>It is independent from what is already drawn in the world, so it can be drawn on its own in any material, also for objects that are part of a chunk mesh.
    /// </summary>
    public class ObjectModel
    {
        public List<ObjectModelPart> Parts { get; private set; } = new();

        /// <summary>
        /// Meshes that were generated for this model. They don't get destroyed by Unity on their own.
        /// </summary>
        private List<Mesh> GeneratedMeshes = new();

        #region Actions

        /// <summary>
        /// Adds an entity or wall that exists in the world or that the active vision actor still knows. Adds nothing if it isn't drawn right now.
        /// </summary>
        public void Add(IVisionTarget target)
        {
            if (target is Entity entity) AddEntity(entity);
            else if (target is Wall wall) AddWall(wall);
            else throw new System.Exception($"There is no model for {target}.");
        }

        private void AddEntity(Entity entity)
        {
            if (entity.IsStandaloneEntity)
            {
                foreach (MeshRenderer renderer in entity.GetDrawnRenderers()) Parts.Add(new ObjectModelPart(renderer.GetComponent<MeshFilter>().sharedMesh, renderer.sharedMaterials, renderer.localToWorldMatrix));
            }
            else if (entity.Def.RenderProperties.RenderType == EntityRenderType.Batch)
            {
                Actor actor = entity.World.ActiveVisionActor;
                if (entity.GetVisibility(actor) == VisibilityType.Unrevealed) return;
                AddBatchEntity(entity.Def, entity.GetLastSeenNode(actor), entity.Rotation, entity.Height);
            }
        }

        private void AddWall(Wall wall)
        {
            if (wall.GetVisibility(wall.Chunk.World.ActiveVisionActor) == VisibilityType.Unrevealed) return;

            MeshBuilder meshBuilder = new MeshBuilder();
            WallMeshGenerator.DrawWall(meshBuilder, wall, wall.Height);
            AddGeneratedPart(meshBuilder, Matrix4x4.Translate(wall.Chunk.WorldPosition));
        }

        /// <summary>
        /// Adds a wall that doesn't exist but could be built.
        /// </summary>
        public void Add(World world, Vector3Int globalCellCoordinates, Direction side, WallShapeDef shape, WallMaterialDef material, bool isMirrored)
        {
            MeshBuilder meshBuilder = new MeshBuilder();
            WallMeshGenerator.DrawWall(world, meshBuilder, globalCellCoordinates, world.GetLocalCellCoordinates(globalCellCoordinates), side, shape, material, isMirrored);
            AddGeneratedPart(meshBuilder, Matrix4x4.Translate(world.GetChunk(new Vector2Int(globalCellCoordinates.x, globalCellCoordinates.z)).WorldPosition));
        }

        /// <summary>
        /// Adds an entity that doesn't exist but would be spawned with the given (resolved) spawn properties.
        /// </summary>
        public void Add(EntitySpawnProperties spawnProps)
        {
            EntityDef def = spawnProps.ResolvedDef;
            BlockmapNode node = spawnProps.ResolvedTargetNode;

            if (node != null) Add(def, node, spawnProps.ResolvedRotation, spawnProps.ResolvedHeight, spawnProps.ResolvedMirrored);
            else if (spawnProps.PositionProperties is EntitySpawnPositionProperties_CenteredOnPosition position) AddStandaloneEntity(def, position.GetFootprintCenter(spawnProps), spawnProps.ResolvedRotation, spawnProps.ResolvedHeight, spawnProps.ResolvedMirrored);
        }

        /// <summary>
        /// Adds an entity that doesn't exist but could be placed on the given node.
        /// </summary>
        public void Add(EntityDef def, BlockmapNode originNode, Direction rotation, int height, bool isMirrored)
        {
            if (def.RenderProperties.RenderType == EntityRenderType.Batch) AddBatchEntity(def, originNode, rotation, height);
            else AddStandaloneEntity(def, def.RenderProperties.GetWorldPositionFunction(def, originNode.World, originNode, rotation, height, isMirrored), rotation, height, isMirrored);
        }

        private void AddBatchEntity(EntityDef def, BlockmapNode node, Direction rotation, int height)
        {
            MeshBuilder meshBuilder = new MeshBuilder();
            def.RenderProperties.BatchRenderFunction(meshBuilder, node, rotation, height);
            AddGeneratedPart(meshBuilder, Matrix4x4.Translate(node.Chunk.WorldPosition));
        }

        private void AddStandaloneEntity(EntityDef def, Vector3 position, Direction rotation, int height, bool isMirrored)
        {
            Quaternion worldRotation = HelperFunctions.Get2dRotationByDirection(rotation);

            if (def.RenderProperties.RenderType == EntityRenderType.StandaloneModel)
            {
                Vector3 scale = def.RenderProperties.ModelScale;
                if (isMirrored) scale.x *= -1f;
                Parts.Add(new ObjectModelPart(def.RenderProperties.Model.GetComponent<MeshFilter>().sharedMesh, def.RenderProperties.Model.GetComponent<MeshRenderer>().sharedMaterials, Matrix4x4.TRS(position, worldRotation, scale)));
            }
            else if (def.RenderProperties.RenderType == EntityRenderType.StandaloneGenerated)
            {
                MeshBuilder meshBuilder = new MeshBuilder();
                def.RenderProperties.StandaloneRenderFunction(meshBuilder, height, isMirrored);
                AddGeneratedPart(meshBuilder, Matrix4x4.TRS(position, worldRotation, Vector3.one));
            }
            else throw new System.Exception($"There is no model for entities with RenderType {def.RenderProperties.RenderType}.");
        }

        private void AddGeneratedPart(MeshBuilder meshBuilder, Matrix4x4 transform)
        {
            Mesh mesh = meshBuilder.BuildMesh();
            GeneratedMeshes.Add(mesh);
            Parts.Add(new ObjectModelPart(mesh, meshBuilder.Materials.ToArray(), transform));
        }

        /// <summary>
        /// Removes everything from the model. Also needs to be called when it is no longer used.
        /// </summary>
        public void Clear()
        {
            foreach (Mesh mesh in GeneratedMeshes) Object.Destroy(mesh);
            GeneratedMeshes.Clear();
            Parts.Clear();
        }

        #endregion

        #region Draw

        /// <summary>
        /// Draws the whole model in one material for this frame.
        /// </summary>
        public void Draw(Material material, Color? color = null)
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            if (color != null) properties.SetColor("_Color", (Color)color);

            foreach (ObjectModelPart part in Parts)
                for (int i = 0; i < part.Mesh.subMeshCount; i++)
                    Graphics.DrawMesh(part.Mesh, part.Transform, material, layer: 0, camera: null, submeshIndex: i, properties, castShadows: false, receiveShadows: false);
        }

        /// <summary>
        /// Draws the model for this frame as a preview for building it, green if it can be built there and red if not.
        /// </summary>
        public void DrawPreview(bool canBuild) => Draw(MaterialManager.BuildPreviewMaterial, canBuild ? Color.green : Color.red);

        #endregion
    }
}
