using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace BlockmapFramework
{
    public class Chunk
    {

        /// <summary>
        /// The Unity GameObject of this world.
        /// </summary>
        public GameObject ChunkObject;

        public Vector2Int Coordinates { get; private set; } // Acts as the unique primary key for each chunk
        public int Size => World.ChunkSize;
        public World World { get; private set; }

        public List<BlockmapNode>[,] Nodes { get; private set; } // all nodes per local coordinate

        public DynamicNode[,] GroundNodes { get; private set; }

        /// <summary>
        /// All dynamic nodes (ground and above) per local coordinate, ordered from bottom to top. The index of a node within its list is its layer, so layer 0 are always the ground nodes.
        /// </summary>
        public List<DynamicNode>[,] DynamicNodes { get; private set; }
        public WaterNode[,] WaterNodes { get; private set; }

        /// <summary>
        /// All fences present in this chunk, grouped by local coordinates
        /// </summary>
        public Dictionary<Vector2Int, List<Fence>> Fences = new Dictionary<Vector2Int, List<Fence>>();

        /// <summary>
        /// All walls present in this chunk, grouped by local cell coordinates
        /// </summary>
        public Dictionary<Vector3Int, List<Wall>> Walls = new Dictionary<Vector3Int, List<Wall>>();

        /// <summary>
        /// All walls present in this chunk combined into columns, grouped by local coordinates
        /// </summary>
        public Dictionary<Vector2Int, List<WallColumn>> WallColumns = new Dictionary<Vector2Int, List<WallColumn>>();

        /// <summary>
        /// All batch-rendered entities present in this chunk, grouped by local coordinates
        /// </summary>
        public Dictionary<Vector2Int, List<Entity>> BatchEntities = new Dictionary<Vector2Int, List<Entity>>();

        /// <summary>
        /// All entities that currently occupy at least one node on this chunk.
        /// </summary>
        private HashSet<Entity> Entities = new HashSet<Entity>();
        /// <summary>
        /// All zones that include at least one position in this chunk.
        /// </summary>
        private List<Zone> Zones = new List<Zone>();

        // Meshes (many types of things like nodes and fences are combined into one mesh per chunk to increase performance)
        public List<NodeMesh> NodeMeshes; // 1 mesh per layer (see DynamicNodes)
        public NodeMesh GroundMesh => NodeMeshes[0];
        public WaterMesh WaterMesh;
        public Dictionary<int, FenceMesh> FenceMeshes;
        public Dictionary<int, Dictionary<Direction, WallMesh>> WallMeshes; // 8 wall meshes per altitude level (1 per direction)
        public Dictionary<int, BatchEntityMesh> ProceduralEntityMeshes;

        // Performance Profilers
        static readonly ProfilerMarker pm_GenerateNodeMeshes = new ProfilerMarker("GenerateNodeMeshes");
        static readonly ProfilerMarker pm_GenerateWaterMesh = new ProfilerMarker("GenerateWaterMesh");
        static readonly ProfilerMarker pm_GenerateFenceMeshes = new ProfilerMarker("GenerateFenceMeshes");
        static readonly ProfilerMarker pm_GenerateWallMeshes = new ProfilerMarker("GenerateWallMeshes");
        static readonly ProfilerMarker pm_GenerateProcEntityMeshes = new ProfilerMarker("GenerateProcEntityMeshes");

        // GPU instancing
        private ChunkWallInstancedRenderer InstancedWalls;

        public Chunk(World world, Vector2Int coordinates)
        {
            // Init general
            World = world;
            Coordinates = coordinates;

            // Init  nodes
            Nodes = new List<BlockmapNode>[Size, Size];
            DynamicNodes = new List<DynamicNode>[Size, Size];
            GroundNodes = new DynamicNode[Size, Size];
            WaterNodes = new WaterNode[Size, Size];

            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                {
                    Nodes[x, y] = new List<BlockmapNode>();
                    DynamicNodes[x, y] = new List<DynamicNode>();
                }
            }
        }

        public void InitGameObjects()
        {
            ChunkObject = new GameObject("Chunk " + Coordinates.x + "/" + Coordinates.y);
            ChunkObject.transform.SetParent(World.WorldObject.transform);

            NodeMeshes = new List<NodeMesh>();
            AddNodeMesh(); // The ground layer always exists

            GameObject waterMeshObject = new GameObject("WaterMesh");
            WaterMesh = waterMeshObject.AddComponent<WaterMesh>();
            WaterMesh.Init(this);

            FenceMeshes = new Dictionary<int, FenceMesh>();
            WallMeshes = new Dictionary<int, Dictionary<Direction, WallMesh>>();
            ProceduralEntityMeshes = new Dictionary<int, BatchEntityMesh>();

            ChunkWallInstancedRenderer instanced = ChunkObject.AddComponent<ChunkWallInstancedRenderer>();
            instanced.Init(this);
            InstancedWalls = instanced; // keep a ref in Chunk (add a field)
        }

        #region Actions

        public void RegisterNode(BlockmapNode node)
        {
            Nodes[node.LocalCoordinates.x, node.LocalCoordinates.y].Add(node);
            if (node is WaterNode waterNode) WaterNodes[node.LocalCoordinates.x, node.LocalCoordinates.y] = waterNode;
            else if (node is DynamicNode dynamicNode)
            {
                if (dynamicNode.IsGround) GroundNodes[node.LocalCoordinates.x, node.LocalCoordinates.y] = dynamicNode;
                DynamicNodes[node.LocalCoordinates.x, node.LocalCoordinates.y].Add(dynamicNode);
                SortDynamicNodes(node.LocalCoordinates);
            }
        }
        public void DeregisterNode(BlockmapNode node)
        {
            Nodes[node.LocalCoordinates.x, node.LocalCoordinates.y].Remove(node);
            if (node is WaterNode) WaterNodes[node.LocalCoordinates.x, node.LocalCoordinates.y] = null;
            else if (node is DynamicNode dynamicNode)
            {
                if (dynamicNode.IsGround) GroundNodes[node.LocalCoordinates.x, node.LocalCoordinates.y] = null;
                DynamicNodes[node.LocalCoordinates.x, node.LocalCoordinates.y].Remove(dynamicNode);
            }
        }

        /// <summary>
        /// Orders all dynamic nodes on the given coordinate from bottom to top. Needs to be called whenever the shape of one of them changes.
        /// </summary>
        public void SortDynamicNodes(Vector2Int localCoordinates)
        {
            List<DynamicNode> nodes = DynamicNodes[localCoordinates.x, localCoordinates.y];
            if (nodes.Count < 2) return;

            // The altitude sum of a node that is above another one is always higher, even if they share some corners
            DynamicNodes[localCoordinates.x, localCoordinates.y] = nodes.OrderByDescending(x => x.IsGround).ThenBy(x => x.Altitude.Values.Sum()).ToList();
        }

        public void AddEntity(Entity e)
        {
            Entities.Add(e);
        }
        public void RemoveEntity(Entity e)
        {
            Entities.Remove(e);
        }

        public void AddZone(Zone z)
        {
            Zones.Add(z);
        }
        public void RemoveZone(Zone z)
        {
            Zones.Remove(z);
        }

        public void RegisterFence(Fence f)
        {
            if (Fences.ContainsKey(f.LocalCoordinates)) Fences[f.LocalCoordinates].Add(f);
            else Fences.Add(f.LocalCoordinates, new List<Fence>() { f });
        }
        public void DeregisterFence(Fence f)
        {
            Fences[f.LocalCoordinates].Remove(f);
        }
        public void RegisterWall(Wall w)
        {
            Vector3Int localCoords = w.LocalCellCoordinates;
            if (Walls.ContainsKey(localCoords)) Walls[localCoords].Add(w);
            else Walls.Add(localCoords, new List<Wall>() { w });
        }
        public void DeregisterWall(Wall w)
        {
            Walls[w.LocalCellCoordinates].Remove(w);
        }

        /// <summary>
        /// Replaces all block walls and wall columns on the given coordinate according to the walls and nodes that are currently there.
        /// </summary>
        public void RebuildWallColumns(Vector2Int localCoordinates)
        {
            // Remove old columns
            if (WallColumns.TryGetValue(localCoordinates, out List<WallColumn> oldColumns))
            {
                foreach (WallColumn column in oldColumns) column.DestroyVisionColliders();
                WallColumns.Remove(localCoordinates);
            }

            // Get all walls, including the ones around solid blocks
            List<DynamicNode> nodes = DynamicNodes[localCoordinates.x, localCoordinates.y];
            List<Wall> walls = new List<Wall>(World.GetWalls(GetWorldCoordinates(localCoordinates)));
            foreach (DynamicNode node in nodes)
            {
                node.RebuildBlockWalls();
                walls.AddRange(node.BlockWalls);
            }

            // Create new columns
            if (walls.Count == 0) return;
            WallColumns.Add(localCoordinates, WallColumn.CreateColumns(this, walls, nodes));
        }

        public void RegisterBatchEntity(Entity e)
        {
            if (BatchEntities.ContainsKey(e.OriginNode.LocalCoordinates)) BatchEntities[e.OriginNode.LocalCoordinates].Add(e);
            else BatchEntities.Add(e.OriginNode.LocalCoordinates, new List<Entity>() { e });
        }
        public void DeregisterBatchEntity(Entity e)
        {
            BatchEntities[e.OriginNode.LocalCoordinates].Remove(e);
        }

        #endregion

        #region Draw

        /// <summary>
        /// Draws everything in this chunk, either through mesh generation or through GPU instancing.
        /// </summary>
        public void DrawMeshes()
        {
            // Node meshes
            pm_GenerateNodeMeshes.Begin();
            DrawNodeMeshes();
            pm_GenerateNodeMeshes.End();

            // Water mesh
            pm_GenerateWaterMesh.Begin();
            WaterMesh.Draw();
            pm_GenerateWaterMesh.End();

            // Meshes per height level
            pm_GenerateFenceMeshes.Begin();
            foreach (FenceMesh mesh in FenceMeshes.Values) GameObject.Destroy(mesh.gameObject);
            FenceMeshes = FenceMeshGenerator.GenerateMeshes(this);
            pm_GenerateFenceMeshes.End();

            pm_GenerateWallMeshes.Begin();
            /*
            foreach (var altitudeLevel in WallMeshes.Values)
            {
                foreach (WallMesh mesh in altitudeLevel.Values)
                {
                    GameObject.Destroy(mesh.gameObject);
                }
            }
            WallMeshes = WallMeshGenerator.GenerateMeshes(this);
            */
            InstancedWalls?.RebuildBuckets(World.ActiveVisionActor);
            pm_GenerateWallMeshes.End();

            pm_GenerateProcEntityMeshes.Begin();
            foreach (BatchEntityMesh mesh in ProceduralEntityMeshes.Values) GameObject.Destroy(mesh.gameObject);
            ProceduralEntityMeshes = BatchEntityMeshGenerator.GenerateMeshes(this);
            pm_GenerateProcEntityMeshes.End();

            // Chunk position
            ChunkObject.transform.position = new Vector3(Coordinates.x * Size, 0f, Coordinates.y * Size);
        }

        /// <summary>
        /// Draws one mesh per node layer and adds/removes meshes if the amount of layers changed.
        /// </summary>
        private void DrawNodeMeshes()
        {
            // Get amount of layers
            int numLayers = 1;
            foreach (List<DynamicNode> nodes in DynamicNodes) numLayers = Mathf.Max(numLayers, nodes.Count);

            // Adjust amount of meshes
            while (NodeMeshes.Count < numLayers) AddNodeMesh();
            while (NodeMeshes.Count > numLayers)
            {
                GameObject.Destroy(NodeMeshes[NodeMeshes.Count - 1].gameObject);
                NodeMeshes.RemoveAt(NodeMeshes.Count - 1);
            }

            // Draw
            foreach (NodeMesh mesh in NodeMeshes) mesh.Draw();
        }

        private void AddNodeMesh()
        {
            int layer = NodeMeshes.Count;
            GameObject meshObject = new GameObject("NodeMesh_" + layer);
            NodeMesh mesh = meshObject.AddComponent<NodeMesh>();
            mesh.Init(this, layer);
            NodeMeshes.Add(mesh);
        }

        /// <summary>
        /// Shows or hides all nodes, walls, fences and entities according to the vision of the specified actor.
        /// <br/> Also moves or tints entities according to their last known position of the specified actor.
        /// <br/> Does not change the vision values (SeenBy, ExploredBy) of the nodes, only accesses them.
        /// </summary>
        public void SetVisibility(Actor actor)
        {
            // Node visibility
            WaterMesh.SetVisibility(actor);
            foreach (NodeMesh mesh in NodeMeshes) mesh.SetVisibility(actor);
            foreach (FenceMesh mesh in FenceMeshes.Values) mesh.SetVisibility(actor);
            foreach (BatchEntityMesh mesh in ProceduralEntityMeshes.Values) mesh.SetVisibility(actor);
            /*
            foreach (var altitudeLevel in WallMeshes.Values)
                foreach (WallMesh mesh in altitudeLevel.Values)
                    mesh.SetVisibility(actor);
            */
            InstancedWalls?.RebuildBuckets(World.ActiveVisionActor);

            // Entity visibility
            foreach (Entity e in Entities) e.SetVisibility(actor);
        }

        public void ShowGrid(bool show)
        {
            foreach (NodeMesh mesh in NodeMeshes) mesh.ShowGrid(show);
            WaterMesh.ShowGrid(show);
        }
        public void ShowTextures(bool show)
        {
            foreach (NodeMesh mesh in NodeMeshes) mesh.ShowTextures(show);
            foreach (FenceMesh mesh in FenceMeshes.Values) mesh.ShowTextures(show);
            foreach (BatchEntityMesh mesh in ProceduralEntityMeshes.Values) mesh.ShowTextures(show);
            foreach (Entity entity in Entities.Where(x => x.IsStandaloneEntity)) entity.ShowTextures(show);
            WaterMesh.ShowTextures(show);
            InstancedWalls.ShowTextures(show);
            foreach (var altitudeLevel in WallMeshes.Values)
                foreach (WallMesh mesh in altitudeLevel.Values)
                    mesh.ShowTextures(show);
        }
        public void ShowTileBlending(bool show)
        {
            foreach (NodeMesh mesh in NodeMeshes) mesh.ShowTileBlending(show);
        }

        public void DrawZoneBorders(Actor actor)
        {
            // Combine all visible zones on this chunk into 1 combines zone border list that contains a bool[4] (1 for each direction) for each node that state if a border should be drawn there.
            bool[][] combinedBorders = new bool[256][];
            int[] combinedBorderColors = new int[256];

            for (int i = 0; i < 256; i++)
            {
                combinedBorders[i] = new bool[4];
            }

            List<Zone> visibleZones = Zones.Where(x => x.CanBeSeenBy(actor)).ToList();
            foreach (Zone z in visibleZones)
            {
                List<bool[]> nodeBorders = z.GetChunkZoneBorders(this);
                for (int i = 0; i < 256; i++) // for each 2d position on chunk
                {
                    for (int j = 0; j < 4; j++) // for each border direction
                    {
                        if (nodeBorders[i][j] == true)
                        {
                            combinedBorders[i][j] = true;
                            combinedBorderColors[i] = z.Actor.Id;
                        }
                    }
                }

            }

            // Translate the bool[4] list into a float array that the shaders can use
            float[] zoneBorderArray = new float[256];
            for(int i = 0; i < 256; i++)
            {
                int shaderArrayValue = 0;
                if (combinedBorders[i][0]) shaderArrayValue += 1000;
                if (combinedBorders[i][1]) shaderArrayValue += 100;
                if (combinedBorders[i][2]) shaderArrayValue += 10;
                if (combinedBorders[i][3]) shaderArrayValue += 1;
                zoneBorderArray[i] = shaderArrayValue;
            }

            // Translate color array with actor id's into float array that the shaders can use
            float[] zoneBorderColors = combinedBorderColors.Select(x => (float)x).ToArray();

            // Pass array to all meshes
            foreach (NodeMesh mesh in NodeMeshes) mesh.ShowZoneBorders(zoneBorderArray, zoneBorderColors);
            WaterMesh.ShowZoneBorders(zoneBorderArray, zoneBorderColors);
        }

        #endregion

        #region Getters

        public List<BlockmapNode> GetAllNodes()
        {
            List<BlockmapNode> nodes = new List<BlockmapNode>();
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                {
                    List<BlockmapNode> coordinateNodes = GetNodes(x, y);
                    foreach(BlockmapNode node in coordinateNodes)
                    {
                        nodes.Add(node);
                    }
                }
            }
            return nodes;
        }
        public List<BlockmapNode> GetNodes(int altitude)
        {
            List<BlockmapNode> nodes = new List<BlockmapNode>();
            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    foreach (BlockmapNode node in GetNodes(x, y))
                        if (node.BaseAltitude == altitude)
                            nodes.Add(node);
            return nodes;
        }
        public List<BlockmapNode> GetNodes(int x, int y)
        {
            return new List<BlockmapNode>(Nodes[x, y]);
        }
        public List<BlockmapNode> GetNodes(Vector2Int localCoordinates)
        {
            return GetNodes(localCoordinates.x, localCoordinates.y);
        }

        public List<DynamicNode> GetAllGroundNodes()
        {
            List<DynamicNode> nodes = new List<DynamicNode>();
            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    nodes.Add(GroundNodes[x, y]);
            return nodes;
        }
        public DynamicNode GetGroundNode(int x, int y)
        {
            return GroundNodes[x, y];
        }
        public DynamicNode GetGroundNode(Vector2Int localCoordinates)
        {
            return GetGroundNode(localCoordinates.x, localCoordinates.y);
        }

        public List<WaterNode> GetAllWaterNodes()
        {
            List<WaterNode> nodes = new List<WaterNode>();
            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    if(WaterNodes[x,y] != null)
                        nodes.Add(WaterNodes[x, y]);
            return nodes;
        }
        public WaterNode GetWaterNode(int x, int y)
        {
            return WaterNodes[x, y];
        }
        public WaterNode GetWaterNode(Vector2Int localCoordinates)
        {
            return GetWaterNode(localCoordinates.x, localCoordinates.y);
        }

        /// <summary>
        /// Returns the dynamic node on the given coordinate and layer, or null if there is none.
        /// </summary>
        public DynamicNode GetDynamicNode(Vector2Int localCoordinates, int layer)
        {
            List<DynamicNode> nodes = DynamicNodes[localCoordinates.x, localCoordinates.y];
            return layer < nodes.Count ? nodes[layer] : null;
        }

        public List<DynamicNode> GetAllAirNodes()
        {
            List<DynamicNode> nodes = new List<DynamicNode>();
            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                    nodes.AddRange(GetAirNodes(x, y));
            return nodes;
        }
        public List<DynamicNode> GetAirNodes(int x, int y)
        {
            return DynamicNodes[x, y].Where(n => !n.HasBody).ToList();
        }
        public List<DynamicNode> GetAirNodes(Vector2Int localCoordinates)
        {
            return GetAirNodes(localCoordinates.x, localCoordinates.y);
        }

        public Wall GetWall(Vector3Int localCellCoordinates, Direction side)
        {
            if (Walls.TryGetValue(localCellCoordinates, out List<Wall> walls))
                return walls.FirstOrDefault(x => x.Side == side);
            return null;
        }
        public List<Wall> GetWalls(Vector3Int localCellCoordinates)
        {
            if (!Walls.ContainsKey(localCellCoordinates)) return new List<Wall>();
            return Walls[localCellCoordinates];
        }
        public List<Wall> GetWalls(int altitude)
        {
            return Walls.Where(x => x.Key.y == altitude).Select(x => x.Value).SelectMany(x => x).ToList();
        }
        public List<Wall> GetWalls(int altitude, Direction side)
        {
            return Walls.Where(x => x.Key.y == altitude).Select(x => x.Value.Where(w => w.Side == side)).SelectMany(x => x).ToList();
        }

        public List<WallColumn> GetWallColumns(Vector2Int localCoordinates)
        {
            if (WallColumns.TryGetValue(localCoordinates, out List<WallColumn> columns)) return columns;
            return new List<WallColumn>();
        }

        public List<Fence> GetFences(int altitude)
        {
            return Fences.Select(x => x.Value).SelectMany(x => x).Where(x => x.Node.BaseAltitude == altitude).ToList();
        }
        public HashSet<Entity> GetAllEntities() => Entities;
        public List<Entity> GetBatchEntities(int altitude)
        {
            return BatchEntities.Select(x => x.Value).SelectMany(x => x).Where(x => x.OriginNode.BaseAltitude == altitude).ToList();
        }

        public Vector2Int GetLocalCoordinates(Vector2Int worldCoordinates)
        {
            int localX = HelperFunctions.Mod(worldCoordinates.x, Size);
            int localY = HelperFunctions.Mod(worldCoordinates.y, Size);
            return new Vector2Int(localX, localY);
        }
        public Vector2Int GetWorldCoordinates(Vector2Int localCoordinates)
        {
            int worldX = Coordinates.x * Size + localCoordinates.x;
            int worldY = Coordinates.y * Size + localCoordinates.y;
            return new Vector2Int(worldX, worldY);
        }

        public Vector3 WorldPosition => new Vector3(Coordinates.x * Size, 0f, Coordinates.y * Size);

        #endregion

        #region Save / Load
        /*
        public static Chunk Load(World world, ChunkData data)
        {
            GameObject chunkObject = new GameObject("Chunk " + data.ChunkCoordinateX + "/" + data.ChunkCoordinateY);
            chunkObject.transform.SetParent(world.transform);
            Chunk chunk = chunkObject.AddComponent<Chunk>();

            chunk.Init(world, data);
            return chunk;
        }

        public ChunkData Save()
        {
            List<NodeData> nodeData = new List<NodeData>();
            for(int x = 0; x < Nodes.GetLength(0); x++)
            {
                for(int y = 0; y < Nodes.GetLength(1); y++)
                {
                    foreach (BlockmapNode node in Nodes[x, y]) nodeData.Add(node.Save());
                }
            }


            return new ChunkData
            {
                ChunkCoordinateX = Coordinates.x,
                ChunkCoordinateY = Coordinates.y,
                Nodes = nodeData
            };
        }
        */

        #endregion
    }
}
