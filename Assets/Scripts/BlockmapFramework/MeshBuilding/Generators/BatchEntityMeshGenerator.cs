using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    public static class BatchEntityMeshGenerator
    {
        /// <summary>
        /// Creates one mesh per altitude level with all given entities, each drawn on the given node.
        /// </summary>
        public static Dictionary<int, BatchEntityMesh> GenerateMeshes(Chunk chunk, Dictionary<Entity, BlockmapNode> entities)
        {
            Dictionary<int, BatchEntityMesh> meshes = new Dictionary<int, BatchEntityMesh>();

            foreach (IGrouping<int, KeyValuePair<Entity, BlockmapNode>> entitiesOnAltitude in entities.GroupBy(x => x.Value.BaseAltitude))
            {
                // Generate mesh
                GameObject meshObject = new GameObject("BatchEntityMesh_" + entitiesOnAltitude.Key);
                BatchEntityMesh mesh = meshObject.AddComponent<BatchEntityMesh>();
                mesh.Init(chunk, entitiesOnAltitude.Key);

                MeshBuilder meshBuilder = new MeshBuilder(meshObject);
                foreach ((Entity e, BlockmapNode node) in entitiesOnAltitude)
                {
                    e.Def.RenderProperties.BatchRenderFunction(meshBuilder, node, e.Rotation, e.Height, false);
                    mesh.AddEntity(e, meshBuilder.GetNumTriangles());
                }
                meshBuilder.ApplyMesh();
                mesh.OnMeshApplied();

                meshes.Add(entitiesOnAltitude.Key, mesh);
            }

            return meshes;
        }
    }
}
