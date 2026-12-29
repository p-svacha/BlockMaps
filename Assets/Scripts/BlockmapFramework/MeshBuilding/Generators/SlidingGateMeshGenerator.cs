using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Generates the mesh of a closed sliding gate. Its origin is in the middle between where it stands when closed and when open.
    /// </summary>
    public static class SlidingGateMeshGenerator
    {
        private const float MARGIN_TO_EDGE = 0.1f; // Leaves space for walls and fences, so that the gate slides along them
        private const float OVERLAP = 0.04f; // How much it is wider than the opening on both sides
        private const float MARGIN_BOTTOM = 0.04f;

        private const float PLANK_THICKNESS = 0.04f;
        private const float PLANK_GAP = 0.015f;
        private const float PANEL_THICKNESS = 0.02f; // Closes the gaps between the planks, so that nobody sees through
        private const int PLANKS_PER_NODE = 4;

        private const float BEAM_THICKNESS = 0.03f;
        private const float BEAM_WIDTH = 0.12f;

        public static void GenerateSlidingGateMesh(MeshBuilder meshBuilder, int width, int height, bool isMirrored, bool isPreview)
        {
            int plankSubmesh = meshBuilder.GetSubmesh(isPreview ? MaterialManager.BuildPreviewMaterial : MaterialManager.LoadMaterial("Materials/NodeMaterials/WoodParquet"));
            int beamSubmesh = meshBuilder.GetSubmesh(isPreview ? MaterialManager.BuildPreviewMaterial : MaterialManager.LoadMaterial("Materials/Special/LadderMaterial"));

            float startX = (isMirrored ? -width : 0f) - OVERLAP;
            float dimX = width + 2 * OVERLAP;
            float dimY = height * World.NodeHeight - MARGIN_BOTTOM;
            float startZ = -0.5f + MARGIN_TO_EDGE + BEAM_THICKNESS;

            // Planks
            int numPlanks = width * PLANKS_PER_NODE;
            float plankStep = (dimX + PLANK_GAP) / numPlanks;
            for (int i = 0; i < numPlanks; i++) meshBuilder.BuildCube(plankSubmesh, new Vector3(startX + i * plankStep, MARGIN_BOTTOM, startZ), new Vector3(plankStep - PLANK_GAP, dimY, PLANK_THICKNESS));
            meshBuilder.BuildCube(beamSubmesh, new Vector3(startX, MARGIN_BOTTOM, startZ + (PLANK_THICKNESS - PANEL_THICKNESS) / 2f), new Vector3(dimX, dimY, PANEL_THICKNESS));

            // Frame on both sides
            foreach (float beamZ in new float[] { startZ - BEAM_THICKNESS, startZ + PLANK_THICKNESS })
            {
                meshBuilder.BuildCube(beamSubmesh, new Vector3(startX, MARGIN_BOTTOM, beamZ), new Vector3(dimX, BEAM_WIDTH, BEAM_THICKNESS));
                meshBuilder.BuildCube(beamSubmesh, new Vector3(startX, MARGIN_BOTTOM + dimY - BEAM_WIDTH, beamZ), new Vector3(dimX, BEAM_WIDTH, BEAM_THICKNESS));
                foreach (float beamX in new float[] { startX, startX + dimX - BEAM_WIDTH }) meshBuilder.BuildCube(beamSubmesh, new Vector3(beamX, MARGIN_BOTTOM + BEAM_WIDTH, beamZ), new Vector3(BEAM_WIDTH, dimY - 2 * BEAM_WIDTH, BEAM_THICKNESS));
            }
        }
    }
}
