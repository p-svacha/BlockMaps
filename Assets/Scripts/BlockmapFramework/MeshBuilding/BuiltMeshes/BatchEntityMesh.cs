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
        /// All entities in this mesh by the world coordinates they are drawn on.
        /// </summary>
        private Dictionary<Vector2Int, Entity> Entities = new();

        public void Init(Chunk chunk, int level)
        {
            OnInit(chunk);

            Altitude = level;
            gameObject.layer = chunk.World.Layer_ProceduralEntityMesh;
        }

        public void AddEntity(Entity entity, BlockmapNode node)
        {
            Entities[node.WorldCoordinates] = entity;
        }

        public override void SetVisibility(Actor activeVisionActor)
        {
            SetTileVisibility(coordinates => GetVisibilityOnAltitude(coordinates, Altitude, activeVisionActor));
        }

        /// <summary>
        /// Returns the entity that is drawn on the given coordinates, or null if there is none.
        /// </summary>
        public Entity GetEntity(Vector2Int worldCoordinates) => Entities.TryGetValue(worldCoordinates, out Entity entity) ? entity : null;
    }
}
