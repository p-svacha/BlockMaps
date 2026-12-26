using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The mesh containing all walls of a chunk, including the outside faces of solid blocks.
    /// <br/>Hidden walls are not part of the mesh and fog of war is stored in the vertices, so the mesh is redrawn whenever the visibility changes.
    /// </summary>
    public class WallMesh : ChunkMesh
    {
        public void Init(Chunk chunk)
        {
            OnInit(chunk);
            gameObject.layer = chunk.World.Layer_WallMesh;
        }

        public override void SetVisibility(Actor activeVisionActor)
        {
            MeshBuilder meshBuilder = new MeshBuilder(gameObject);
            WallMeshGenerator.DrawWalls(Chunk, meshBuilder, activeVisionActor);
            meshBuilder.ApplyMesh(addCollider: false); // Wall columns have the colliders
            OnMeshApplied();
            Renderer.receiveShadows = false;
        }
    }
}
