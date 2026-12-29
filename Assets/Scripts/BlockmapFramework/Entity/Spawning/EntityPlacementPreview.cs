using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A colored model showing where an entity would be placed, green if it can be placed there and red if not.
    /// <br/>Only works for standalone entities.
    /// </summary>
    public class EntityPlacementPreview
    {
        private GameObject PreviewObject;
        private MeshFilter MeshFilter;
        private MeshRenderer MeshRenderer;
        private int GeneratedHeight;

        public EntityPlacementPreview(EntityDef def)
        {
            PreviewObject = new GameObject("EntityPlacementPreview");
            MeshFilter = PreviewObject.AddComponent<MeshFilter>();
            MeshRenderer = PreviewObject.AddComponent<MeshRenderer>();

            SetDef(def);
        }

        /// <summary>
        /// Changes the entity that is shown. Stays hidden until the next Show().
        /// </summary>
        public void SetDef(EntityDef def)
        {
            if (def.RenderProperties.RenderType == EntityRenderType.StandaloneModel) SetModel(def);
            else if (def.RenderProperties.RenderType == EntityRenderType.StandaloneGenerated) SetGeneratedMesh(def, def.Dimensions.y);
            else throw new System.Exception($"There is no placement preview for entities with RenderType {def.RenderProperties.RenderType}.");

            Hide();
        }

        private void SetModel(EntityDef def)
        {
            // Get the mesh and materials from the prefab
            MeshFilter prefabMeshFilter = def.RenderProperties.Model.GetComponent<MeshFilter>();
            MeshRenderer prefabMeshRenderer = def.RenderProperties.Model.GetComponent<MeshRenderer>();

            if (prefabMeshFilter != null && prefabMeshRenderer != null)
            {
                MeshFilter.sharedMesh = prefabMeshFilter.sharedMesh;
                MeshRenderer.sharedMaterials = prefabMeshRenderer.sharedMaterials;
                foreach (Material mat in MeshRenderer.materials) mat.SetFloat("_UseTextures", 0);
            }
        }

        private void SetGeneratedMesh(EntityDef def, int height)
        {
            GeneratedHeight = height;
            MeshBuilder meshBuilder = new MeshBuilder(PreviewObject);
            def.RenderProperties.StandaloneRenderFunction(meshBuilder, height, false, true);
            meshBuilder.ApplyMesh(addCollider: false);
        }

        /// <summary>
        /// Shows the preview where the entity would be spawned with the given (resolved) spawn properties.
        /// </summary>
        public void Show(EntitySpawnProperties spawnProps, EntitySpawnPositionProperties_CenteredOnPosition positionProps, bool canPlace)
        {
            EntityDef def = spawnProps.ResolvedDef;
            PreviewObject.SetActive(true);

            // Mesh
            if (def.RenderProperties.RenderType == EntityRenderType.StandaloneGenerated && spawnProps.ResolvedHeight != GeneratedHeight) SetGeneratedMesh(def, spawnProps.ResolvedHeight);

            // Transform
            if (spawnProps.ResolvedTargetNode == null) PreviewObject.transform.position = positionProps.GetFootprintCenter(spawnProps);
            else PreviewObject.transform.position = def.RenderProperties.GetWorldPositionFunction(def, spawnProps.World, spawnProps.ResolvedTargetNode, spawnProps.ResolvedRotation, spawnProps.ResolvedHeight, spawnProps.ResolvedMirrored);
            PreviewObject.transform.rotation = HelperFunctions.Get2dRotationByDirection(spawnProps.ResolvedRotation);
            PreviewObject.transform.localScale = def.RenderProperties.ModelScale;
            if (spawnProps.ResolvedMirrored) HelperFunctions.SetAsMirrored(PreviewObject);

            // Color
            foreach (Material mat in MeshRenderer.materials) mat.color = canPlace ? Color.green : Color.red;
        }

        public void Hide()
        {
            PreviewObject.SetActive(false);
        }

        public void Destroy()
        {
            GameObject.Destroy(PreviewObject);
        }
    }
}
