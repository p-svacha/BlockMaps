using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UltimateNoiseLibrary;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    /// <summary>
    /// Class containing logic for procedurally generated buildings that can be placed on the map, consisting of various world objects.
    /// <br/>First, a blueprint is created (footprint, rooms, doors). Then everything gets built according to it.
    /// </summary>
    public static class ShackGenerator
    {
        public static ShackInformation GeneratedShackInfo;

        private const int MIN_SIZE = 5;
        private const int HEIGHT = 5;
        private const int DOOR_HEIGHT = 4;
        private const float MIN_DOOR_DISTANCE = 3f; // Between outside doors
        private const int WINDOW_LOWER_MARGIN = 2;
        private const int WINDOW_HEIGHT = 2;

        // Rooms
        private const int MAX_ROOMS = 4;
        private const int MIN_ROOM_LENGTH = 3;
        private const int MIN_ROOM_AREA = 9;
        private const int TARGET_ROOM_AREA = 18; // The amount of possible rooms depends on this

        // Probabilities
        private const float CLOSED_CHANCE = 0.1f; // No doors and windows at all
        private const float INNER_DOOR_CHANCE = 0.15f; // Else it's an open doorway
        private const float THIRD_DOOR_CHANCE = 0.4f;
        private const float LADDER_CHANCE = 0.04f; // Per outside wall
        private const float WINDOW_NOISE_THRESHOLD = 0.65f;

        private static SurfaceDef FloorSurface => SurfaceDefOf.WoodParquet;
        private static SurfaceDef RoofSurface => SurfaceDefOf.CorrugatedSteel;
        private static SurfaceDef TerraceSurface => SurfaceDefOf.Concrete;
        private static SurfaceDef StairsSurface => SurfaceDefOf.WoodPlanks;

        /// <summary>
        /// All surfaces that nodes of a shack can have. The terrain around must not change them.
        /// </summary>
        public static List<SurfaceDef> Surfaces => new List<SurfaceDef>() { FloorSurface, RoofSurface, TerraceSurface, StairsSurface };

        private static List<WallMaterialDef> WallMaterials => new List<WallMaterialDef>()
        {
            WallMaterialDefOf.Brick,
            WallMaterialDefOf.WoodPlanks,
        };

        // Blueprint of the current shack (all in world coordinates)
        private static World World;
        private static int FloorAltitude;
        private static WallMaterialDef WallMaterial;
        private static WallMaterialDef FoundationMaterial;
        private static HashSet<Vector2Int> InsideCoordinates;
        private static HashSet<Vector2Int> RoofCoordinates;
        private static HashSet<Vector2Int> TerraceCoordinates;
        private static HashSet<Vector2Int> BigPillars;
        private static Dictionary<Vector2Int, Direction> SmallPillars; // Value is the corner on the node
        private static List<List<Vector2Int>> Rooms;
        private static List<ShackOpening> InnerOpenings;
        private static List<ShackOpening> OutsideDoors;

        public static void GenerateShack(World world, Parcel parcel, BlockmapNode node, bool updateWorld)
        {
            if (parcel.Dimensions.x < MIN_SIZE) return;
            if (parcel.Dimensions.y < MIN_SIZE) return;

            World = world;
            FloorAltitude = node.BaseAltitude;
            WallMaterial = WallMaterials.RandomElement();
            FoundationMaterial = Random.value < 0.5f ? WallMaterialDefOf.MetalDark : WallMaterial;

            // Blueprint
            CreateFootprint(parcel);
            DivideIntoRooms();

            // Outside
            RemoveObstacles();
            BuildTerrace();
            OutsideDoors = new List<ShackOpening>();
            if (Random.value >= CLOSED_CHANCE) ChooseOutsideDoors();
            List<ShackEntrance> entrances = BuildEntrances();
            bool isClosed = OutsideDoors.Count == 0;

            // Building
            Dictionary<Vector2Int, BlockmapNode> floorNodes = BuildFloor(isClosed);
            Dictionary<Vector2Int, BlockmapNode> roofNodes = BuildRoof();
            BuildRooms(floorNodes, roofNodes, hasWindows: !isClosed);
            BuildPillars();

            if (updateWorld) world.UpdateWorldSystems(GetUpdateArea(parcel));

            GeneratedShackInfo = new ShackInformation
            {
                Entrances = entrances,
            };
        }

        #region Blueprint

        /// <summary>
        /// Defines which coordinates are inside, have a roof, etc. Starts as a rectangle in the center of the parcel and then cuts out some corners.
        /// </summary>
        private static void CreateFootprint(Parcel parcel)
        {
            InsideCoordinates = new HashSet<Vector2Int>();
            RoofCoordinates = new HashSet<Vector2Int>();
            TerraceCoordinates = new HashSet<Vector2Int>();
            BigPillars = new HashSet<Vector2Int>();
            SmallPillars = new Dictionary<Vector2Int, Direction>();

            Vector2Int size = new Vector2Int(Random.Range(MIN_SIZE, parcel.Dimensions.x + 1), Random.Range(MIN_SIZE, parcel.Dimensions.y + 1));
            Parcel building = new Parcel(parcel.Position + parcel.Dimensions / 2 - size / 2, size);

            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    InsideCoordinates.Add(building.GetWorldCoordinates(x, y));
                    RoofCoordinates.Add(building.GetWorldCoordinates(x, y));
                }
            }

            int numCutCorners = Random.Range(0, 2 + 1);
            foreach (Direction corner in HelperFunctions.GetCorners().RandomElements(numCutCorners))
            {
                CutCorner(building, corner);
            }
        }

        /// <summary>
        /// Cuts a corner out of the footprint. It may still have a roof with a pillar, and a terrace below.
        /// </summary>
        private static void CutCorner(Parcel building, Direction corner)
        {
            Vector2Int size = building.Dimensions;
            int cutLengthX = Random.Range(2, ((int)(size.x * 0.75f)) + 1);
            int cutLengthY = Random.Range(2, ((int)(size.y * 0.75f)) + 1);
            int startX = HelperFunctions.GetAffectedDirections(corner).Contains(Direction.W) ? 0 : size.x - cutLengthX;
            int startY = HelperFunctions.GetAffectedDirections(corner).Contains(Direction.S) ? 0 : size.y - cutLengthY;

            List<Vector2Int> cutCoordinates = new List<Vector2Int>();
            for (int x = startX; x < startX + cutLengthX; x++)
                for (int y = startY; y < startY + cutLengthY; y++)
                    cutCoordinates.Add(building.GetWorldCoordinates(x, y));

            // Don't cut if the rest would be too small or fall apart into several buildings
            if (!IsValidRoom(InsideCoordinates.Except(cutCoordinates).ToList())) return;

            InsideCoordinates.ExceptWith(cutCoordinates);

            bool keepRoof = Random.value < 0.5f;
            if (keepRoof)
            {
                RoofCoordinates.UnionWith(cutCoordinates);

                Vector2Int cornerCoordinates = building.GetWorldCoordinates(HelperFunctions.GetCornerCoordinates(size, corner));
                PillarType pillar = new List<PillarType>() { PillarType.None, PillarType.Small, PillarType.Big }.RandomElement();
                if (pillar == PillarType.Small) SmallPillars.Add(cornerCoordinates, corner);
                if (pillar == PillarType.Big) BigPillars.Add(cornerCoordinates);
            }
            else RoofCoordinates.ExceptWith(cutCoordinates);

            bool makeTerrace = Random.value < 0.5f;
            if (makeTerrace) TerraceCoordinates.UnionWith(cutCoordinates);
        }

        /// <summary>
        /// Splits the biggest room in two until there are enough. The two parts are always connected, so every room can be reached from every other one.
        /// </summary>
        private static void DivideIntoRooms()
        {
            Rooms = new List<List<Vector2Int>>() { InsideCoordinates.ToList() };
            InnerOpenings = new List<ShackOpening>();

            int maxRooms = Mathf.Clamp(InsideCoordinates.Count / TARGET_ROOM_AREA, 1, MAX_ROOMS);
            int numRooms = Random.Range(Mathf.Min(2, maxRooms), maxRooms + 1);
            while (Rooms.Count < numRooms)
            {
                List<Vector2Int> biggestRoom = Rooms.OrderByDescending(r => r.Count).First();
                if (!TryDivideRoom(biggestRoom)) return;
            }
        }

        private static bool TryDivideRoom(List<Vector2Int> room)
        {
            int minX = room.Min(c => c.x);
            int minY = room.Min(c => c.y);
            int lengthX = room.Max(c => c.x) - minX + 1;
            int lengthY = room.Max(c => c.y) - minY + 1;

            // Always divide the longer side, so that rooms don't get too narrow
            bool divideX = lengthX > lengthY || (lengthX == lengthY && Random.value < 0.5f);
            int length = divideX ? lengthX : lengthY;

            List<int> positions = new List<int>();
            for (int i = MIN_ROOM_LENGTH; i <= length - MIN_ROOM_LENGTH; i++) positions.Add(i);

            foreach (int position in positions.GetShuffledList())
            {
                List<Vector2Int> part1 = room.Where(c => divideX ? c.x < minX + position : c.y < minY + position).ToList();
                List<Vector2Int> part2 = room.Except(part1).ToList();
                if (!IsValidRoom(part1) || !IsValidRoom(part2)) continue;

                Rooms.Remove(room);
                Rooms.Add(part1);
                Rooms.Add(part2);

                // Connect the parts
                Direction side = divideX ? Direction.E : Direction.N;
                Vector2Int openingCoordinates = part1.Where(c => part2.Contains(HelperFunctions.GetCoordinatesInDirection(c, side))).ToList().RandomElement();
                InnerOpenings.Add(new ShackOpening(openingCoordinates, side, hasDoor: Random.value < INNER_DOOR_CHANCE));

                return true;
            }

            return false;
        }

        /// <summary>
        /// Returns if a room is big enough and all of its coordinates are connected.
        /// </summary>
        private static bool IsValidRoom(List<Vector2Int> room)
        {
            if (room.Count < MIN_ROOM_AREA) return false;

            HashSet<Vector2Int> remaining = room.ToHashSet();
            Queue<Vector2Int> toCheck = new Queue<Vector2Int>();
            toCheck.Enqueue(room[0]);
            remaining.Remove(room[0]);
            while (toCheck.Count > 0)
            {
                Vector2Int coordinates = toCheck.Dequeue();
                foreach (Direction side in HelperFunctions.GetSides())
                {
                    Vector2Int adjacent = HelperFunctions.GetCoordinatesInDirection(coordinates, side);
                    if (remaining.Remove(adjacent)) toCheck.Enqueue(adjacent);
                }
            }
            return remaining.Count == 0;
        }

        /// <summary>
        /// Chooses at least 2 doors, if possible in different rooms and on different sides, so that the shack can be crossed. If that's not possible, there are none.
        /// </summary>
        private static void ChooseOutsideDoors()
        {
            // Find all possible doors
            HashSet<Vector2Int> buildingCoordinates = InsideCoordinates.Union(BigPillars).Union(SmallPillars.Keys).ToHashSet();
            List<ShackOpening> candidates = new List<ShackOpening>();
            foreach (Vector2Int coordinates in InsideCoordinates)
            {
                if (InnerOpenings.Any(o => o.HasDoor && (o.Coordinates == coordinates || o.OtherCoordinates == coordinates))) continue; // Doors would be in each others way

                foreach (Direction side in HelperFunctions.GetSides())
                {
                    Vector2Int outsideCoordinates = HelperFunctions.GetCoordinatesInDirection(coordinates, side);
                    if (InsideCoordinates.Contains(outsideCoordinates)) continue;

                    List<Vector2Int> stairs = TerrainFunctions.GetStairsCoordinates(World, outsideCoordinates, side, FloorAltitude);
                    if (stairs == null || stairs.Any(c => buildingCoordinates.Contains(c))) continue;

                    candidates.Add(new ShackOpening(coordinates, side, hasDoor: true, stairs));
                }
            }
            candidates = candidates.GetShuffledList();

            // Choose the ones that fit best to the already chosen ones
            int numDoors = Rooms.Count > 1 && Random.value < THIRD_DOOR_CHANCE ? 3 : 2;
            while (OutsideDoors.Count < numDoors)
            {
                List<ShackOpening> options = candidates.Where(c => OutsideDoors.All(d => CanCombineDoors(c, d))).ToList();
                if (options.Count == 0) break;

                ShackOpening door = options.FirstOrDefault(c => OutsideDoors.All(d => GetRoom(d.Coordinates) != GetRoom(c.Coordinates)));
                OutsideDoors.Add(door ?? options[0]);
            }

            if (OutsideDoors.Count < 2) OutsideDoors.Clear();
        }

        private static bool CanCombineDoors(ShackOpening door1, ShackOpening door2)
        {
            if (door1.Side == door2.Side) return false;
            if (Vector2Int.Distance(door1.Coordinates, door2.Coordinates) < MIN_DOOR_DISTANCE) return false;
            if (door1.StairsCoordinates.Intersect(door2.StairsCoordinates).Any()) return false;
            return true;
        }

        private static List<Vector2Int> GetRoom(Vector2Int coordinates) => Rooms.First(r => r.Contains(coordinates));

        #endregion

        #region Build

        private static void RemoveObstacles()
        {
            foreach (Vector2Int coordinates in RoofCoordinates.Union(InsideCoordinates).Union(TerraceCoordinates))
            {
                DynamicNode ground = World.GetGroundNode(coordinates);
                World.RemoveEntities(ground, updateWorld: false);
                foreach (Fence fence in ground.Fences.Values.ToList()) World.RemoveFence(fence, updateWorld: false);
            }
        }

        private static void BuildTerrace()
        {
            foreach (Vector2Int coordinates in TerraceCoordinates)
            {
                DynamicNode ground = World.GetGroundNode(coordinates);
                ground.SetAltitude(FloorAltitude);
                ground.SetSurface(TerraceSurface);
            }
            foreach (Vector2Int coordinates in TerraceCoordinates)
            {
                TerrainFunctions.SmoothOutside(World, new Parcel(coordinates, Vector2Int.one), ignoredSurfaces: Surfaces);
            }
        }

        /// <summary>
        /// Connects all outside doors to the ground, with stairs where necessary.
        /// </summary>
        private static List<ShackEntrance> BuildEntrances()
        {
            List<ShackEntrance> entrances = new List<ShackEntrance>();
            foreach (ShackOpening door in OutsideDoors)
            {
                DynamicNode groundNode = TerrainFunctions.BuildStairs(World, door.StairsCoordinates, door.Side, FloorAltitude, StairsSurface, WallMaterialDefOf.WoodPlanks, Surfaces);
                entrances.Add(new ShackEntrance() { GroundNode = groundNode, Direction = door.Side });
            }
            return entrances;
        }

        /// <summary>
        /// Lowers the ground or creates air nodes for the floor.
        /// </summary>
        private static Dictionary<Vector2Int, BlockmapNode> BuildFloor(bool isClosed)
        {
            Dictionary<Vector2Int, BlockmapNode> floorNodes = new Dictionary<Vector2Int, BlockmapNode>();
            foreach (Vector2Int coordinates in InsideCoordinates)
            {
                DynamicNode ground = World.GetGroundNode(coordinates);
                if (ground.BaseAltitude >= FloorAltitude) // Adjust ground
                {
                    ground.SetAltitude(FloorAltitude);
                    ground.SetSurface(FloorSurface);
                    floorNodes.Add(coordinates, ground);
                }
                else // Create air node
                {
                    if (ground.MaxAltitude >= FloorAltitude) ground.SetAltitude(FloorAltitude - 1); // Lower ground if it would intersect new air node
                    ground.AddTag(NodeTags.NO_SPAWN); // Can't be reached
                    floorNodes.Add(coordinates, World.BuildAirNode(coordinates, FloorAltitude, FloorSurface, updateWorld: false));
                }

                if (isClosed) floorNodes[coordinates].AddTag(NodeTags.NO_SPAWN);
            }
            return floorNodes;
        }

        private static Dictionary<Vector2Int, BlockmapNode> BuildRoof()
        {
            Dictionary<Vector2Int, BlockmapNode> roofNodes = new Dictionary<Vector2Int, BlockmapNode>();
            foreach (Vector2Int coordinates in RoofCoordinates)
            {
                roofNodes.Add(coordinates, World.BuildAirNode(coordinates, FloorAltitude + HEIGHT, RoofSurface, updateWorld: false));
            }
            return roofNodes;
        }

        /// <summary>
        /// Builds all walls with their doors, windows and ladders and registers the rooms.
        /// </summary>
        private static void BuildRooms(Dictionary<Vector2Int, BlockmapNode> floorNodes, Dictionary<Vector2Int, BlockmapNode> roofNodes, bool hasWindows)
        {
            Dictionary<Direction, PerlinNoise> windowNoises = new Dictionary<Direction, PerlinNoise>();
            foreach (Direction side in HelperFunctions.GetSides()) windowNoises.Add(side, new PerlinNoise(scale: 0.2f));

            HashSet<Vector2Int> builtCoordinates = new HashSet<Vector2Int>(); // Walls between two rooms are only built once
            foreach (List<Vector2Int> room in Rooms)
            {
                List<Wall> walls = new List<Wall>();
                foreach (Vector2Int coordinates in room)
                {
                    foreach (Direction side in HelperFunctions.GetSides())
                    {
                        Vector2Int adjacentCoordinates = HelperFunctions.GetCoordinatesInDirection(coordinates, side);
                        if (room.Contains(adjacentCoordinates)) continue;

                        if (InsideCoordinates.Contains(adjacentCoordinates)) // Wall to another room
                        {
                            if (builtCoordinates.Contains(adjacentCoordinates)) continue;

                            ShackOpening opening = InnerOpenings.FirstOrDefault(o => o.IsBetween(coordinates, adjacentCoordinates));
                            walls.AddRange(BuildWall(floorNodes[coordinates], side, FloorAltitude, WallMaterial, opening, hasWindow: false));
                        }
                        else // Wall to outside
                        {
                            ShackOpening door = OutsideDoors.FirstOrDefault(o => o.IsBetween(coordinates, adjacentCoordinates));
                            bool hasWindow = hasWindows && windowNoises[side].GetValue(coordinates.x, coordinates.y) > WINDOW_NOISE_THRESHOLD;
                            walls.AddRange(BuildWall(floorNodes[coordinates], side, World.GetGroundNode(coordinates).BaseAltitude, FoundationMaterial, door, hasWindow));

                            if (Random.value < LADDER_CHANCE) TryBuildLadder(adjacentCoordinates, HelperFunctions.GetOppositeDirection(side), roofNodes[coordinates]);
                        }
                    }
                }
                builtCoordinates.UnionWith(room);

                World.AddRoom("shack room", room.Select(c => floorNodes[c]).ToList(), walls);
            }
        }

        /// <summary>
        /// Builds the full wall on one side of a floor node, from the given altitude up to the roof.
        /// </summary>
        private static List<Wall> BuildWall(BlockmapNode floorNode, Direction side, int startAltitude, WallMaterialDef foundationMaterial, ShackOpening opening, bool hasWindow)
        {
            if (opening != null && opening.HasDoor) World.BuildDoor(floorNode, side, DOOR_HEIGHT, isMirrored: Random.value < 0.5f, updateWorld: false);

            List<Wall> walls = new List<Wall>();
            for (int y = startAltitude; y < FloorAltitude + HEIGHT; y++)
            {
                int height = y - FloorAltitude;
                if (opening != null && height >= 0 && height < DOOR_HEIGHT) continue;

                bool isWindow = hasWindow && opening == null && height >= WINDOW_LOWER_MARGIN && height < WINDOW_LOWER_MARGIN + WINDOW_HEIGHT;
                WallShapeDef shape = isWindow ? WallShapeDefOf.Window : WallShapeDefOf.Solid;
                WallMaterialDef material = height <= 0 ? foundationMaterial : WallMaterial;
                walls.Add(World.BuildWall(new Vector3Int(floorNode.WorldCoordinates.x, y, floorNode.WorldCoordinates.y), side, shape, material, updateWorld: false));
            }
            return walls;
        }

        private static void TryBuildLadder(Vector2Int coordinates, Direction side, BlockmapNode roofNode)
        {
            DynamicNode groundNode = World.GetGroundNode(coordinates);
            if (groundNode == null || groundNode.IsImpassable()) return;
            if (OutsideDoors.Any(d => d.StairsCoordinates.Contains(coordinates))) return;
            if (!World.CanBuildLadder(groundNode, side, roofNode)) return;

            World.BuildLadder(groundNode, roofNode, side, updateWorld: false);
        }

        private static void BuildPillars()
        {
            foreach (Vector2Int coordinates in BigPillars.Where(c => RoofCoordinates.Contains(c)))
            {
                DynamicNode groundNode = World.GetGroundNode(coordinates);
                groundNode.AddTag(NodeTags.NO_SPAWN); // Can't be reached
                foreach (Direction side in HelperFunctions.GetSides()) BuildPillarWall(groundNode, side, groundNode.BaseAltitude, WallShapeDefOf.Solid);
            }
            foreach (KeyValuePair<Vector2Int, Direction> pillar in SmallPillars.Where(p => RoofCoordinates.Contains(p.Key)))
            {
                DynamicNode groundNode = World.GetGroundNode(pillar.Key);
                BuildPillarWall(groundNode, pillar.Value, groundNode.Altitude[pillar.Value], WallShapeDefOf.Corner);
            }
        }

        private static void BuildPillarWall(BlockmapNode node, Direction side, int startAltitude, WallShapeDef shape)
        {
            for (int y = startAltitude; y < FloorAltitude + HEIGHT; y++)
            {
                World.BuildWall(new Vector3Int(node.WorldCoordinates.x, y, node.WorldCoordinates.y), side, shape, WallMaterial, updateWorld: false);
            }
        }

        /// <summary>
        /// Returns the parcel including everything around it that may have changed because of stairs and smoothed terrain.
        /// </summary>
        private static Parcel GetUpdateArea(Parcel parcel)
        {
            int margin = 2 * TerrainFunctions.MAX_STAIRS_LENGTH;
            int minX = Mathf.Max(parcel.MinX - margin, 0);
            int minY = Mathf.Max(parcel.MinY - margin, 0);
            int maxX = Mathf.Min(parcel.MaxX + margin, World.NumNodesPerSide);
            int maxY = Mathf.Min(parcel.MaxY + margin, World.NumNodesPerSide);
            return new Parcel(new Vector2Int(minX, minY), new Vector2Int(maxX - minX, maxY - minY));
        }

        #endregion

        /// <summary>
        /// A place in a wall to walk through, with or without a door.
        /// </summary>
        private class ShackOpening
        {
            public Vector2Int Coordinates { get; private set; }
            public Direction Side { get; private set; }
            public bool HasDoor { get; private set; }

            /// <summary>
            /// All coordinates used by the stairs leading to this opening from outside.
            /// </summary>
            public List<Vector2Int> StairsCoordinates { get; private set; }

            public Vector2Int OtherCoordinates => HelperFunctions.GetCoordinatesInDirection(Coordinates, Side);

            public ShackOpening(Vector2Int coordinates, Direction side, bool hasDoor, List<Vector2Int> stairsCoordinates = null)
            {
                Coordinates = coordinates;
                Side = side;
                HasDoor = hasDoor;
                StairsCoordinates = stairsCoordinates;
            }

            public bool IsBetween(Vector2Int a, Vector2Int b) => (Coordinates == a && OtherCoordinates == b) || (Coordinates == b && OtherCoordinates == a);
        }
    }

    public class ShackInformation
    {
        /// <summary>
        /// Empty if the shack is completely closed.
        /// </summary>
        public List<ShackEntrance> Entrances;
    }

    public class ShackEntrance
    {
        /// <summary>
        /// The first ground node outside, at the end of the stairs if there are some.
        /// </summary>
        public DynamicNode GroundNode;

        /// <summary>
        /// The direction leading away from the shack.
        /// </summary>
        public Direction Direction;
    }

    #region Enums

    public enum PillarType
    {
        None,
        Big,
        Small
    }

    #endregion
}
