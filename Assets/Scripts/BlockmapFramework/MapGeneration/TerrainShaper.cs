using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UltimateNoiseLibrary;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    /// <summary>
    /// Class containing logic to shape the terrain of a whole world with steep slopes and cliffs in some areas.
    /// </summary>
    public static class TerrainShaper
    {
        private const float SLOPE_FACTOR = 7f; // How much steeper than before the slopes get
        private const float CLIFF_FLATNESS = 0.85f; // How flat the terrain between cliffs gets (0-1), which is also how much of a step is covered by the cliff
        private const float STEP_OFFSET_SCALE = 0.02f;

        /// <summary>
        /// Sets the altitude of all ground nodes from a noise with values from 0 to 1.
        /// <br/>Where the masks are higher than 0, the terrain is divided into steps, which are connected by steep slopes or cliffs along the contour lines. The lower the mask value, the lower they are.
        /// </summary>
        public static void ApplyHeight(World world, GradientNoise heightNoise, float maxAltitude, int stepHeight, GradientNoise slopeMask, GradientNoise cliffMask)
        {
            PerlinNoise stepOffset = new PerlinNoise(STEP_OFFSET_SCALE); // So that the steps are not at the same altitude everywhere

            foreach (DynamicNode node in world.GetAllGroundNodes())
            {
                Dictionary<Direction, Vector2Int> corners = HelperFunctions.GetCorners().ToDictionary(c => c, c => TerrainFunctions.GetCornerCoordinates(node.WorldCoordinates, c));

                // All corners of a node belong to the same step, so cliffs are always between two nodes
                int step = Mathf.FloorToInt(corners.Values.Average(c => GetSteps(c)));
                Dictionary<Direction, int> altitude = corners.ToDictionary(x => x.Key, x => GetAltitude(x.Value, step));

                int maxNodeAltitude = altitude.Values.Min() + World.MAX_NODE_STEEPNESS;
                node.SetAltitude(altitude.ToDictionary(x => x.Key, x => Mathf.Min(x.Value, maxNodeAltitude)));
            }

            float GetHeight(Vector2Int corner) => heightNoise.GetValue(corner) * maxAltitude;
            float GetOffset(Vector2Int corner) => stepOffset.GetValue(corner) * stepHeight * 2f;
            float GetSteps(Vector2Int corner) => (GetHeight(corner) + GetOffset(corner)) / stepHeight;

            int GetAltitude(Vector2Int corner, int step)
            {
                float progress = Mathf.Clamp01(GetSteps(corner) - step) - 0.5f; // Within the step
                float slopeProgress = Mathf.Clamp(progress * SLOPE_FACTOR, -0.5f, 0.5f);
                float cliffProgress = progress * (1f - CLIFF_FLATNESS);

                float slopeHeight = (step + 0.5f + slopeProgress) * stepHeight - GetOffset(corner);
                float cliffHeight = (step + 0.5f + cliffProgress) * stepHeight - GetOffset(corner);

                float height = Mathf.Lerp(GetHeight(corner), slopeHeight, slopeMask.GetValue(corner));
                height = Mathf.Lerp(height, cliffHeight, cliffMask.GetValue(corner));
                return Mathf.Max(0, Mathf.FloorToInt(height));
            }
        }
    }
}
