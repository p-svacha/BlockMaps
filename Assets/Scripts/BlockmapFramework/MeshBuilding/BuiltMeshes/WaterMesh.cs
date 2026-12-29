using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Represents all water body parts that are on one chunk.
    /// </summary>
    public class WaterMesh : ChunkMesh
    {
        public void Init(Chunk chunk)
        {
            OnInit(chunk);

            gameObject.layer = chunk.World.Layer_WaterMesh;
        }

        public void Draw()
        {
            MeshBuilder meshBuilder = new MeshBuilder(gameObject);

            foreach (WaterNode node in Chunk.GetAllWaterNodes())
            {
                WaterMeshGenerator.BuildWaterMeshForSingleNode(meshBuilder, node);
                node.SetMesh(this);
            }

            meshBuilder.ApplyMesh();
            OnMeshApplied();
        }


        public override void SetVisibility(Actor activeVisionActor)
        {
            SetTileVisibility(coordinates => GetVisibility(coordinates, activeVisionActor));
        }

        /// <summary>
        /// Water is drawn according to the visibility of the ground below.
        /// </summary>
        private VisibilityType GetVisibility(Vector2Int worldCoordinates, Actor activeVisionActor)
        {
            DynamicNode groundNode = World.GetGroundNode(worldCoordinates);
            if (groundNode == null) return VisibilityType.Unrevealed;
            if (groundNode.WaterNode != null && groundNode.WaterNode.IsHiddenByVisionCutoff) return VisibilityType.Unrevealed;
            if (groundNode.IsVisibleBy(activeVisionActor)) return VisibilityType.Visible;
            if (groundNode.IsExploredBy(activeVisionActor)) return VisibilityType.FogOfWar;
            return VisibilityType.Unrevealed;
        }
    }
}
