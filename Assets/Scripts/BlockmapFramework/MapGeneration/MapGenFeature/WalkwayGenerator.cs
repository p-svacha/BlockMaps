using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    /// <summary>
    /// Class containing logic for stairs and bridges of any width and style.
    /// <br/>GetStairs() and GetBridge() only create a plan (null if not possible), Build() then builds it.
    /// </summary>
    public static class WalkwayGenerator
    {
        public const int MAX_STAIRS_LENGTH = 8;
        private const int MAX_STAIRS_DIG_DEPTH = 2;
        private const int MAX_BRIDGE_LENGTH = 24; // Without stairs
        private const float SOLID_CHANCE = 0.5f; // Else made of air nodes
        private const int MIN_BRIDGE_CLEARANCE = 1; // Space between water and underside of a bridge
        private const int MAX_BRIDGE_CLEARANCE = 3; // High enough that small characters can swim below
        private const int PILLAR_INTERVAL = 4;
        private const int MAX_BRIDGE_FENCE_HEIGHT = 2;
        private const float LADDER_CHANCE = 0.15f; // Per bridge
        private const float MAX_BRIDGE_ANGLE_CHANGE = 30f; // If it's not possible to cross the water straight ahead
        private const int MAX_SHAPE_ATTEMPTS = 10; // For all shapes that are not straight
        private const float MIN_DIAGONAL_ANGLE = 15f; // Compared to the closest axis
        private const float MIN_CURVE_ANGLE = 30f; // How much a curved bridge turns to both sides
        private const float MAX_CURVE_ANGLE = 55f;
        private const float MIN_CURVE_LENGTH = 14f; // Until it leads into the same direction again
        private const float MAX_CURVE_LENGTH = 26f;
        private const int LANDING_LENGTH = 2; // Straight part before the stairs of all bridges that are not straight
        private const int MIN_BRIDGE_DISTANCE = 2; // To buildings and other walkways, because adjusting the terrain at the ends could disconnect them

        #region Plan

        /// <summary>
        /// Returns the plan for stairs leading from the given altitude down to the ground.
        /// <br/>They have no rows if the ground is already at the right altitude. With a platform, the first row is flat and one altitude of difference to the ground is fine too.
        /// </summary>
        public static Walkway GetStairs(World world, List<Vector2Int> startCoordinates, Direction direction, int altitude, bool hasPlatform)
        {
            List<WalkwayRow> rows = new List<WalkwayRow>();
            List<Vector2Int> coordinates = startCoordinates;

            for (int i = 0; i <= MAX_STAIRS_LENGTH; i++)
            {
                List<DynamicNode> ground = coordinates.Select(c => world.GetGroundNode(c)).ToList();
                if (ground.Any(n => n == null || n.IsVoid)) return null;
                if (coordinates.Any(c => world.GetNodes(c).Count > 1)) return null; // Water or something built
                if (ground.Any(n => n.SurfaceDef.HasStairsOnSlopes && n.BaseAltitude != altitude)) return null; // Something built
                if (ground.Any(n => n.BaseAltitude > altitude + MAX_STAIRS_DIG_DEPTH)) return null;

                // Check if the ground is reached
                bool isPlatform = hasPlatform && i == 0;
                int groundAltitude = isPlatform ? altitude - 1 : altitude;
                if (ground.All(n => n.BaseAltitude >= groundAltitude))
                {
                    if (rows.Count > 0) rows.Last().IsOnGround = true; // So that there is no gap below that connects to the same nodes as the stairs
                    return new Walkway(rows, startGround: null, endGround: new WalkwayRow(coordinates, direction, altitude, altitude), isSolid: Random.value < SOLID_CHANCE);
                }

                // Next row
                int endAltitude = isPlatform ? altitude : altitude - 1;
                rows.Add(new WalkwayRow(coordinates, direction, altitude, endAltitude));
                altitude = endAltitude;
                coordinates = GetNextRow(coordinates, direction);
            }

            return null;
        }

        /// <summary>
        /// Returns the plan for a bridge with a random height and shape that leads over the water on the given coordinates, with stairs on both ends.
        /// <br/>It leads approximately into the direction of the angle and keeps some distance to nodes with one of the avoided surfaces.
        /// </summary>
        public static Walkway GetBridge(World world, Vector2Int waterCoordinates, float angle, int width, WalkwayStyle style, List<SurfaceDef> avoidedSurfaces = null)
        {
            WaterNode water = world.GetWaterNode(waterCoordinates);
            if (water == null) return null;

            bool isSolid = Random.value < SOLID_CHANCE;
            int minAltitude = water.WaterBody.ShoreHeight + Walkway.GetThickness(isSolid);
            List<int> altitudes = Enumerable.Range(MIN_BRIDGE_CLEARANCE, MAX_BRIDGE_CLEARANCE - MIN_BRIDGE_CLEARANCE + 1).Select(c => minAltitude + c).ToList();

            // Diagonal or curved
            BridgeShape shape = style.BridgeShapes.GetWeightedRandomElement();
            for (int i = 0; i < MAX_SHAPE_ATTEMPTS && shape != BridgeShape.Straight; i++)
            {
                Walkway bridge = GetShapedBridge(world, waterCoordinates, GetAngleFunction(shape, angle), width, avoidedSurfaces, altitudes.RandomElement(), isSolid);
                if (bridge != null) return bridge;
            }

            // Straight
            altitudes = altitudes.GetShuffledList();
            foreach (float angleChange in new float[] { 0f, -MAX_BRIDGE_ANGLE_CHANGE, MAX_BRIDGE_ANGLE_CHANGE })
            {
                Direction direction = HelperFunctions.GetDirection4FromAngle(angle + angleChange);
                Walkway bridge = altitudes.Select(a => GetStraightBridge(world, waterCoordinates, direction, width, avoidedSurfaces, a, isSolid)).FirstOrDefault(b => b != null);
                if (bridge != null) return bridge;
            }
            return null;
        }

        private static Walkway GetStraightBridge(World world, Vector2Int waterCoordinates, Direction direction, int width, List<SurfaceDef> avoidedSurfaces, int altitude, bool isSolid)
        {
            WalkwayRow firstRow = new WalkwayRow(GetRow(waterCoordinates, direction, width), direction, altitude, altitude);
            if (!CanBridgeOver(world, firstRow, Walkway.GetThickness(isSolid))) return null;

            // Continue in both directions until it's possible to go down to the ground
            List<WalkwayRow> endRows = ExtendStraight(world, firstRow, isSolid, out Walkway endStairs);
            if (endRows == null) return null;
            List<WalkwayRow> startRows = ExtendStraight(world, firstRow.GetReversed(), isSolid, out Walkway startStairs);
            if (startRows == null) return null;

            return CreateBridge(world, startStairs, startRows, firstRow, endRows, endStairs, avoidedSurfaces, isSolid);
        }

        /// <summary>
        /// Returns flat rows that continue from the given one until stairs to the ground are possible. Null if they never are.
        /// </summary>
        private static List<WalkwayRow> ExtendStraight(World world, WalkwayRow firstRow, bool isSolid, out Walkway stairs)
        {
            List<WalkwayRow> rows = new List<WalkwayRow>();
            int altitude = firstRow.EndAltitude;
            Direction direction = firstRow.Direction;
            List<Vector2Int> coordinates = GetNextRow(firstRow.Coordinates, direction);

            stairs = GetStairs(world, coordinates, direction, altitude, hasPlatform: false);
            while (stairs == null)
            {
                WalkwayRow row = new WalkwayRow(coordinates, direction, altitude, altitude);
                if (rows.Count >= MAX_BRIDGE_LENGTH || !CanBridgeOver(world, row, Walkway.GetThickness(isSolid))) return null;
                rows.Add(row);

                coordinates = GetNextRow(coordinates, direction);
                stairs = GetStairs(world, coordinates, direction, altitude, hasPlatform: false);
            }
            return rows;
        }

        /// <summary>
        /// Returns the function that defines the shape of a bridge: the angle at each distance from the water node where it was planned from, negative towards the start.
        /// </summary>
        private static System.Func<float, float> GetAngleFunction(BridgeShape shape, float angle)
        {
            if (shape == BridgeShape.Diagonal)
            {
                float axisAngle = PathGenerator.GetAngle(HelperFunctions.GetDirection4FromAngle(angle));
                float difference = Mathf.DeltaAngle(axisAngle, angle) + Random.Range(-MIN_DIAGONAL_ANGLE, MIN_DIAGONAL_ANGLE);
                float diagonalAngle = axisAngle + Mathf.Sign(difference) * Mathf.Clamp(Mathf.Abs(difference), MIN_DIAGONAL_ANGLE, 45f);
                return distance => diagonalAngle;
            }
            if (shape == BridgeShape.Curved)
            {
                float curveAngle = Random.Range(MIN_CURVE_ANGLE, MAX_CURVE_ANGLE) * (Random.value < 0.5f ? 1f : -1f);
                float curveLength = Random.Range(MIN_CURVE_LENGTH, MAX_CURVE_LENGTH);
                return distance => angle + curveAngle * Mathf.Sin(distance / curveLength * 2f * Mathf.PI);
            }
            throw new System.Exception($"Bridge shape {shape} has no angle function.");
        }

        private static Walkway GetShapedBridge(World world, Vector2Int waterCoordinates, System.Func<float, float> angle, int width, List<SurfaceDef> avoidedSurfaces, int altitude, bool isSolid)
        {
            Vector2 position = waterCoordinates + (width % 2 == 0 ? new Vector2(0.5f, 0.5f) : Vector2.zero);
            HashSet<Vector2Int> usedCoordinates = new HashSet<Vector2Int>();
            WalkwayRow firstRow = GetShapedRow(position, position, HelperFunctions.GetDirection4FromAngle(angle(0f)), width, altitude, usedCoordinates);
            if (!CanBridgeOver(world, firstRow, Walkway.GetThickness(isSolid))) return null;

            // Continue in both directions until it's possible to go down to the ground
            List<WalkwayRow> endRows = ExtendShaped(world, position, angle, width, altitude, isSolid, usedCoordinates, out Walkway endStairs);
            if (endRows == null) return null;
            List<WalkwayRow> startRows = ExtendShaped(world, position, distance => angle(-distance) + 180f, width, altitude, isSolid, usedCoordinates, out Walkway startStairs);
            if (startRows == null) return null;

            return CreateBridge(world, startStairs, startRows, firstRow, endRows, endStairs, avoidedSurfaces, isSolid);
        }

        /// <summary>
        /// Same as ExtendStraight(), but follows a line with changing angle. Always ends with a short straight part, because stairs can only lead along an axis.
        /// </summary>
        private static List<WalkwayRow> ExtendShaped(World world, Vector2 position, System.Func<float, float> angle, int width, int altitude, bool isSolid, HashSet<Vector2Int> usedCoordinates, out Walkway stairs)
        {
            List<WalkwayRow> rows = new List<WalkwayRow>();
            for (int distance = 0; distance < MAX_BRIDGE_LENGTH; distance++)
            {
                Direction direction = HelperFunctions.GetDirection4FromAngle(angle(distance));

                // Check if stairs are possible
                Vector2 rowOffset = width % 2 == 0 ? HelperFunctions.GetDirectionVectorFloat(HelperFunctions.GetNextSideDirection(direction), 0.5f) : Vector2.zero;
                Vector2Int landingCenter = Vector2Int.RoundToInt(position - rowOffset);
                List<Vector2Int> stairsCoordinates = GetRow(HelperFunctions.GetCoordinatesInDirection(landingCenter, direction, LANDING_LENGTH), direction, width);
                stairs = GetStairs(world, stairsCoordinates, direction, altitude, hasPlatform: false);
                if (stairs != null)
                {
                    for (int i = 0; i < LANDING_LENGTH; i++)
                    {
                        List<Vector2Int> coordinates = GetRow(HelperFunctions.GetCoordinatesInDirection(landingCenter, direction, i), direction, width).Where(usedCoordinates.Add).ToList();
                        rows.Add(new WalkwayRow(coordinates, direction, altitude, altitude));
                    }
                    return rows.All(r => CanBridgeOver(world, r, Walkway.GetThickness(isSolid))) ? rows : null;
                }

                // Next row
                float radians = Mathf.Deg2Rad * angle(distance);
                Vector2 nextPosition = position + new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
                WalkwayRow row = GetShapedRow(position, nextPosition, direction, width, altitude, usedCoordinates);
                if (!CanBridgeOver(world, row, Walkway.GetThickness(isSolid))) return null;
                rows.Add(row);
                position = nextPosition;
            }
            stairs = null;
            return null;
        }

        /// <summary>
        /// Returns a row with all unused coordinates around the line between two positions. The range is just big enough that rows with any angle are connected and as wide as straight ones.
        /// </summary>
        private static WalkwayRow GetShapedRow(Vector2 start, Vector2 end, Direction direction, int width, int altitude, HashSet<Vector2Int> usedCoordinates)
        {
            float range = width * 0.5f + 0.25f;
            Vector2 right = HelperFunctions.GetDirectionVectorFloat(HelperFunctions.GetNextSideDirection(direction));

            List<Vector2Int> coordinates = new List<Vector2Int>();
            for (int x = Mathf.CeilToInt(Mathf.Min(start.x, end.x) - range); x <= Mathf.Max(start.x, end.x) + range; x++)
            {
                for (int y = Mathf.CeilToInt(Mathf.Min(start.y, end.y) - range); y <= Mathf.Max(start.y, end.y) + range; y++)
                {
                    Vector2Int c = new Vector2Int(x, y);
                    Vector2 closestPosition = start == end ? start : Vector2.Lerp(start, end, Vector2.Dot(c - start, end - start) / (end - start).sqrMagnitude);
                    if (Vector2.Distance(closestPosition, c) <= range && usedCoordinates.Add(c)) coordinates.Add(c);
                }
            }
            return new WalkwayRow(coordinates.OrderBy(c => Vector2.Dot(c, right)).ToList(), direction, altitude, altitude);
        }

        /// <summary>
        /// Puts all parts of a bridge together, the start being planned from the middle outwards. Returns null if they overlap, something is too close or it doesn't lead anywhere.
        /// </summary>
        private static Walkway CreateBridge(World world, Walkway startStairs, List<WalkwayRow> startRows, WalkwayRow firstRow, List<WalkwayRow> endRows, Walkway endStairs, List<SurfaceDef> avoidedSurfaces, bool isSolid)
        {
            List<WalkwayRow> flatRows = GetReversed(startRows).Append(firstRow).Concat(endRows).Where(r => r.Coordinates.Count > 0).ToList();
            if (flatRows.Count > MAX_BRIDGE_LENGTH) return null;
            for (int i = 0; i < flatRows.Count; i++) flatRows[i].HasPillars = i % PILLAR_INTERVAL == 0 || i == flatRows.Count - 1;

            List<WalkwayRow> allRows = GetReversed(startStairs.Rows).Concat(flatRows).Concat(endStairs.Rows).ToList();
            Walkway bridge = new Walkway(allRows, startStairs.EndGround.GetReversed(), endStairs.EndGround, isSolid) { FenceHeight = Random.Range(1, MAX_BRIDGE_FENCE_HEIGHT + 1) };

            // Both ends need land behind them, and a curved bridge must not lead back to where it came from
            if (bridge.StartGround.Direction == HelperFunctions.GetOppositeDirection(bridge.EndGround.Direction)) return null;
            if (!IsOnLand(world, GetNextRow(startStairs.EndGround.Coordinates, startStairs.EndGround.Direction))) return null;
            if (!IsOnLand(world, GetNextRow(endStairs.EndGround.Coordinates, endStairs.EndGround.Direction))) return null;

            List<Vector2Int> coordinates = bridge.Coordinates;
            if (coordinates.Distinct().Count() < coordinates.Count) return null;
            if (coordinates.Any(c => new Parcel(c, Vector2Int.one).GetExpanded(world, MIN_BRIDGE_DISTANCE).HasAny(world, n => n.SurfaceDef.HasStairsOnSlopes || (avoidedSurfaces != null && avoidedSurfaces.Contains(n.SurfaceDef))))) return null;

            return bridge;

            static IEnumerable<WalkwayRow> GetReversed(List<WalkwayRow> rows) => rows.Select(r => r.GetReversed()).Reverse();
        }

        private static bool IsOnLand(World world, List<Vector2Int> coordinates)
        {
            return coordinates.Select(c => world.GetGroundNode(c)).All(n => n != null && !n.IsVoid && n.WaterNode == null);
        }

        /// <summary>
        /// Returns if there is only terrain and water below a flat row of a bridge.
        /// </summary>
        private static bool CanBridgeOver(World world, WalkwayRow row, int thickness)
        {
            foreach (Vector2Int coordinates in row.Coordinates)
            {
                DynamicNode ground = world.GetGroundNode(coordinates);
                if (ground == null || ground.IsVoid) return false;
                if (ground.MaxAltitude >= row.MinAltitude) return false;
                if (ground.WaterNode != null && !IsAboveTerrain(row, ground, thickness)) return false; // The ground below water can't be raised
                if (ground.WaterNode != null && ground.WaterNode.WaterBody.ShoreHeight >= row.MinAltitude - thickness) return false;
                if (ground.SurfaceDef.HasStairsOnSlopes) return false; // Something built
                if (world.GetNodes(coordinates).Any(n => n != ground && n != ground.WaterNode)) return false; // Something built
            }
            return true;
        }

        /// <summary>
        /// Returns if there is enough space between a row and the ground to build it floating.
        /// </summary>
        private static bool IsAboveTerrain(WalkwayRow row, DynamicNode ground, int thickness) => !row.IsOnGround && ground.MaxAltitude < row.MinAltitude - thickness;

        /// <summary>
        /// Returns coordinates next to each other around a center, from left to right when looking in the given direction.
        /// </summary>
        public static List<Vector2Int> GetRow(Vector2Int center, Direction direction, int width)
        {
            Direction right = HelperFunctions.GetNextSideDirection(direction);
            return Enumerable.Range(-(width - 1) / 2, width).Select(i => HelperFunctions.GetCoordinatesInDirection(center, right, i)).ToList();
        }

        private static List<Vector2Int> GetNextRow(List<Vector2Int> row, Direction direction)
        {
            return row.Select(c => HelperFunctions.GetCoordinatesInDirection(c, direction)).ToList();
        }

        #endregion

        #region Build

        /// <summary>
        /// Builds a planned walkway and adjusts the terrain at its ends. It is made of floating blocks or air nodes where it is above the terrain, else the ground gets raised.
        /// </summary>
        public static void Build(World world, Walkway walkway, WalkwayStyle style, List<SurfaceDef> ignoredSurfaces = null)
        {
            // Water is ignored too, because the terrain below it must not change
            List<SurfaceDef> ignoredWhenSmoothing = new List<SurfaceDef>() { style.Surface, SurfaceDefOf.Water };
            if (ignoredSurfaces != null) ignoredWhenSmoothing.AddRange(ignoredSurfaces);

            foreach (WalkwayRow ground in walkway.Grounds)
            {
                foreach (Vector2Int coordinates in ground.Coordinates)
                {
                    RemoveObstacles(world, coordinates);
                    world.GetGroundNode(coordinates).SetAltitude(ground.StartAltitude);
                }
                TerrainFunctions.SmoothOutside(world, Parcel.GetBounds(ground.Coordinates), smoothStep: 1, ignoredWhenSmoothing);
            }

            // Has to be after smoothing, else the terrain next to the stairs would be raised to their altitude
            Dictionary<Vector2Int, DynamicNode> nodes = new Dictionary<Vector2Int, DynamicNode>();
            foreach (WalkwayRow row in walkway.Rows) BuildRow(world, walkway, row, style, nodes);

            // Has to be after all nodes are built, because fences are only on the outside
            foreach (WalkwayRow row in walkway.Rows)
            {
                foreach (Vector2Int coordinates in row.Coordinates) BuildFences(world, walkway, row, nodes[coordinates], style, nodes);
                if (row.HasPillars) BuildPillars(world, walkway, row, style, nodes);
            }

            if (walkway.IsBridge && Random.value < LADDER_CHANCE) TryBuildLadder(world, walkway, style, nodes);
        }

        /// <summary>
        /// Builds all nodes of a row and adds them to the given dictionary.
        /// </summary>
        private static void BuildRow(World world, Walkway walkway, WalkwayRow row, WalkwayStyle style, Dictionary<Vector2Int, DynamicNode> nodes)
        {
            foreach (Vector2Int coordinates in row.Coordinates)
            {
                RemoveObstacles(world, coordinates);

                DynamicNode node = world.GetGroundNode(coordinates);
                if (IsAboveTerrain(row, node, walkway.Thickness))
                {
                    if (walkway.IsSolid) node = world.BuildBlock(coordinates, row.MinAltitude - walkway.Thickness, style.Surface, style.WallMaterial, updateWorld: false);
                    else node = world.BuildAirNode(coordinates, row.MinAltitude, style.Surface, updateWorld: false);
                }

                Direction upwards = row.EndAltitude > row.StartAltitude ? row.Direction : HelperFunctions.GetOppositeDirection(row.Direction);
                if (row.IsFlat) node.SetAltitude(row.MinAltitude);
                else node.SetAltitude(HelperFunctions.GetSlopeHeights(row.MinAltitude, upwards));
                node.SetSurface(style.Surface);
                node.SetBlockWallMaterials(style.WallMaterial);

                nodes.Add(coordinates, node);
            }
        }

        /// <summary>
        /// Builds fences on all sides of a node where the walkway doesn't continue.
        /// </summary>
        private static void BuildFences(World world, Walkway walkway, WalkwayRow row, DynamicNode node, WalkwayStyle style, Dictionary<Vector2Int, DynamicNode> nodes)
        {
            foreach (Direction side in HelperFunctions.GetSides())
            {
                // Where stairs start
                if (!walkway.IsBridge && row == walkway.Rows.First() && side == HelperFunctions.GetOppositeDirection(row.Direction)) continue;

                Vector2Int adjacentCoordinates = HelperFunctions.GetCoordinatesInDirection(node.WorldCoordinates, side);
                if (!nodes.TryGetValue(adjacentCoordinates, out DynamicNode adjacentNode) && walkway.Grounds.Any(g => g.Coordinates.Contains(adjacentCoordinates))) adjacentNode = world.GetGroundNode(adjacentCoordinates);
                if (adjacentNode != null && world.DoAdjacentHeightsMatch(node, adjacentNode, side)) continue;

                EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(world)
                {
                    Def = style.Fence,
                    PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(node),
                    Rotation = side,
                    CustomHeight = walkway.FenceHeight,
                });
            }
        }

        /// <summary>
        /// Builds a pillar from the ground up to the walkway on the left and right edge of the row.
        /// </summary>
        private static void BuildPillars(World world, Walkway walkway, WalkwayRow row, WalkwayStyle style, Dictionary<Vector2Int, DynamicNode> nodes)
        {
            List<DynamicNode> edgeNodes = row.Coordinates.Select(c => nodes[c]).Where(n => n.Entities.Any(e => e.Def == style.Fence)).ToList();
            if (edgeNodes.Count == 0) return;

            BuildPillar(edgeNodes.First(), HelperFunctions.GetPreviousSideDirection(row.Direction));
            BuildPillar(edgeNodes.Last(), HelperFunctions.GetNextSideDirection(row.Direction));

            void BuildPillar(DynamicNode node, Direction side)
            {
                DynamicNode ground = world.GetGroundNode(node.WorldCoordinates);
                Direction corner = HelperFunctions.GetCorners().First(c => HelperFunctions.GetAffectedSides(c).Contains(side) && HelperFunctions.GetAffectedSides(c).Contains(row.Direction));
                for (int y = ground.Altitude[corner]; y < row.MinAltitude - walkway.Thickness; y++)
                {
                    world.BuildWall(new Vector3Int(node.WorldCoordinates.x, y, node.WorldCoordinates.y), corner, WallShapeDefOf.Corner, style.WallMaterial, updateWorld: false);
                }
            }
        }

        /// <summary>
        /// Builds a ladder leading up to a random flat part of the bridge, from the water or ground next to it. That part has no fence then.
        /// </summary>
        private static void TryBuildLadder(World world, Walkway bridge, WalkwayStyle style, Dictionary<Vector2Int, DynamicNode> nodes)
        {
            List<Entity> fences = bridge.Rows.Where(r => r.IsFlat && !r.HasPillars).SelectMany(r => r.Coordinates).SelectMany(c => nodes[c].Entities).Where(e => e.Def == style.Fence).ToList();
            foreach (Entity fence in fences.GetShuffledList())
            {
                Direction ladderSide = HelperFunctions.GetOppositeDirection(fence.Rotation); // On the node below
                DynamicNode ground = world.GetAdjacentGroundNode(fence.OriginNode, fence.Rotation);
                if (ground == null) continue;
                BlockmapNode fenceNode = fence.OriginNode; // Gets lost when the fence is removed
                BlockmapNode bottomNode = ground.IsCenterUnderWater ? ground.WaterNode : ground;
                bottomNode.RecalculatePassability(); // Not done yet in world generation
                if (bottomNode.IsImpassable() || !world.CanBuildLadder(bottomNode, ladderSide, fenceNode)) continue;

                world.RemoveEntity(fence, updateWorld: false);
                world.BuildLadder(bottomNode, fenceNode, ladderSide, updateWorld: false);
                return;
            }
        }

        private static void RemoveObstacles(World world, Vector2Int coordinates)
        {
            DynamicNode ground = world.GetGroundNode(coordinates);
            world.RemoveEntities(ground, updateWorld: false);
        }

        #endregion

        /// <summary>
        /// Builds a wooden bridge over the water at the given node, approximately along the longer side of the parcel and as wide as the shorter one.
        /// </summary>
        public static void GenerateBridge(World world, Parcel parcel, BlockmapNode node, bool updateWorld)
        {
            Direction direction = parcel.Dimensions.x > parcel.Dimensions.y ? Direction.E : Direction.N;
            int width = Mathf.Min(parcel.Dimensions.x, parcel.Dimensions.y);
            Walkway bridge = GetBridge(world, node.WorldCoordinates, PathGenerator.GetAngle(direction), width, WalkwayStyle.Wooden);
            if (bridge == null)
            {
                Debug.Log($"No bridge possible at {node}.");
                return;
            }

            Build(world, bridge, WalkwayStyle.Wooden);
            if (updateWorld) world.UpdateWorldSystems(Parcel.GetBounds(bridge.Coordinates).GetExpanded(world, MAX_STAIRS_LENGTH));
        }
    }
}
