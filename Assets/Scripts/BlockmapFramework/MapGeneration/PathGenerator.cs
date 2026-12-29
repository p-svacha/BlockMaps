using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    /// <summary>
    /// Class containing logic for paths that randomly wind through the world, make ramps through steep terrain and cross water with bridges.
    /// </summary>
    public static class PathGenerator
    {
        private const float MIN_SEGMENT_LENGTH = 3f;
        private const float MAX_SEGMENT_LENGTH = 10f;
        private const float MAX_ANGLE_CHANGE = 30f;
        private const float MAX_BRIDGE_ANGLE_CHANGE = 30f; // Bridges are always straight, so the path has to turn a bit
        private const int MAX_SEGMENTS = 500;
        private const int MAX_STEEPNESS = 1;

        /// <summary>
        /// Draws a path until reaching another path with the same surface, the map edge or water that's not possible to cross.
        /// <br/>Nodes with an ignored surface are left as they are. Returns all ground nodes of the path.
        /// </summary>
        public static List<DynamicNode> DrawPath(World world, Vector2 startPosition, float startAngle, int thickness, SurfaceDef surface, WalkwayStyle bridgeStyle, List<SurfaceDef> ignoredSurfaces, List<DynamicNode> existingPath = null)
        {
            Vector2 currentPosition = startPosition;
            float currentAngle = startAngle;

            List<DynamicNode> pathNodes = new List<DynamicNode>();
            if (existingPath != null) pathNodes.AddRange(existingPath);

            // Start position always belongs to the path
            List<Vector2Int> start = new List<Vector2Int>() { Vector2Int.RoundToInt(startPosition) };
            if (!TryDrawNodes(world, start, surface, ignoredSurfaces, pathNodes)) return pathNodes;

            for (int i = 0; i < MAX_SEGMENTS; i++)
            {
                currentAngle += Random.Range(-MAX_ANGLE_CHANGE, MAX_ANGLE_CHANGE);
                float segmentLength = Random.Range(MIN_SEGMENT_LENGTH, MAX_SEGMENT_LENGTH);
                Vector2 segmentEndPosition = currentPosition + new Vector2(
                    Mathf.Sin(Mathf.Deg2Rad * currentAngle) * segmentLength,
                    Mathf.Cos(Mathf.Deg2Rad * currentAngle) * segmentLength);

                // Check if there is water in the way
                List<Vector2Int> centerLine = HelperFunctions.RasterizeLine(currentPosition, segmentEndPosition, lineThickness: 1);
                int waterIndex = centerLine.FindIndex(c => world.GetWaterNode(c) != null);
                Walkway bridge = null;
                if (waterIndex >= 0)
                {
                    bridge = GetBridge(world, centerLine[waterIndex], currentAngle, thickness, ignoredSurfaces);
                    if (bridge != null) segmentEndPosition = bridge.StartGround.Center;
                    else segmentEndPosition = centerLine[Mathf.Max(waterIndex - 1, 0)];
                }

                // Draw segment
                List<Vector2Int> segment = HelperFunctions.RasterizeLine(currentPosition, segmentEndPosition, thickness);
                if (!TryDrawNodes(world, segment, surface, ignoredSurfaces, pathNodes)) break;

                currentPosition = segmentEndPosition;

                // Cross water
                if (waterIndex >= 0)
                {
                    if (bridge == null) break;

                    WalkwayGenerator.Build(world, bridge, bridgeStyle, ignoredSurfaces);
                    if (!TryDrawNodes(world, bridge.StartGround.Coordinates, surface, ignoredSurfaces, pathNodes)) break;
                    if (!TryDrawNodes(world, bridge.EndGround.Coordinates, surface, ignoredSurfaces, pathNodes)) break;

                    currentPosition = bridge.EndGround.Center;
                    currentAngle = GetAngle(bridge.Direction);
                }

                if (!world.IsInWorld(Vector2Int.RoundToInt(currentPosition))) break; // Reached world edge
            }

            MakeWalkable(world, pathNodes, surface, ignoredSurfaces);
            return pathNodes;
        }

        /// <summary>
        /// Makes ramps where the path is too steep and removes everything next to its diagonal parts, because it's not possible to walk diagonally around obstacles.
        /// </summary>
        private static void MakeWalkable(World world, List<DynamicNode> pathNodes, SurfaceDef surface, List<SurfaceDef> ignoredSurfaces)
        {
            List<DynamicNode> connectedNodes = pathNodes.SelectMany(n => n.GetAdjacentGroundNodes8()).Where(n => n.SurfaceDef == surface).Distinct().Except(pathNodes).ToList(); // Other paths

            List<DynamicNode> diagonalNodes = new List<DynamicNode>();
            foreach (DynamicNode node in pathNodes)
            {
                foreach (Direction corner in HelperFunctions.GetCorners())
                {
                    if (world.GetAdjacentGroundNode(node, corner)?.SurfaceDef == surface) diagonalNodes.AddRange(GetAdjacentNodes(world, node, corner));
                }
            }
            diagonalNodes = diagonalNodes.Distinct().Where(n => n.SurfaceDef != surface && !ignoredSurfaces.Contains(n.SurfaceDef)).ToList();
            foreach (DynamicNode node in diagonalNodes) world.RemoveEntities(node, updateWorld: false);

            TerrainFunctions.SmoothAlong(world, pathNodes.Concat(diagonalNodes).ToList(), MAX_STEEPNESS, connectedNodes, ignoredSurfaces);
        }

        /// <summary>
        /// Returns the nodes on both sides of the given corner.
        /// </summary>
        private static List<DynamicNode> GetAdjacentNodes(World world, DynamicNode node, Direction corner)
        {
            return HelperFunctions.GetAffectedSides(corner).Select(s => world.GetAdjacentGroundNode(node, s)).Where(n => n != null).ToList();
        }

        /// <summary>
        /// Draws the path on the given coordinates. Returns false if another path got reached.
        /// </summary>
        private static bool TryDrawNodes(World world, List<Vector2Int> coordinates, SurfaceDef surface, List<SurfaceDef> ignoredSurfaces, List<DynamicNode> pathNodes)
        {
            foreach (Vector2Int c in coordinates)
            {
                DynamicNode node = world.GetGroundNode(c);
                if (node == null || node.WaterNode != null) continue;
                if (pathNodes.Contains(node)) continue;
                if (node.SurfaceDef == surface) return false;
                if (ignoredSurfaces.Contains(node.SurfaceDef)) continue;

                world.SetSurface(node, surface, updateWorld: false);
                world.RemoveEntities(node, updateWorld: false);
                pathNodes.Add(node);
            }
            return true;
        }

        /// <summary>
        /// Returns the bridge that fits best to the angle of the path. Null if none is possible.
        /// </summary>
        private static Walkway GetBridge(World world, Vector2Int waterCoordinates, float angle, int width, List<SurfaceDef> avoidedSurfaces)
        {
            List<Direction> directions = new List<Direction>()
            {
                HelperFunctions.GetDirection4FromAngle(angle),
                HelperFunctions.GetDirection4FromAngle(angle - MAX_BRIDGE_ANGLE_CHANGE),
                HelperFunctions.GetDirection4FromAngle(angle + MAX_BRIDGE_ANGLE_CHANGE),
            };
            return directions.Distinct().Select(d => WalkwayGenerator.GetBridge(world, waterCoordinates, d, width, avoidedSurfaces)).FirstOrDefault(b => b != null);
        }

        /// <summary>
        /// Returns the path angle that leads into the given direction.
        /// </summary>
        public static float GetAngle(Direction direction) => HelperFunctions.GetDirectionAngle(direction) + 180f;
    }
}
