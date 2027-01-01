using BlockmapFramework;
using BlockmapFramework.Profiling;
using BlockmapFramework.WorldGeneration;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Contains functions to turn a world into a CTF map by creating all relevant zones, creating the flags, characters, etc.
    /// </summary>
    public static class CtfMapGenerator
    {
        // Context
        private static CtfMatch Match;

        // Flag spawn
        private const int MIN_FLAG_MAP_EDGE_OFFSET_ABSOLUTE = 15; // The flag will spawn at least this amount of nodes away from any map edge
        private const float MAX_FLAG_MAP_EDGE_OFFSET_RELATIVE = 0.15f; // The flag will spawn at maximum this far away from the x-axis map edge, in % of map size

        // Character spawn
        private const int CHARACTER_SPAWN_VARIATION_AROUND_FLAG = 10; // When placed around flag
        private const float MIN_CHARACTER_SPAWN_X_RELATIVE = 0f; // How much backwards characters can spawn when spawned along full map width
        private const float MAX_CHARACTER_SPAWN_X_RELATIVE = 0.4f; // How much forwards characters can spawn when spawned along full map width
        private const int REQUIRED_SWIMMING_LEVEL_ON_WATER = 3; // Characters need this swimming level to spawn on water
        private const int MAX_CHARACTER_SPAWN_ATTEMPTS = 100;
        public const int REQUIRED_SPAWN_ROAMING_AREA = 100; // Characters need this many nodes to move around near them to (re)spawn somewhere

        public const float NEUTRAL_ZONE_SIZE = 0.1f; // size of neutral zone strip in %
        public const float FLAG_ZONE_RADIUS = 7.5f;  // Amount of tiles around flag that can't be entered by own team

        // Plants
        private const float MYSBERRY_BUSH_CHANCE_PER_CHUNK = 0.06f; // About 2 on a standard map

        // Items
        private static readonly Dictionary<ItemFrequency, float> ItemDensities = new Dictionary<ItemFrequency, float>() // per chunk
        {
            { ItemFrequency.None, 0f },
            { ItemFrequency.Low, 0.75f },
            { ItemFrequency.Medium, 1.5f },
            { ItemFrequency.High, 2.5f },
            { ItemFrequency.VeryHigh, 4f },
        };

        /// <summary>
        /// List containing all EntityDefs of the characters that each player gets.
        /// <br/>Must be a getter, because the defs are created again each time the game starts.
        /// </summary>
        private static List<EntityDef> CharacterRoster => new List<EntityDef>()
        {
            EntityDefOf.Human1,
            EntityDefOf.Human2,
            EntityDefOf.Human3,
            EntityDefOf.Human4,
            EntityDefOf.Human5,
            EntityDefOf.Human6,
            EntityDefOf.Dog1,
            EntityDefOf.Dog2,
        };

        private static World World;
        private static MatchSettings Settings;
        private static Actor P1Actor;
        private static Actor P2Actor;
        private static List<Entity> CreatedEntities;

        /// <summary>
        /// Adds all CTF world objects (zones, flags, characters, etc.) to an existing, fully initialized world.
        /// <br/>When all objects are created and the vision of the placed characters is done being recalculated, a callback can be called.
        /// </summary>
        public static void CreateCtfMap(CtfMatch match, World world, WorldGenerator generator, MatchSettings settings, System.Action onDoneCallback)
        {
            if (!world.IsInitialized) throw new System.Exception("World needs to be initialized");

            Match = match;
            World = world;
            Settings = settings;

            CreatedEntities = new List<Entity>();
            P1Actor = world.GetActor(1);
            P2Actor = world.GetActor(2);

            if (generator is WorldGenerator_Forest) AddMysberryBushes(); // First, so that nothing else is where they are
            CreateMapZones();
            CreatePlayerBases();
            CreateMapHalves();
            AddItems();

            // Recalculate vision
            world.UpdateEntityVisionDelayed(CreatedEntities, onDoneCallback);
        }

        /// <summary>
        /// Adds a random amount of bushes somewhere on open ground, but never on paths.
        /// </summary>
        private static void AddMysberryBushes()
        {
            HashSet<BlockmapNode> allowedNodes = World.GetAllGroundNodes().Where(n => n.Room == null && n.SurfaceDef != SurfaceDefOf.DirtPath).ToHashSet<BlockmapNode>();

            foreach (Chunk chunk in World.GetAllChunks())
            {
                if (Random.value >= MYSBERRY_BUSH_CHANCE_PER_CHUNK) continue;

                Vector2Int minCoordinates = chunk.Coordinates * World.ChunkSize;
                EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                {
                    Def = EntityDefOf.MysberryBush,
                    PositionProperties = new EntitySpawnPositionProperties_WithinArea(minCoordinates.x, minCoordinates.x + World.ChunkSize - 1, minCoordinates.y, minCoordinates.y + World.ChunkSize - 1),
                    RandomRotation = true,
                    AllowedNodes = allowedNodes,
                    ForbiddenNodeTags = new List<string>() { NodeTags.NO_SPAWN },
                }, inWorldGen: false, maxAttempts: 50, updateWorld: true);
            }
        }

        /// <summary>
        /// Generates the bases for both players
        /// </summary>
        private static void CreatePlayerBases()
        {
            CreatePlayerSpawn(P1Actor, isPlayer1: true);
            CreatePlayerSpawn(P2Actor, isPlayer1: false);
        }

        private static int GetRandomFlagDistanceFromMapEdge()
        {
            int minValue = MIN_FLAG_MAP_EDGE_OFFSET_ABSOLUTE;
            int maxValue = (int)(World.NumNodesPerSide * MAX_FLAG_MAP_EDGE_OFFSET_RELATIVE);
            maxValue = Mathf.Max(minValue, maxValue);
            Debug.Log($"Flag will spawn between {minValue} and {maxValue} nodes from map edge.");
            return Random.Range(minValue, maxValue + 1);
        }

        /// <summary>
        /// Spawns the flag, flag zone and characters for a player.
        /// </summary>
        private static void CreatePlayerSpawn(Actor player, bool isPlayer1)
        {
            Zone territory = World.GetZone(id: isPlayer1 ? 0 : 2);

            int flagSpawnOffset = GetRandomFlagDistanceFromMapEdge();
            int spawnX = isPlayer1 ? flagSpawnOffset : World.NumNodesPerSide - flagSpawnOffset - 1;

            // Flag
            CtfFlag spawnedFlag = (CtfFlag)EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
            {
                Def = EntityDefOf.Flag,
                Actor = player,
                RandomRotation = true,
                PositionProperties = new EntitySpawnPositionProperties_WithinArea(spawnX, spawnX, MIN_FLAG_MAP_EDGE_OFFSET_ABSOLUTE, World.NumNodesPerSide - MIN_FLAG_MAP_EDGE_OFFSET_ABSOLUTE),
                ForbiddenNodeTags = new List<string>() { NodeTags.NO_SPAWN }
            }, inWorldGen: false, maxAttempts: 50);
            CreatedEntities.Add(spawnedFlag);
            Match.RegisterItem(spawnedFlag);

            // Flag zone
            AddFlagZone(World, spawnedFlag, territory);

            // Characters
            foreach (EntityDef characterDef in CharacterRoster) CreatedEntities.Add(SpawnCharacter(characterDef, player, isPlayer1, spawnedFlag, territory));
        }

        /// <summary>
        /// Spawns a character in the territory of its player. The spawn type of the match decides where exactly.
        /// </summary>
        private static Entity SpawnCharacter(EntityDef characterDef, Actor player, bool isPlayer1, CtfFlag flag, Zone territory)
        {
            // Only good swimmers can start on water
            bool canSpawnOnWater = characterDef.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Swimming] >= REQUIRED_SWIMMING_LEVEL_ON_WATER;
            HashSet<BlockmapNode> allowedNodes = territory.Nodes.Where(n => canSpawnOnWater || n is not WaterNode).ToHashSet();

            foreach (EntitySpawnPositionProperties position in GetCharacterSpawnPositions(isPlayer1, flag, territory))
            {
                Entity spawnedCharacter = EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                {
                    Def = characterDef,
                    Actor = player,
                    PositionProperties = position,
                    Rotation = isPlayer1 ? Direction.E : Direction.W,
                    RequiredRoamingArea = REQUIRED_SPAWN_ROAMING_AREA,
                    AllowedNodes = allowedNodes,
                    ForbiddenNodeTags = new List<string>() { NodeTags.NO_SPAWN }
                }, inWorldGen: false, maxAttempts: MAX_CHARACTER_SPAWN_ATTEMPTS);
                if (spawnedCharacter != null) return spawnedCharacter;
            }

            throw new System.Exception($"Failed to spawn {characterDef.Label} with the spawn type {Settings.SpawnType}.");
        }

        /// <summary>
        /// Returns where characters can spawn with the spawn type of the match. If there is no space, the next position in the list is used.
        /// </summary>
        private static List<EntitySpawnPositionProperties> GetCharacterSpawnPositions(bool isPlayer1, CtfFlag flag, Zone territory)
        {
            List<EntitySpawnPositionProperties> positions = new List<EntitySpawnPositionProperties>();
            int maxY = World.NumNodesPerSide - 1;

            switch (Settings.SpawnType)
            {
                case CharacterSpawnType.AroundFlag:
                    positions.Add(new EntitySpawnPositionProperties_AroundCoordinates(flag.OriginNode.WorldCoordinates, CHARACTER_SPAWN_VARIATION_AROUND_FLAG));
                    break;

                case CharacterSpawnType.OwnTerritory:
                    int minXOffset = (int)(World.NumNodesPerSide * MIN_CHARACTER_SPAWN_X_RELATIVE);
                    int maxXOffset = (int)(World.NumNodesPerSide * MAX_CHARACTER_SPAWN_X_RELATIVE);
                    int minX = isPlayer1 ? minXOffset : World.NumNodesPerSide - maxXOffset - 1;
                    int maxX = isPlayer1 ? maxXOffset : World.NumNodesPerSide - minXOffset - 1;
                    positions.Add(new EntitySpawnPositionProperties_WithinArea(minX, maxX, 0, maxY));
                    break;

                case CharacterSpawnType.BackRow:
                    for (int i = 0; i <= territory.MaxX - territory.MinX; i++)
                    {
                        int x = isPlayer1 ? territory.MinX + i : territory.MaxX - i;
                        positions.Add(new EntitySpawnPositionProperties_WithinArea(x, x, 0, maxY));
                    }
                    break;

                default: throw new System.Exception($"The spawn type {Settings.SpawnType} is not handled.");
            }

            return positions;
        }

        /// <summary>
        /// Creates the zone around a flag that its own team can't enter. It never goes beyond their territory.
        /// </summary>
        public static Zone AddFlagZone(World world, CtfFlag flag, Zone territory)
        {
            HashSet<Vector2Int> flagZoneCoords = territory.WorldCoordinates.Where(c => Vector2Int.Distance(c, flag.OriginNode.WorldCoordinates) <= FLAG_ZONE_RADIUS).ToHashSet();
            return world.AddZone(flagZoneCoords, flag.Actor, providesVision: true, ZoneVisibility.VisibleForOwner, forbidsOwnEntities: true);
        }

        /// <summary>
        /// Creates both player zones and the neutral zone in between.
        /// </summary>
        private static void CreateMapZones()
        {
            int neutralZoneHalfSize = (int)(World.NumNodesPerSide / 2 * NEUTRAL_ZONE_SIZE); // So that both sides are always the same size
            int neutralZoneSize = 2 * neutralZoneHalfSize;
            int playerZoneSize = (World.NumNodesPerSide / 2) - neutralZoneHalfSize;
            HashSet<Vector2Int> ownZoneNodes = new HashSet<Vector2Int>();
            HashSet<Vector2Int> neutralZoneNodes = new HashSet<Vector2Int>();
            HashSet<Vector2Int> opponentZoneNodes = new HashSet<Vector2Int>();
            foreach (BlockmapNode node in World.GetAllGroundNodes())
            {
                if (node.WorldCoordinates.x < playerZoneSize) ownZoneNodes.Add(node.WorldCoordinates);
                else if (node.WorldCoordinates.x < playerZoneSize + neutralZoneSize) neutralZoneNodes.Add(node.WorldCoordinates);
                else opponentZoneNodes.Add(node.WorldCoordinates);
            }
            World.AddZone(ownZoneNodes, P1Actor, providesVision: false, ZoneVisibility.VisibleForEveryone); // id = 0: Blue player territory
            World.AddZone(neutralZoneNodes, World.Gaia, providesVision: false, ZoneVisibility.VisibleForEveryone); // id = 1: Neutral territory
            World.AddZone(opponentZoneNodes, P2Actor, providesVision: false, ZoneVisibility.VisibleForEveryone);// id = 2: Red player territory
        }

        /// <summary>
        /// Creates a zone for the half of each player. The only border inside of the world is the line in the middle, which is only shown if it matters.
        /// </summary>
        private static void CreateMapHalves()
        {
            ZoneVisibility visibility = Match.MultiplayerMode == MultiplayerMode.SemiSimultaneous ? ZoneVisibility.VisibleForEveryone : ZoneVisibility.Invisible;

            HashSet<Vector2Int> allCoordinates = World.GetAllGroundNodes().Select(n => n.WorldCoordinates).ToHashSet();
            HashSet<Vector2Int> p1Half = allCoordinates.Where(c => c.x < World.NumNodesPerSide / 2).ToHashSet();
            HashSet<Vector2Int> p2Half = allCoordinates.Where(c => c.x >= World.NumNodesPerSide / 2).ToHashSet();
            World.AddZone(p1Half, World.Gaia, providesVision: false, visibility); // id = 5: Half of blue player
            World.AddZone(p2Half, World.Gaia, providesVision: false, visibility); // id = 6: Half of red player
        }

        private static void AddItems()
        {
            float chancePerNode = ItemDensities[Settings.ItemFrequency] / 256;

            foreach(BlockmapNode node in World.GetAllNodes())
            {
                if(Random.value < chancePerNode)
                {
                    SpawnRandomItem(node);
                }
            }
        }

        private static void SpawnRandomItem(BlockmapNode node)
        {
            CtfItem item = EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
            {
                Def = ItemDefs.GetRandomItem(),
                PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(node),
                ForbiddenNodeTags = new List<string>() { NodeTags.NO_SPAWN },
            }) as CtfItem;

            if (item != null) Match.RegisterItem(item);
        }
    }

    public enum CharacterSpawnType
    {
        /// <summary>
        /// All the characters of a player spawn somewhere around the flag.
        /// </summary>
        [Description("Around Flag")]
        AroundFlag,

        /// <summary>
        /// All the characters of a player spawn at random positions in their territory.
        /// </summary>
        [Description("Own Territory")]
        OwnTerritory,

        /// <summary>
        /// All the characters of a player spawn at random positions in the backmost row of their territory, where they also respawn after jail.
        /// </summary>
        [Description("Back Row")]
        BackRow
    }
}
