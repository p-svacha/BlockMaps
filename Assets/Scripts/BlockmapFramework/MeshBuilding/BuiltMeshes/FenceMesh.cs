using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    public class FenceMesh : ChunkMesh
    {
        public int Altitude { get; private set; }

        public void Init(Chunk chunk, int altitude)
        {
            OnInit(chunk);

            Altitude = altitude;
            gameObject.layer = chunk.World.Layer_FenceMesh;
        }

        public override void SetVisibility(Actor activeVisionActor)
        {
            SetTileVisibility(coordinates => GetVisibilityOnAltitude(coordinates, Altitude, activeVisionActor));
        }
    }
}
