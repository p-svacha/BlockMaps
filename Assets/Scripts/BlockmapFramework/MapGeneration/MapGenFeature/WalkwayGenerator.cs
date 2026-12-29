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
                    return new Walkway(direction, rows, startGround: null, endGround: new WalkwayRow(coordinates, altitude, altitude), isSolid: Random.value < SOLID_CHANCE);
                }

                // Next row
                int endAltitude = isPlatform ? altitude : altitude - 1;
                rows.Add(new WalkwayRow(coordinates, altitude, endAltitude));
                altitude = endAltitude;
                coordinates = GetNextRow(coordinates, direction);
            }

            return null;
        }

        /// <summary>
        /// Returns the plan for a bridge with a random height that leads over the water on the given coordinates, with stairs on both ends.
        /// <br/>It keeps some distance to nodes with one of the avoided surfaces.
        /// </summary>
        public static Walkway GetBridge(World world, Vector2Int waterCoordinates, Direction direction, int width, List<SurfaceDef> avoidedSurfaces = null)
        {
            List<int> clearances = Enumerable.Range(MIN_BRIDGE_CLEARANCE, MAX_BRIDGE_CLEARANCE - MIN_BRIDGE_CLEARANCE + 1).ToList().GetShuffledList();
            bool isSolid = Random.value < SOLID_CHANCE;
            return clearances.Select(c => GetBridge(world, waterCoordinates, direction, width, avoidedSurfaces, c, isSolid)).FirstOrDefault(b => b != null);
        }

        private static Walkway GetBridge(World world, Vector2Int waterCoordinates, Direction direction, int width, List<SurfaceDef> avoidedSurfaces, int clearance, bool isSolid)
        {
            WaterNode water = world.GetWaterNode(waterCoordinates);
            if (water == null) return null;

            int thickness = Walkway.GetThickness(isSolid);
            int altitude = water.WaterBody.ShoreHeight + clearance + thickness;
            WalkwayRow firstRow = new WalkwayRow(GetRow(waterCoordinates, direction, width), altitude, altitude);
            if (!CanBridgeOver(world, firstRow, thickness)) return null;

            // Continue in both directions until it's possible to go down to the ground
            List<WalkwayRow> rows = new List<WalkwayRow>() { firstRow };
            Walkway endStairs = ExtendBridge(world, rows, direction, thickness);
            if (endStairs == null) return null;

            rows = rows.Select(r => r.GetReversed()).Reverse().ToList();
            Walkway startStairs = ExtendBridge(world, rows, HelperFunctions.GetOppositeDirection(direction), thickness);
            if (startStairs == null) return null;
            rows = rows.Select(r => r.GetReversed()).Reverse().ToList();

            for (int i = 0; i < rows.Count; i++) rows[i].HasPillars = i % PILLAR_INTERVAL == 0 || i == rows.Count - 1;

            // Put everything together
            List<WalkwayRow> allRows = startStairs.Rows.Select(r => r.GetReversed()).Reverse().Concat(rows).Concat(endStairs.Rows).ToList();
            Walkway bridge = new Walkway(direction, allRows, startStairs.EndGround.GetReversed(), endStairs.EndGround, isSolid) { FenceHeight = Random.Range(1, MAX_BRIDGE_FENCE_HEIGHT + 1) };

            Parcel area = Parcel.GetBounds(bridge.Coordinates).GetExpanded(world, MIN_BRIDGE_DISTANCE);
            if (area.HasAny(world, n => n.SurfaceDef.HasStairsOnSlopes || (avoidedSurfaces != null && avoidedSurfaces.Contains(n.SurfaceDef)))) return null;

            return bridge;
        }

        /// <summary>
        /// Adds flat rows to a bridge until stairs to the ground are possible and returns those stairs.
        /// </summary>
        private static Walkway ExtendBridge(World world, List<WalkwayRow> rows, Direction direction, int thickness)
        {
            int altitude = rows.Last().EndAltitude;
            while (rows.Count <= MAX_BRIDGE_LENGTH)
            {
                List<Vector2Int> coordinates = GetNextRow(rows.Last().Coordinates, direction);

                Walkway stairs = GetStairs(world, coordinates, direction, altitude, hasPlatform: false);
                if (stairs != null) return stairs;

                WalkwayRow row = new WalkwayRow(coordinates, altitude, altitude);
                if (!CanBridgeOver(world, row, thickness)) return null;
                rows.Add(row);
            }
            return null;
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
            foreach (WalkwayRow row in walkway.Rows) BuildRow(world, walkway, row, style);

            if (walkway.IsBridge && Random.value < LADDER_CHANCE) TryBuildLadder(world, walkway);
        }

        private static void BuildRow(World world, Walkway walkway, WalkwayRow row, WalkwayStyle style)
        {
            Direction direction = walkway.Direction;

            // Nodes
            List<DynamicNode> nodes = new List<DynamicNode>();
            foreach (Vector2Int coordinates in row.Coordinates)
            {
                RemoveObstacles(world, coordinates);

                DynamicNode node = world.GetGroundNode(coordinates);
                if (IsAboveTerrain(row, node, walkway.Thickness))
                {
                    if (walkway.IsSolid) node = world.BuildBlock(coordinates, row.MinAltitude - walkway.Thickness, style.Surface, style.WallMaterial, updateWorld: false);
                    else node = world.BuildAirNode(coordinates, row.MinAltitude, style.Surface, updateWorld: false);
                }

                Direction upwards = row.EndAltitude > row.StartAltitude ? direction : HelperFunctions.GetOppositeDirection(direction);
                if (row.IsFlat) node.SetAltitude(row.MinAltitude);
                else node.SetAltitude(HelperFunctions.GetSlopeHeights(row.MinAltitude, upwards));
                node.SetSurface(style.Surface);
                node.SetBlockWallMaterials(style.WallMaterial);

                nodes.Add(node);
            }

            // Fences and pillars
            BuildRowEdge(world, nodes.First(), HelperFunctions.GetPreviousSideDirection(direction), walkway, row, style);
            BuildRowEdge(world, nodes.Last(), HelperFunctions.GetNextSideDirection(direction), walkway, row, style);
        }

        private static void BuildRowEdge(World world, DynamicNode node, Direction side, Walkway walkway, WalkwayRow row, WalkwayStyle style)
        {
            world.BuildFence(style.Fence, node, side, walkway.FenceHeight, updateWorld: false);

            if (!row.HasPillars) return;

            DynamicNode ground = world.GetGroundNode(node.WorldCoordinates);
            Direction corner = HelperFunctions.GetCorners().First(c => HelperFunctions.GetAffectedSides(c).Contains(side) && HelperFunctions.GetAffectedSides(c).Contains(walkway.Direction));
            for (int y = ground.Altitude[corner]; y < row.MinAltitude - walkway.Thickness; y++)
            {
                world.BuildWall(new Vector3Int(node.WorldCoordinates.x, y, node.WorldCoordinates.y), corner, WallShapeDefOf.Corner, style.WallMaterial, updateWorld: false);
            }
        }

        /// <summary>
        /// Builds a ladder leading up to a random flat part of the bridge, from the water or ground next to it. That part has no fence then.
        /// </summary>
        private static void TryBuildLadder(World world, Walkway bridge)
        {
            foreach (WalkwayRow row in bridge.Rows.Where(r => r.IsFlat && !r.HasPillars).ToList().GetShuffledList())
            {
                bool isLeft = Random.value < 0.5f;
                Direction side = isLeft ? HelperFunctions.GetPreviousSideDirection(bridge.Direction) : HelperFunctions.GetNextSideDirection(bridge.Direction);
                Direction ladderSide = HelperFunctions.GetOppositeDirection(side); // On the node below
                DynamicNode bridgeNode = world.GetDynamicNodes(isLeft ? row.Coordinates.First() : row.Coordinates.Last()).Last();

                DynamicNode ground = world.GetAdjacentGroundNode(bridgeNode, side);
                if (ground == null) continue;
                BlockmapNode bottomNode = ground.IsCenterUnderWater ? ground.WaterNode : ground;
                bottomNode.RecalculatePassability(); // Not done yet in world generation
                if (bottomNode.IsImpassable() || !world.CanBuildLadder(bottomNode, ladderSide, bridgeNode)) continue;

                world.RemoveFence(bridgeNode.Fences[side], updateWorld: false);
                world.BuildLadder(bottomNode, bridgeNode, ladderSide, updateWorld: false);
                return;
            }
        }

        private static void RemoveObstacles(World world, Vector2Int coordinates)
        {
            DynamicNode ground = world.GetGroundNode(coordinates);
            world.RemoveEntities(ground, updateWorld: false);
            foreach (Fence fence in ground.Fences.Values.ToList()) world.RemoveFence(fence, updateWorld: false);
        }

        #endregion

        /// <summary>
        /// Builds a wooden bridge over the water at the given node, along the longer side of the parcel and as wide as the shorter one.
        /// </summary>
        public static void GenerateBridge(World world, Parcel parcel, BlockmapNode node, bool updateWorld)
        {
            Direction direction = parcel.Dimensions.x > parcel.Dimensions.y ? Direction.E : Direction.N;
            int width = Mathf.Min(parcel.Dimensions.x, parcel.Dimensions.y);
            Walkway bridge = GetBridge(world, node.WorldCoordinates, direction, width);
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
