using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    public static class TerrainFunctions
    {
        public const int MAX_STAIRS_LENGTH = 8;
        private const int MAX_STAIRS_DIG_DEPTH = 2;

        /// <summary>
        /// Returns the coordinates that stairs would need to get from the given altitude down to the ground, starting with a flat platform. The last one is the ground node after the stairs.
        /// <br/>It is the only one if the ground is already at about the right altitude. Returns null if stairs are not possible.
        /// </summary>
        public static List<Vector2Int> GetStairsCoordinates(World world, Vector2Int start, Direction direction, int altitude)
        {
            List<Vector2Int> stairs = new List<Vector2Int>();
            Vector2Int coordinates = start;

            for (int i = 0; i <= MAX_STAIRS_LENGTH; i++)
            {
                DynamicNode ground = world.GetGroundNode(coordinates);
                if (ground == null || ground.IsVoid) return null;
                if (world.GetNodes(coordinates).Count > 1) return null; // Water or something built
                if (ground.SurfaceDef.HasStairsOnSlopes && ground.BaseAltitude != altitude) return null; // Something built

                stairs.Add(coordinates);

                // Check if the ground is reached
                int groundAltitude = i == 0 ? altitude - 1 : altitude;
                if (ground.BaseAltitude > altitude + MAX_STAIRS_DIG_DEPTH) return null;
                if (ground.BaseAltitude >= groundAltitude) return stairs;

                if (i > 0) altitude--; // The first one is the platform
                coordinates = HelperFunctions.GetCoordinatesInDirection(coordinates, direction);
            }

            return null;
        }

        /// <summary>
        /// Builds stairs on the given coordinates (see GetStairsCoordinates) and adjusts the terrain at the end of them. They have a fence on both sides.
        /// <br/>Where they are above the terrain they are made of air nodes, else the ground gets raised.
        /// <br/>Returns the ground node after the stairs.
        /// </summary>
        public static DynamicNode BuildStairs(World world, List<Vector2Int> coordinates, Direction direction, int altitude, SurfaceDef surface, WallMaterialDef wallMaterial, FenceDef fence, List<SurfaceDef> ignoredSurfaces = null)
        {
            for (int i = 0; i < coordinates.Count - 1; i++)
            {
                bool isPlatform = i == 0;
                bool isLast = i == coordinates.Count - 2; // Always on the ground, so that there is no gap below that connects to the same node as the stairs
                if (!isPlatform) altitude--;

                DynamicNode node = world.GetGroundNode(coordinates[i]);
                world.RemoveEntities(node, updateWorld: false);
                foreach (Fence oldFence in node.Fences.Values.ToList()) world.RemoveFence(oldFence, updateWorld: false);

                bool isAboveTerrain = !isLast && node.MaxAltitude < altitude;
                if (isAboveTerrain) node = world.BuildAirNode(coordinates[i], altitude + 1, surface, updateWorld: false);

                if (isPlatform) node.SetAltitude(altitude);
                else node.SetAltitude(HelperFunctions.GetSlopeHeights(altitude, HelperFunctions.GetOppositeDirection(direction)));
                node.SetSurface(surface);
                if (!isAboveTerrain) node.SetBlockWallMaterials(wallMaterial);

                world.BuildFence(fence, node, HelperFunctions.GetNextSideDirection(direction), height: 1, updateWorld: false);
                world.BuildFence(fence, node, HelperFunctions.GetPreviousSideDirection(direction), height: 1, updateWorld: false);
            }

            DynamicNode endNode = world.GetGroundNode(coordinates.Last());
            world.RemoveEntities(endNode, updateWorld: false);
            endNode.SetAltitude(altitude);
            SmoothOutside(world, new Parcel(endNode.WorldCoordinates, Vector2Int.one), smoothStep: 1, ignoredSurfaces);
            return endNode;
        }

        public static void SmoothOutside(DynamicNode node, int smoothStep, List<SurfaceDef> ignoredSurfaces = null, List<string> ignoredTags = null)
        {
            if (ignoredSurfaces != null && ignoredSurfaces.Contains(node.SurfaceDef)) return;
            if (ignoredTags != null && node.HasAnyOfTags(ignoredTags)) return; // Skip if node has an ignored tag
            if (ignoredTags != null && node.GetAdjacentGroundNodes8().Any(n => n.HasAnyOfTags(ignoredTags))) return; // Skip if any adjacent node has an ignored tag

            SmoothOutside(node.World, new Parcel(node.WorldCoordinates, Vector2Int.one), smoothStep, ignoredSurfaces, ignoredTags);
        }

        /// <summary>
        /// Smooths the ground area outside the given parcel so there are no hard edges around the parcel.
        /// <br/>Starts with the ring outside the parcel and then goes more and more outside until there are no gaps left.
        /// <br/>Smooth step defines the targeted steepness along the smoothed area.
        /// <br/>Returns the modified area as a new parcel.
        /// </summary>
        public static Parcel SmoothOutside(World world, Parcel parcel, int smoothStep = 1, List<SurfaceDef> ignoredSurfaces = null, List<string> ignoredTags = null)
        {
            bool anotherLayerRequired;

            // Start with edges that are the inside boundary ring of the parcel
            int startX = parcel.Position.x;
            int endX = parcel.Position.x + parcel.Dimensions.x - 1;
            int startY = parcel.Position.y;
            int endY = parcel.Position.y + parcel.Dimensions.y - 1;

            do
            {
                anotherLayerRequired = false;

                // Sides
                for (int x = startX - 1; x <= endX + 1; x++)
                {
                    for (int y = startY - 1; y <= endY + 1; y++)
                    {
                        // Skip the interior of the parcel
                        if (x >= startX && x <= endX && y >= startY && y <= endY) continue;

                        bool isWestEdge = x == startX - 1;
                        bool isEastEdge = x == endX + 1;
                        bool isSouthEdge = y == startY - 1;
                        bool isNorthEdge = y == endY + 1;

                        Vector2Int worldCoords = new Vector2Int(x, y);
                        DynamicNode groundNode = world.GetGroundNode(worldCoords);

                        if (ShouldSkip(groundNode, ignoredSurfaces, ignoredTags)) continue;

                        // East
                        if (isEastEdge && !isSouthEdge && !isNorthEdge)
                        {
                            DynamicNode westGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.W));

                            // Match west side to western adjacent nodes east side
                            groundNode.Altitude[Direction.NW] = westGroundNode.Altitude[Direction.NE];
                            groundNode.Altitude[Direction.SW] = westGroundNode.Altitude[Direction.SE];

                            // Check if we have to adjust east side too so it's not too steep
                            if (groundNode.Altitude[Direction.NE] - groundNode.Altitude[Direction.NW] > smoothStep)
                            {
                                groundNode.Altitude[Direction.NE] = groundNode.Altitude[Direction.NW] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.NE] - groundNode.Altitude[Direction.NW] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.NE] = groundNode.Altitude[Direction.NW] - smoothStep;
                                anotherLayerRequired = true;
                            }

                            if (groundNode.Altitude[Direction.SE] - groundNode.Altitude[Direction.SW] > smoothStep)
                            {
                                groundNode.Altitude[Direction.SE] = groundNode.Altitude[Direction.SW] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.SE] - groundNode.Altitude[Direction.SW] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.SE] = groundNode.Altitude[Direction.SW] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }

                        // West
                        if (isWestEdge && !isSouthEdge && !isNorthEdge)
                        {
                            DynamicNode eastGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.E));

                            // Match east side to eastern adjacent nodes west side
                            groundNode.Altitude[Direction.NE] = eastGroundNode.Altitude[Direction.NW];
                            groundNode.Altitude[Direction.SE] = eastGroundNode.Altitude[Direction.SW];

                            // Check if we have to adjust west side too so it's not too steep
                            if(groundNode.Altitude[Direction.NW] - groundNode.Altitude[Direction.NE] > smoothStep)
                            {
                                groundNode.Altitude[Direction.NW] = groundNode.Altitude[Direction.NE] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.NW] - groundNode.Altitude[Direction.NE] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.NW] = groundNode.Altitude[Direction.NE] - smoothStep;
                                anotherLayerRequired = true;
                            }

                            if (groundNode.Altitude[Direction.SW] - groundNode.Altitude[Direction.SE] > smoothStep)
                            {
                                groundNode.Altitude[Direction.SW] = groundNode.Altitude[Direction.SE] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.SW] - groundNode.Altitude[Direction.SE] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.SW] = groundNode.Altitude[Direction.SE] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }

                        // North
                        if (isNorthEdge && !isEastEdge && !isWestEdge)
                        {
                            DynamicNode southGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.S));

                            // Match south side to southern adjacent nodes north side
                            groundNode.Altitude[Direction.SE] = southGroundNode.Altitude[Direction.NE];
                            groundNode.Altitude[Direction.SW] = southGroundNode.Altitude[Direction.NW];

                            // Check if we have to adjust south side too so it's not too steep
                            if (groundNode.Altitude[Direction.NE] - groundNode.Altitude[Direction.SE] > smoothStep)
                            {
                                groundNode.Altitude[Direction.NE] = groundNode.Altitude[Direction.SE] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.NE] - groundNode.Altitude[Direction.SE] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.NE] = groundNode.Altitude[Direction.SE] - smoothStep;
                                anotherLayerRequired = true;
                            }

                            if (groundNode.Altitude[Direction.NW] - groundNode.Altitude[Direction.SW] > smoothStep)
                            {
                                groundNode.Altitude[Direction.NW] = groundNode.Altitude[Direction.SW] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.NW] - groundNode.Altitude[Direction.SW] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.NW] = groundNode.Altitude[Direction.SW] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }

                        // South
                        if (isSouthEdge && !isEastEdge && !isWestEdge)
                        {
                            DynamicNode northGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.N));

                            // Match north side to northern adjacent nodes south side
                            groundNode.Altitude[Direction.NE] = northGroundNode.Altitude[Direction.SE];
                            groundNode.Altitude[Direction.NW] = northGroundNode.Altitude[Direction.SW];

                            // Check if we have to adjust south side too so it's not too steep
                            if (groundNode.Altitude[Direction.SE] - groundNode.Altitude[Direction.NE] > smoothStep)
                            {
                                groundNode.Altitude[Direction.SE] = groundNode.Altitude[Direction.NE] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.SE] - groundNode.Altitude[Direction.NE] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.SE] = groundNode.Altitude[Direction.NE] - smoothStep;
                                anotherLayerRequired = true;
                            }

                            if (groundNode.Altitude[Direction.SW] - groundNode.Altitude[Direction.NW] > smoothStep)
                            {
                                groundNode.Altitude[Direction.SW] = groundNode.Altitude[Direction.NW] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.SW] - groundNode.Altitude[Direction.NW] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.SW] = groundNode.Altitude[Direction.NW] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }
                    }
                }

                // Corners
                for (int x = startX - 1; x <= endX + 1; x++)
                {
                    for (int y = startY - 1; y <= endY + 1; y++)
                    {
                        // Skip the interior of the parcel
                        if (x >= startX && x <= endX && y >= startY && y <= endY) continue;

                        bool isWestEdge = x == startX - 1;
                        bool isEastEdge = x == endX + 1;
                        bool isSouthEdge = y == startY - 1;
                        bool isNorthEdge = y == endY + 1;

                        Vector2Int worldCoords = new Vector2Int(x, y);
                        DynamicNode groundNode = world.GetGroundNode(worldCoords);

                        if (ShouldSkip(groundNode, ignoredSurfaces, ignoredTags)) continue;

                        // SW
                        if (isWestEdge && isSouthEdge)
                        {
                            DynamicNode neGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.NE));
                            groundNode.Altitude[Direction.NE] = neGroundNode.Altitude[Direction.SW];

                            DynamicNode nGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.N));
                            groundNode.Altitude[Direction.NW] = nGroundNode.Altitude[Direction.SW];

                            DynamicNode eGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.E));
                            groundNode.Altitude[Direction.SE] = eGroundNode.Altitude[Direction.SW];

                            if (groundNode.Altitude[Direction.SW] - groundNode.Altitude[Direction.SE] > smoothStep)
                            {
                                groundNode.Altitude[Direction.SW] = groundNode.Altitude[Direction.SE] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.SW] - groundNode.Altitude[Direction.SE] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.SW] = groundNode.Altitude[Direction.SE] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }

                        // SE
                        if (isEastEdge && isSouthEdge)
                        {
                            DynamicNode nwGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.NW));
                            groundNode.Altitude[Direction.NW] = nwGroundNode.Altitude[Direction.SE];

                            DynamicNode nGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.N));
                            groundNode.Altitude[Direction.NE] = nGroundNode.Altitude[Direction.SE];

                            DynamicNode wGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.W));
                            groundNode.Altitude[Direction.SW] = wGroundNode.Altitude[Direction.SE];

                            if (groundNode.Altitude[Direction.SE] - groundNode.Altitude[Direction.SW] > smoothStep)
                            {
                                groundNode.Altitude[Direction.SE] = groundNode.Altitude[Direction.SW] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.SE] - groundNode.Altitude[Direction.SW] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.SE] = groundNode.Altitude[Direction.SW] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }

                        // NE
                        if (isEastEdge && isNorthEdge)
                        {
                            DynamicNode swGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.SW));
                            groundNode.Altitude[Direction.SW] = swGroundNode.Altitude[Direction.NE];

                            DynamicNode sGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.S));
                            groundNode.Altitude[Direction.SE] = sGroundNode.Altitude[Direction.NE];

                            DynamicNode wGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.W));
                            groundNode.Altitude[Direction.NW] = wGroundNode.Altitude[Direction.NE];

                            if (groundNode.Altitude[Direction.NE] - groundNode.Altitude[Direction.NW] > smoothStep)
                            {
                                groundNode.Altitude[Direction.NE] = groundNode.Altitude[Direction.NW] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.NE] - groundNode.Altitude[Direction.NW] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.NE] = groundNode.Altitude[Direction.NW] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }

                        // NW
                        if (isWestEdge && isNorthEdge)
                        {
                            DynamicNode seGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.SE));
                            groundNode.Altitude[Direction.SE] = seGroundNode.Altitude[Direction.NW];

                            DynamicNode sGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.S));
                            groundNode.Altitude[Direction.SW] = sGroundNode.Altitude[Direction.NW];

                            DynamicNode eGroundNode = world.GetGroundNode(HelperFunctions.GetCoordinatesInDirection(worldCoords, Direction.E));
                            groundNode.Altitude[Direction.NE] = eGroundNode.Altitude[Direction.NW];

                            if (groundNode.Altitude[Direction.NW] - groundNode.Altitude[Direction.NE] > smoothStep)
                            {
                                groundNode.Altitude[Direction.NW] = groundNode.Altitude[Direction.NE] + smoothStep;
                                anotherLayerRequired = true;
                            }
                            else if (groundNode.Altitude[Direction.NW] - groundNode.Altitude[Direction.NE] < -smoothStep)
                            {
                                groundNode.Altitude[Direction.NW] = groundNode.Altitude[Direction.NE] - smoothStep;
                                anotherLayerRequired = true;
                            }
                        }
                    }
                }

                // Recalc shape
                for (int x = startX - 1; x <= endX + 1; x++)
                {
                    for (int y = startY - 1; y <= endY + 1; y++)
                    {
                        // Skip the interior of the parcel
                        if (x >= startX && x <= endX && y >= startY && y <= endY) continue;

                        Vector2Int worldCoords = new Vector2Int(x, y);
                        DynamicNode groundNode = world.GetGroundNode(worldCoords);
                        if (groundNode == null) continue;

                        groundNode.RecalculateShape();
                    }
                }

                if (anotherLayerRequired)
                {
                    startX--;
                    endX++;
                    startY--;
                    endY++;
                }

            } while (anotherLayerRequired);

            return new Parcel(new Vector2Int(startX - 1, startY - 1), new Vector2Int((endX - startX) + 2, (endY - startY) + 2));
        }

        private static bool ShouldSkip(DynamicNode node, List<SurfaceDef> ignoredSurfaces, List<string> ignoredTags)
        {
            if (node == null) return true;
            if (ignoredSurfaces != null && ignoredSurfaces.Contains(node.SurfaceDef)) return true; // Skip if nose has an ignored surface
            if (ignoredTags != null && node.HasAnyOfTags(ignoredTags)) return true; // Skip if node has an ignored tag
            if (ignoredTags != null && node.GetAdjacentGroundNodes8().Any(n => n.HasAnyOfTags(ignoredTags))) return true; // Skip if any adjacent node has an ignored tag

            return false;
        }

    }
}
