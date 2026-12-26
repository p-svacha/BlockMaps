using BlockmapFramework.MeshBuilding;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    public static class WaterMeshGenerator
    {
        /// <summary>
        /// The water planes on the map edge are drawn this much inside of the node. Must be bigger than the inset of block walls, so that the water is always behind them.
        /// </summary>
        private const float MAP_EDGE_INSET = 0.01f;

        public static void BuildFullWaterMesh(MeshBuilder meshBuilder, WaterBody water)
        {
            int waterSubmesh = meshBuilder.GetSubmesh(MaterialManager.BuildPreviewMaterial);

            foreach (DynamicNode node in water.CoveredGroundNodes)
            {
                MeshVertex sw = meshBuilder.AddVertex(new Vector3(node.WorldCoordinates.x, water.WaterSurfaceWorldHeight, node.WorldCoordinates.y), new Vector2(0f, 0f));
                MeshVertex se = meshBuilder.AddVertex(new Vector3(node.WorldCoordinates.x + 1, water.WaterSurfaceWorldHeight, node.WorldCoordinates.y), new Vector2(1f, 0f));
                MeshVertex ne = meshBuilder.AddVertex(new Vector3(node.WorldCoordinates.x + 1, water.WaterSurfaceWorldHeight, node.WorldCoordinates.y + 1), new Vector2(1f, 1f));
                MeshVertex nw = meshBuilder.AddVertex(new Vector3(node.WorldCoordinates.x, water.WaterSurfaceWorldHeight, node.WorldCoordinates.y + 1), new Vector2(0f, 1f));

                meshBuilder.AddTriangle(waterSubmesh, sw, ne, se);
                meshBuilder.AddTriangle(waterSubmesh, sw, nw, ne);
            }
        }

        public static void BuildWaterMeshForSingleNode(MeshBuilder meshBuilder, WaterNode node)
        {
            int waterSubmesh = meshBuilder.GetSubmesh(MaterialManager.LoadMaterial("Materials/NodeMaterials/Water"));

            float waterWorldHeight = node.WaterBody.WaterSurfaceWorldHeight;

            MeshVertex sw = meshBuilder.AddVertex(new Vector3(node.LocalCoordinates.x, waterWorldHeight, node.LocalCoordinates.y), new Vector2(0f, 0f));
            MeshVertex se = meshBuilder.AddVertex(new Vector3(node.LocalCoordinates.x + 1, waterWorldHeight, node.LocalCoordinates.y), new Vector2(1f, 0f));
            MeshVertex ne = meshBuilder.AddVertex(new Vector3(node.LocalCoordinates.x + 1, waterWorldHeight, node.LocalCoordinates.y + 1), new Vector2(1f, 1f));
            MeshVertex nw = meshBuilder.AddVertex(new Vector3(node.LocalCoordinates.x, waterWorldHeight, node.LocalCoordinates.y + 1), new Vector2(0f, 1f));

            meshBuilder.AddTriangle(waterSubmesh, sw, ne, se);
            meshBuilder.AddTriangle(waterSubmesh, sw, nw, ne);

            // Map edge planes
            BuildMapEdgePlane(meshBuilder, waterSubmesh, node, Direction.N, nw.Position, ne.Position);
            BuildMapEdgePlane(meshBuilder, waterSubmesh, node, Direction.E, ne.Position, se.Position);
            BuildMapEdgePlane(meshBuilder, waterSubmesh, node, Direction.S, se.Position, sw.Position);
            BuildMapEdgePlane(meshBuilder, waterSubmesh, node, Direction.W, sw.Position, nw.Position);
        }

        /// <summary>
        /// Builds the vertical plane that closes off the water on the given side if that side is at the map edge.
        /// </summary>
        private static void BuildMapEdgePlane(MeshBuilder meshBuilder, int submesh, WaterNode node, Direction side, Vector3 start, Vector3 end)
        {
            if (node.World.GetAdjacentGroundNode(node, side) != null) return;

            // Move plane inside
            Vector2Int inwards = HelperFunctions.GetDirectionVectorInt(HelperFunctions.GetOppositeDirection(side));
            Vector3 offset = new Vector3(inwards.x, 0f, inwards.y) * MAP_EDGE_INSET;
            start += offset;
            end += offset;

            meshBuilder.BuildPlane(submesh, start, end, new Vector3(end.x, 0f, end.z), new Vector3(start.x, 0f, start.z), Vector2.zero, Vector2.one);
        }
    }
}
