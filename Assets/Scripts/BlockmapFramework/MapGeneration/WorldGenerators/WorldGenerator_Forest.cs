using BlockmapFramework;
using BlockmapFramework.WorldGeneration;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UltimateNoiseLibrary;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    public class WorldGenerator_Forest : WorldGenerator
    {
        public override string Label => "Forest";
        public override string Description => "A forest with varying density across different regions. Dirt paths make moving throught the forest easier. Some shacks and ponds may be scattered throughout the forest.";
        public override bool StartAsVoid => false;

        private int[,] HeightMap;

        private static Dictionary<EntityDef, float> TreeProbabilities = new Dictionary<EntityDef, float>()
        {
            { EntityDefOf.Pine_01_Tiny, 1f },
            { EntityDefOf.Pine_01_Small, 1f },
            { EntityDefOf.Pine_01_Medium, 1f },
            { EntityDefOf.Pine_01_Big, 1f },
            { EntityDefOf.Log_01_Small, 0.3f },
        };

        protected override List<System.Action> GetGenerationSteps()
        {
            return new List<System.Action>()
            {
                GenerateNoise,
                ApplyHeightmap,
                AddWaterBodies,
                AddHedges,
                AddForests,
                AddPaths,
                AddShacks,
                AddFencesAroundPaths,
            };
        }

        #region HeightMap

        private void GenerateNoise()
        {
            PerlinNoise noise = new PerlinNoise(scale: 0.02f);
            LayerOperation op = new LayerOperation(4, 2, 0.5f);

            float heightModifier = 20f;
            HeightMap = new int[WorldSize + 1, WorldSize + 1];
            for (int x = 0; x < WorldSize + 1; x++)
            {
                for (int y = 0; y < WorldSize + 1; y++)
                {
                    float value = op.DoOperation(new GradientNoise[] { noise }, x, y);
                    value *= heightModifier;
                    HeightMap[x, y] = (int)(value);
                }
            }
        }

        private void ApplyHeightmap()
        {

            foreach (DynamicNode n in World.GetAllGroundNodes())
            {
                Dictionary<Direction, int> nodeHeights = new Dictionary<Direction, int>()
                    {
                        { Direction.SW, HeightMap[n.WorldCoordinates.x, n.WorldCoordinates.y] },
                        { Direction.SE, HeightMap[n.WorldCoordinates.x + 1, n.WorldCoordinates.y] },
                        { Direction.NE, HeightMap[n.WorldCoordinates.x + 1, n.WorldCoordinates.y + 1] },
                        { Direction.NW, HeightMap[n.WorldCoordinates.x, n.WorldCoordinates.y + 1] },
                    };
                n.SetAltitude(nodeHeights);
            }
        }

        #endregion

        #region Water

        private void AddWaterBodies()
        {
            int numWaterBodies = 0;
            int attempts = 0;

            int targetAttempts = WorldSize / 5;

            while (attempts < targetAttempts)
            {
                attempts++;
                DynamicNode n = World.GetRandomGroundNode();
                WaterBody b = World.CanAddWater(n, 3);
                if (b != null)
                {
                    World.AddWaterBody(b, updateWorld: false);
                    numWaterBodies++;
                }
            }

            // End
            Log("Generated " + numWaterBodies + " water bodies after " + attempts + " attempts.");
        }

        #endregion

        #region Hedges

        private int MIN_HEDGE_LENGTH = 3;
        private int MAX_HEDGE_LENGTH = 12;

        private int MIN_HEDGE_HEIGHT = 2;
        private int MAX_HEDGE_HEIGHT = 4;

        private void AddHedges()
        {
            int numHedges = TotalNumChunks / 2;
            for(int i = 0; i < numHedges; i++)
            {
                int hedgeLength = Random.Range(MIN_HEDGE_LENGTH, MAX_HEDGE_LENGTH + 1);
                int hedgeHeight = Random.Range(MIN_HEDGE_HEIGHT, MAX_HEDGE_HEIGHT + 1);

                Vector2Int position = GetRandomWorldCoordinates();
                List<Vector2Int> previousPositions = new List<Vector2Int>();

                for(int j = 0; j < hedgeLength; j++)
                {
                    previousPositions.Add(position);
                    if (!World.IsInWorld(position)) break;

                    DynamicNode node = World.GetGroundNode(position);
                    EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                    {
                        Def = EntityDefOf.ProcHedge,
                        PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(node),
                        CustomHeight = hedgeHeight,
                    });

                    // Next position
                    int numAttempts = 0;
                    Vector2Int nextPosition = position;
                    while (previousPositions.Contains(nextPosition) && numAttempts++ < 10)
                    {
                        nextPosition = HelperFunctions.GetCoordinatesInDirection(position, HelperFunctions.GetRandomSide());
                    }
                    position = nextPosition;
                }
            }
        }

        #endregion

        #region Trees

        private void AddForests()
        {
            PerlinNoise forestDensityMap = new PerlinNoise(scale: 0.1f);
            float densityModifier = 0.15f; // max tree chance per tile

            for (int x = 0; x < WorldSize; x++)
            {
                for (int y = 0; y < WorldSize; y++)
                {
                    float densityMapValue = forestDensityMap.GetValue(x, y);
                    if (densityMapValue > 0.3f && Random.value < densityMapValue * densityModifier)
                    {
                        EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                        {
                            DefProbabilities = TreeProbabilities,
                            PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(World.GetGroundNode(x,y)),
                        });
                    }
                }
            }
        }

        #endregion

        #region Paths

        private const int MIN_PATH_THICKNESS = 1;
        private const int MAX_PATH_THICKNESS = 3;
        private const float FENCE_PROBABILITY = 0.65f;

        /// <summary>
        /// The last node of each path. They never have fences, so that paths are no dead ends.
        /// </summary>
        private HashSet<DynamicNode> PathEnds;

        /// <summary>
        /// Adds some dirt paths to the map with a random walker algorithm.
        /// </summary>
        private void AddPaths()
        {
            PathEnds = new HashSet<DynamicNode>();
            int numStartPoints = NumChunksPerSide / 2;

            for(int i = 0; i < numStartPoints; i++)
            {
                Vector2 startPosition = GetRandomLandPosition();
                float startAngle = Random.Range(0, 360);

                // Create a path going to both directions
                int thickness = Random.Range(MIN_PATH_THICKNESS, MAX_PATH_THICKNESS + 1);
                List<DynamicNode> path = DrawPath(startPosition, startAngle, thickness);
                DrawPath(startPosition, startAngle + 180, thickness, existingPath: path);
            }
        }

        private Vector2 GetRandomLandPosition()
        {
            return World.GetAllGroundNodes().Where(n => n.WaterNode == null).ToList().RandomElement().WorldCoordinates;
        }

        private List<DynamicNode> DrawPath(Vector2 startPosition, float startAngle, int thickness, List<DynamicNode> existingPath = null)
        {
            List<DynamicNode> path = PathGenerator.DrawPath(World, startPosition, startAngle, thickness, SurfaceDefOf.DirtPath, WalkwayStyle.Wooden, ignoredSurfaces: ShackGenerator.Surfaces, existingPath);
            if (path.Count > 0) PathEnds.Add(path.Last());
            return path;
        }

        private void AddFencesAroundPaths()
        {
            // Create mask of where to create fences
            PerlinNoise fenceMask = new PerlinNoise(scale: 0.05f);
            CutoffOperation cutoff = new CutoffOperation(FENCE_PROBABILITY, FENCE_PROBABILITY);

            for (int x = 0; x < WorldSize; x++)
            {
                for (int y = 0; y < WorldSize; y++)
                {
                    Vector2Int worldCoordinates = new Vector2Int(x, y);
                    DynamicNode node = World.GetGroundNode(worldCoordinates);

                    // Check surface
                    if (node.SurfaceDef != SurfaceDefOf.DirtPath) continue;
                    if (node.WaterNode != null) continue;

                    // Keep the ends of paths, shack entrances and bridges open
                    if (PathEnds.Contains(node)) continue;
                    if (node.GetAdjacentGroundNodes8().Any(n => PathEnds.Contains(n) || World.GetNodes(n.WorldCoordinates).Any(x => ShackGenerator.Surfaces.Contains(x.SurfaceDef)))) continue;

                    // Check mask
                    float maskValue = cutoff.DoOperation(new GradientNoise[] { fenceMask }, x, y);
                    if (maskValue != 1) continue;

                    // Try to build fence on all side
                    foreach(Direction side in HelperFunctions.GetSides())
                    {
                        // Don't build if any adjacent node is path too
                        DynamicNode adjNode = World.GetAdjacentGroundNode(worldCoordinates, side);
                        if (adjNode == null || adjNode.SurfaceDef == SurfaceDefOf.DirtPath) continue;

                        DynamicNode cornerNodePre = World.GetAdjacentGroundNode(worldCoordinates, HelperFunctions.GetPreviousDirection8(side));
                        if (cornerNodePre == null || cornerNodePre.SurfaceDef == SurfaceDefOf.DirtPath)
                        {
                            DynamicNode adjNodePre = World.GetAdjacentGroundNode(worldCoordinates, HelperFunctions.GetPreviousSideDirection(side));
                            if (adjNodePre == null || adjNodePre.SurfaceDef != SurfaceDefOf.DirtPath) continue;
                        }

                        DynamicNode cornerNodePost = World.GetAdjacentGroundNode(worldCoordinates, HelperFunctions.GetNextDirection8(side));
                        if (cornerNodePost == null || cornerNodePost.SurfaceDef == SurfaceDefOf.DirtPath)
                        {
                            DynamicNode adjNodePost = World.GetAdjacentGroundNode(worldCoordinates, HelperFunctions.GetNextSideDirection(side));
                            if (adjNodePost == null || adjNodePost.SurfaceDef != SurfaceDefOf.DirtPath) continue;
                        } 
                        

                        // Build
                        World.BuildFence(FenceDefOf.WoodenFence, node, side, 1, updateWorld: false);
                    }
                }
            }
        }

        #endregion

        #region Shacks

        private const int MIN_SHACK_PARCEL_SIZE = 5;
        private const int MAX_SHACK_PARCEL_SIZE = 15;
        private const int MIN_SHACK_DISTANCE = 3; // To other shacks and bridges, because adjusting the terrain could disconnect them

        private void AddShacks()
        {
            float minShackDensity = 0.25f; // Min amount of shacks per num chunks per side
            float maxShackDensity = 1f; // Max amount of shacks per num chunks per side

            float shackDensity = Random.Range(minShackDensity, maxShackDensity);
            int targetShacks = Mathf.RoundToInt(NumChunksPerSide * shackDensity);

            int numShacks = 0;
            int attempts = 0;
            int maxAttempts = targetShacks * 20;
            while(numShacks < targetShacks && attempts < maxAttempts)
            {
                attempts++;

                if (TryPlaceRandomShack()) numShacks++;
            }

            Log($"Generated {numShacks}/{targetShacks} shacks after {attempts} attempts. Target density = {shackDensity}.");
        }

        private bool TryPlaceRandomShack()
        {
            int parcelSizeX = Random.Range(MIN_SHACK_PARCEL_SIZE, MAX_SHACK_PARCEL_SIZE + 1);
            int parcelSizeY = Random.Range(MIN_SHACK_PARCEL_SIZE, MAX_SHACK_PARCEL_SIZE + 1);
            Vector2Int parcelCenter = GetRandomWorldCoordinates();
            Vector2Int parcelPosition = new Vector2Int(parcelCenter.x - parcelSizeX / 2, parcelCenter.y - parcelSizeY / 2);

            Parcel parcel = new Parcel(parcelPosition, new Vector2Int(parcelSizeX, parcelSizeY));
            if(CanPlaceShack(parcel))
            {
                // Shack
                ShackGenerator.GenerateShack(World, parcel, World.GetGroundNode(parcelCenter), updateWorld: false);

                // Paths leading to shack
                foreach (ShackEntrance entrance in ShackGenerator.GeneratedShackInfo.Entrances)
                {
                    int thickness = Random.Range(MIN_PATH_THICKNESS, MAX_PATH_THICKNESS + 1);
                    float pathOffsetX = (Random.value * 0.5f) - 0.25f;
                    float pathOffsetY = (Random.value * 0.5f) - 0.25f;
                    DrawPath(entrance.GroundNode.WorldCoordinates + new Vector2(pathOffsetX, pathOffsetY), PathGenerator.GetAngle(entrance.Direction), thickness);
                }

                return true;
            }
            return false;
        }

        private bool CanPlaceShack(Parcel parcel)
        {
            if (!parcel.IsInWorld(World)) return false;
            if (parcel.HasAnyWater(World)) return false;
            if (ShackGenerator.Surfaces.Any(s => parcel.GetExpanded(World, MIN_SHACK_DISTANCE).HasAnyNodesWithSurface(World, s))) return false;
            if (parcel.HasAnyNodesWithSurface(World, SurfaceDefOf.DirtPath)) return false;
            return true;
        }



        #endregion
    }
}
