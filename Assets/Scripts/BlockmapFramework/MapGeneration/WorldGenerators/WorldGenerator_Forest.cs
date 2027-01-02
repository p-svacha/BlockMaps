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
        public override string Description => "A forest with varying density across different regions. Dirt paths make moving through the forest easier. Some shacks, ponds and cliffs may be scattered throughout the forest.";
        public override bool StartAsVoid => false;

        private static Dictionary<EntityDef, float> TreeProbabilities = new Dictionary<EntityDef, float>()
        {
            { EntityDefOf.Pine_01_Tiny, 1f },
            { EntityDefOf.Pine_01_Small, 1f },
            { EntityDefOf.Pine_01_Medium, 1f },
            { EntityDefOf.Pine_01_Big, 1f },
        };

        private static Dictionary<EntityDef, float> RockProbabilities = new Dictionary<EntityDef, float>()
        {
            { EntityDefOf.Rock_01_Small, 1f },
            { EntityDefOf.Rock_02_Small, 1f },
            { EntityDefOf.Rock_03_Small, 1f },
            { EntityDefOf.Rock_04_Small, 1f },
            { EntityDefOf.Rock_05_Small, 1f },
            { EntityDefOf.Rock_06_Small, 1f },
            { EntityDefOf.Rock_01_Medium, 2f },
            { EntityDefOf.Rock_01_Big, 1f },
            { EntityDefOf.Rock_01_Large, 0.5f },
        };

        private static Dictionary<EntityDef, float> LogProbabilities = new Dictionary<EntityDef, float>()
        {
            { EntityDefOf.Log_01_Short, 0.5f },
            { EntityDefOf.Log_01_Long, 0.5f },
        };

        protected override List<System.Action> GetGenerationSteps()
        {
            return new List<System.Action>()
            {
                ShapeTerrain,
                AddWaterBodies,
                AddRocks,
                AddHedges,
                AddForests,
                AddPaths,
                AddShacks,
                MakePathsWalkable,
                AddFencesAroundPaths,
                AddLogs,
            };
        }

        #region Terrain

        private const float MAX_ALTITUDE = 20f;
        private const int TERRAIN_STEP_HEIGHT = 6;

        private void ShapeTerrain()
        {
            GradientNoise height = new ModularGradientNoise(new GradientNoise[] { new PerlinNoise(scale: 0.02f) }, new LayerOperation(4, 2, 0.5f));
            GradientNoise slopeMask = new ModularGradientNoise(new GradientNoise[] { new PerlinNoise(scale: 0.04f) }, new CutoffOperation(0.6f, 0.72f));
            GradientNoise cliffMask = new ModularGradientNoise(new GradientNoise[] { new PerlinNoise(scale: 0.04f) }, new CutoffOperation(0.6f, 0.72f));

            TerrainShaper.ApplyHeight(World, height, MAX_ALTITUDE, TERRAIN_STEP_HEIGHT, slopeMask, cliffMask);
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

        #region Rocks

        private const float ROCK_CHANCE = 0.0015f; // Per node

        private void AddRocks()
        {
            ScatterEntities(World, RockProbabilities, ROCK_CHANCE, variantName: "Temperate", randomRotation: true);
        }

        #endregion

        #region Hedges

        private int MIN_HEDGE_LENGTH = 3;
        private int MAX_HEDGE_LENGTH = 12;

        private int MIN_HEDGE_HEIGHT = 2;
        private int MAX_HEDGE_HEIGHT = 4;

        private float HEDGE_TURN_CHANCE = 0.12f; // Per node

        private void AddHedges()
        {
            int numHedges = TotalNumChunks / 2;
            for (int i = 0; i < numHedges; i++) AddHedge();
        }

        /// <summary>
        /// Adds a mostly straight hedge starting at a random position. It ends early if something is in the way.
        /// </summary>
        private void AddHedge()
        {
            int length = Random.Range(MIN_HEDGE_LENGTH, MAX_HEDGE_LENGTH + 1);
            int height = Random.Range(MIN_HEDGE_HEIGHT, MAX_HEDGE_HEIGHT + 1);

            Vector2Int position = GetRandomWorldCoordinates();
            Direction direction = HelperFunctions.GetRandomSide();

            for (int i = 0; i < length; i++)
            {
                DynamicNode node = World.GetGroundNode(position);
                if (node == null) return;

                Entity hedge = EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                {
                    Def = EntityDefOf.ProcHedge,
                    PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(node),
                    CustomHeight = height,
                });
                if (hedge == null) return;

                // Next position
                if (Random.value < HEDGE_TURN_CHANCE) direction = Random.value < 0.5f ? HelperFunctions.GetNextSideDirection(direction) : HelperFunctions.GetPreviousSideDirection(direction);
                position = HelperFunctions.GetCoordinatesInDirection(position, direction);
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

        #region Logs

        private const float LOG_CHANCE = 0.01f; // Per node, but they need flat ground

        /// <summary>
        /// Adds fallen trees on the grass, but not right next to paths and shacks. The terrain can't change anymore afterwards, because one can walk on them.
        /// </summary>
        private void AddLogs()
        {
            HashSet<BlockmapNode> allowedNodes = World.GetAllGroundNodes().Where(n => n.SurfaceDef == SurfaceDefOf.Grass && n.GetAdjacentGroundNodes8().All(a => a.SurfaceDef == SurfaceDefOf.Grass)).ToHashSet<BlockmapNode>();
            ScatterEntities(World, LogProbabilities, LOG_CHANCE, variantName: "", randomRotation: true, allowedNodes);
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

        private void MakePathsWalkable()
        {
            PathGenerator.MakePathsWalkable(World, SurfaceDefOf.DirtPath, ignoredSurfaces: ShackGenerator.Surfaces);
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
                        EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                        {
                            Def = EntityDefOf.WoodenFence,
                            PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(node),
                            Rotation = side,
                            CustomHeight = 1,
                        });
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
