using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    public static class MeshGen_WoodenFence
    {
        private const float WIDTH = 0.1f; // Of the top beam, everything else is centered below it
        private const float TOP_BEAM_HEIGHT = 0.07f;

        private const float POLE_WIDTH = 0.07f;
        private const int NUM_POLES = 2;

        private const float RAIL_HEIGHT = 0.05f;
        private const float RAIL_WIDTH = 0.035f;
        private const int NUM_RAILS_PER_ALTITUDE = 1; // Including the top beam

        public static void DrawMesh(MeshBuilder meshBuilder, BlockmapNode node, Direction side, int height, bool isPreview)
        {
            if (HelperFunctions.IsSide(side)) DrawSide(meshBuilder, node, side, height, isPreview);
            else if (HelperFunctions.IsCorner(side)) DrawCorner(meshBuilder, node, side, height, isPreview);
            else throw new System.Exception("Invalid side " + side.ToString());
        }

        private static void DrawSide(MeshBuilder meshBuilder, BlockmapNode node, Direction side, int height, bool isPreview)
        {
            int submesh = meshBuilder.GetSubmesh(isPreview ? MaterialManager.BuildPreviewMaterial : MaterialManager.LoadMaterial("Materials/NodeMaterials/Wood"));

            float fenceHeight = World.NodeHeight * height;

            // Poles
            float poleStep = 1f / NUM_POLES;
            for (int i = 0; i < NUM_POLES; i++) DrawBeam(centerX: (i + 0.5f) * poleStep, dimX: POLE_WIDTH, startY: 0f, dimY: fenceHeight - TOP_BEAM_HEIGHT, dimZ: POLE_WIDTH);

            // Top beam
            DrawBeam(centerX: 0.5f, dimX: 1f, startY: fenceHeight - TOP_BEAM_HEIGHT, dimY: TOP_BEAM_HEIGHT, dimZ: WIDTH);

            // Rails below
            int numRails = height * NUM_RAILS_PER_ALTITUDE;
            for (int i = 1; i < numRails; i++) DrawBeam(centerX: 0.5f, dimX: 1f, startY: (i * fenceHeight / numRails) - (RAIL_HEIGHT / 2f), dimY: RAIL_HEIGHT, dimZ: RAIL_WIDTH);

            void DrawBeam(float centerX, float dimX, float startY, float dimY, float dimZ)
            {
                Vector3 pos = new Vector3(centerX - (dimX / 2f), startY, (WIDTH - dimZ) / 2f);
                Vector3 dim = new Vector3(dimX, dimY, dimZ);
                meshBuilder.BuildCube(node, side, submesh, pos, dim, adjustToNodeSlope: true);
            }
        }

        private static void DrawCorner(MeshBuilder meshBuilder, BlockmapNode node, Direction side, int height, bool isPreview)
        {
            int submesh = meshBuilder.GetSubmesh(isPreview ? MaterialManager.BuildPreviewMaterial : MaterialManager.LoadMaterial("Materials/NodeMaterials/Wood"));

            float startX = 0;
            float dimX = WIDTH;
            float startY = 0f;
            float dimY = World.NodeHeight * height;
            float startZ = 0f;
            float dimZ = WIDTH;
            Vector3 pos = new Vector3(startX, startY, startZ);
            Vector3 dim = new Vector3(dimX, dimY, dimZ);
            meshBuilder.BuildCube(node, side, submesh, pos, dim, adjustToNodeSlope: true);
        }
    }
}
