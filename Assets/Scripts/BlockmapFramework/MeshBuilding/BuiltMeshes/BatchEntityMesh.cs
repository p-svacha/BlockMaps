using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    public class BatchEntityMesh : ChunkMesh
    {
        public int Altitude { get; private set; }

        public void Init(Chunk chunk, int level)
        {
            OnInit(chunk);

            Altitude = level;
            gameObject.layer = chunk.World.Layer_ProceduralEntityMesh;
        }

        public override void SetVisibility(Actor activeVisionActor)
        {
            SetTileVisibility(coordinates => GetVisibilityOnAltitude(coordinates, Altitude, activeVisionActor));
        }
    }
}
