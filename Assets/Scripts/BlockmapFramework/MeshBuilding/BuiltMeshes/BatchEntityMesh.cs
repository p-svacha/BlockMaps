using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The mesh containing all batch entities of a chunk on one altitude that the active vision actor sees or remembers.
    /// </summary>
    public class BatchEntityMesh : ChunkMesh
    {
        public int Altitude { get; private set; }

        /// <summary>
        /// The entity that each triangle belongs to, for each submesh.
        /// </summary>
        private List<List<Entity>> TriangleEntities = new();

        public void Init(Chunk chunk, int level)
        {
            OnInit(chunk);

            Altitude = level;
            gameObject.layer = chunk.World.Layer_ProceduralEntityMesh;
        }

        /// <summary>
        /// Needs to be called after the entity has been drawn, with the amount of triangles that each submesh has now. All new ones belong to the entity.
        /// </summary>
        public void AddEntity(Entity entity, List<int> numTriangles)
        {
            while (TriangleEntities.Count < numTriangles.Count) TriangleEntities.Add(new List<Entity>());
            for (int i = 0; i < numTriangles.Count; i++)
                while (TriangleEntities[i].Count < numTriangles[i]) TriangleEntities[i].Add(entity);
        }

        public override void SetVisibility(Actor activeVisionActor)
        {
            SetTileVisibility(coordinates => GetVisibilityOnAltitude(coordinates, Altitude, activeVisionActor));
        }

        /// <summary>
        /// Returns the entity that was hit by a raycast hitting this mesh.
        /// </summary>
        public Entity GetEntityFromRaycastHit(RaycastHit hit)
        {
            // The triangles of all submeshes are numbered one after the other
            int index = hit.triangleIndex;
            foreach (List<Entity> submeshEntities in TriangleEntities)
            {
                if (index < submeshEntities.Count) return submeshEntities[index];
                index -= submeshEntities.Count;
            }
            throw new System.Exception($"Triangle {hit.triangleIndex} of {name} doesn't belong to any entity.");
        }
    }
}
