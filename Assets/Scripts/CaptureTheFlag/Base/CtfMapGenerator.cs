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
        private const int REQUIRED_SPAWN_ROAMING_AREA = 100; // Spawned characters need this many nodes to move around near them to be a valid spawn

        public const float NEUTRAL_ZONE_SIZE = 0.1f; // size of neutral zone strip in %
        public const int JAIL_ZONE_RADIUS = 3;
        public const int JAIL_ZONE_MIN_FLAG_DISTANCE = 9; // minimum distance from jail zone center to flag
        public const int JAIL_ZONE_MAX_FLAG_DISTANCE = 11; // maximum distance from jail zone center to flag
        public const float FLAG_ZONE_RADIUS = 7.5f;  // Amount of tiles around flag that can't be entered by own team

        // Items
        private const float MIN_ITEM_DENSITY = 1.4f; // per chunk
        private const float MAX_ITEM_DENSITY = 1.6f; // per chunk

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
        private static CharacterSpawnType SpawnType;
        private static Actor P1Actor;
        private static Actor P2Actor;
        private static List<Entity> CreatedEntities;

        /// <summary>
        /// Adds all CTF world objects (zones, flags, characters, etc.) to an existing, fully initialized world.
        /// <br/>When all objects are created and the vision of the placed characters is done being recalculated, a callback can be called.
        /// </summary>
        public static void CreateCtfMap(CtfMatch match, World world, CharacterSpawnType spawnType, System.Action onDoneCallback)
        {
            if (!world.IsInitialized) throw new System.Exception("World needs to be initialized");

            Match = match;
            World = world;
            SpawnType = spawnType;

            CreatedEntities = new List<Entity>();
            P1Actor = world.GetActor(1);
            P2Actor = world.GetActor(2);

            CreateMapZones();
            CreatePlayerBases();
            CreateMapHalves();
            AddItems();

            // Recalculate vision
            world.UpdateEntityVisionDelayed(CreatedEntities, onDoneCallback);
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
        /// Spawns the flag, characters and jail zone for a player.
        /// </summary>
        private static void CreatePlayerSpawn(Actor player, bool isPlayer1)
        {
            List<string> forbiddenTags = new List<string>() { NodeTags.NO_SPAWN };

            int flagSpawnOffset = GetRandomFlagDistanceFromMapEdge();
            int spawnX = isPlayer1 ? flagSpawnOffset : World.NumNodesPerSide - flagSpawnOffset - 1;

            Direction faceDirection = isPlayer1 ? Direction.E : Direction.W;

            // Flag
            Entity spawnedFlag = EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
            {
                Def = EntityDefOf.Flag,
                Actor = player,
                RandomRotation = true,
                PositionProperties = new EntitySpawnPositionProperties_WithinArea(spawnX, spawnX, MIN_FLAG_MAP_EDGE_OFFSET_ABSOLUTE, World.NumNodesPerSide - MIN_FLAG_MAP_EDGE_OFFSET_ABSOLUTE),
                ForbiddenNodeTags = forbiddenTags
            }, inWorldGen: false, maxAttempts: 50);
            CreatedEntities.Add(spawnedFlag);
            
            // Jail zone
            HashSet<Vector2Int> jailZoneCoords = new HashSet<Vector2Int>();
            int flagDistanceX, flagDistanceY;
            int numAttempts = 0;
            do
            {
                flagDistanceX = Random.Range(JAIL_ZONE_MIN_FLAG_DISTANCE, JAIL_ZONE_MAX_FLAG_DISTANCE + 1);
                flagDistanceY = Random.Range(JAIL_ZONE_MIN_FLAG_DISTANCE, JAIL_ZONE_MAX_FLAG_DISTANCE + 1);
                if (Random.value < 0.5f) flagDistanceX *= -1;
                if (Random.value < 0.5f) flagDistanceY *= -1;
            }
            while (numAttempts++ < 10 && (spawnedFlag.OriginNode.WorldCoordinates.x + flagDistanceX < World.MinX + JAIL_ZONE_RADIUS ||
                spawnedFlag.OriginNode.WorldCoordinates.x + flagDistanceX > World.MaxX - JAIL_ZONE_RADIUS - 1 ||
                spawnedFlag.OriginNode.WorldCoordinates.y + flagDistanceY < World.MinY + JAIL_ZONE_RADIUS ||
                spawnedFlag.OriginNode.WorldCoordinates.y + flagDistanceY > World.MaxY - JAIL_ZONE_RADIUS - 1));

            Vector2Int jailZoneCenter = spawnedFlag.OriginNode.WorldCoordinates + new Vector2Int(flagDistanceX, flagDistanceY);
            for (int x = -(JAIL_ZONE_RADIUS - 1); x < JAIL_ZONE_RADIUS; x++)
            {
                for (int y = -(JAIL_ZONE_RADIUS - 1); y < JAIL_ZONE_RADIUS; y++)
                {
                    jailZoneCoords.Add(jailZoneCenter + new Vector2Int(x, y));
                }
            }
            World.AddZone(jailZoneCoords, player, providesVision: false, ZoneVisibility.VisibleForOwner);

            // Flag zone
            HashSet<Vector2Int> flagZoneCoords = new HashSet<Vector2Int>();
            for(int x = -(int)(FLAG_ZONE_RADIUS + 1); x <= FLAG_ZONE_RADIUS + 1; x++)
            {
                for (int y = -(int)(FLAG_ZONE_RADIUS + 1); y <= FLAG_ZONE_RADIUS + 1; y++)
                {
                    Vector2Int offsetCoords = new Vector2Int(x, y);
                    float distance = offsetCoords.magnitude;
                    if(distance <= FLAG_ZONE_RADIUS)
                    {
                        flagZoneCoords.Add(spawnedFlag.OriginNode.WorldCoordinates + offsetCoords);
                    }
                }
            }
            World.AddZone(flagZoneCoords, player, providesVision: true, ZoneVisibility.VisibleForOwner, forbidsOwnEntities: true);

            // Character roster
            foreach(EntityDef characterDef in CharacterRoster)
            {
                if (SpawnType == CharacterSpawnType.AroundFlag)
                {
                    Entity spawnedCharacter = EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                    {
                        Def = characterDef,
                        Actor = player,
                        PositionProperties = new EntitySpawnPositionProperties_AroundCoordinates(spawnedFlag.OriginNode.WorldCoordinates, CHARACTER_SPAWN_VARIATION_AROUND_FLAG),
                        Rotation = faceDirection,
                        RequiredRoamingArea = REQUIRED_SPAWN_ROAMING_AREA,
                        ForbiddenNodeTags = forbiddenTags

                    }, inWorldGen: false, maxAttempts: 50);
                    if (spawnedCharacter == null) throw new System.Exception($"Failed to spawn character");
                    CreatedEntities.Add(spawnedCharacter);
                }
                else if (SpawnType == CharacterSpawnType.OwnTerritory)
                {
                    int minXOffset = (int)(World.NumNodesPerSide * MIN_CHARACTER_SPAWN_X_RELATIVE);
                    int maxXOffset = (int)(World.NumNodesPerSide * MAX_CHARACTER_SPAWN_X_RELATIVE);
                    int minX = isPlayer1 ? minXOffset : World.NumNodesPerSide - maxXOffset - 1;
                    int maxX = isPlayer1 ? maxXOffset : World.NumNodesPerSide - minXOffset - 1;
                    int minY = 0;
                    int maxY = World.NumNodesPerSide - 1;

                    Entity spawnedCharacter = EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
                    {
                        Def = characterDef,
                        Actor = player,
                        PositionProperties = new EntitySpawnPositionProperties_WithinArea(minX, maxX, minY, maxY),
                        Rotation = faceDirection,
                        RequiredRoamingArea = REQUIRED_SPAWN_ROAMING_AREA,
                        ForbiddenNodeTags = forbiddenTags

                    }, inWorldGen: false, maxAttempts: 50);

                    if (spawnedCharacter == null) throw new System.Exception($"Failed to spawn character");
                    CreatedEntities.Add(spawnedCharacter);
                }
            }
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
            World.AddZone(p1Half, World.Gaia, providesVision: false, visibility); // id = 7: Half of blue player
            World.AddZone(p2Half, World.Gaia, providesVision: false, visibility); // id = 8: Half of red player
        }

        private static void AddItems()
        {
            float itemDensity = Random.Range(MIN_ITEM_DENSITY, MAX_ITEM_DENSITY);
            Debug.Log($"itemDensity = {itemDensity}");

            float chancePerNode = itemDensity / 256;

            foreach(BlockmapNode node in World.GetAllNodes())
            {
                if(Random.value < chancePerNode)
                {
                    if (node.IsImpassable()) continue;
                    if (node.Entities.Any(e => e is CtfCharacter)) continue;
                    if (node.Entities.Any(e => e.Def == EntityDefOf.Flag)) continue;

                    SpawnRandomItem(node);
                }
            }
        }

        private static void SpawnRandomItem(BlockmapNode node)
        {
            // Choose a rarity first, so that the amount of items per rarity doesn't matter
            Dictionary<ItemRarityDef, List<EntityDef>> itemsByRarity = DefDatabase<EntityDef>.AllDefs
                .Where(d => d.HasCompProperties<CompProperties_CtfItem>())
                .GroupBy(d => d.GetCompProperties<CompProperties_CtfItem>().Rarity)
                .ToDictionary(g => g.Key, g => g.ToList());
            ItemRarityDef rarity = itemsByRarity.Keys.ToDictionary(r => r, r => r.Commonness).GetWeightedRandomElement();
            EntityDef itemDef = itemsByRarity[rarity].RandomElement();

            CtfItem item = EntitySpawner.TrySpawnEntity(new EntitySpawnProperties(World)
            {
                Def = itemDef,
                PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(node),
            }) as CtfItem;

            if (item != null) Match.RegisterItem(item);
        }
    }

    public enum CharacterSpawnType
    {
        /// <summary>
        /// All the characters of a player spawn somewhere around the flag.
        /// </summary>
        [Description("Around flag")]
        AroundFlag,

        /// <summary>
        /// All the characters of a player spawn at random positions in their territory.
        /// </summary>
        [Description("Own territory")]
        OwnTerritory
    }
}
