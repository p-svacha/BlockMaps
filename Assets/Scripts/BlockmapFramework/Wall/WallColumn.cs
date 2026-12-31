using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A stack of directly adjacent walls above each other on the same side of the same coordinate, that all either block vision or don't.
    /// <br/>The vision system works with wall columns instead of single walls, meaning that as soon as one wall of a column is seen, the whole column is.
    /// <br/>Columns are split at floors, so seeing the walls of one storey doesn't reveal the ones above or below.
    /// <br/>Block walls are never in the same column as other walls.
    /// <br/>Wall columns are derived from the walls and nodes in the world and never change. They get replaced by new ones when something on their coordinate changes (see Chunk.RebuildWallColumns). The vision state itself is stored in the walls.
    /// </summary>
    public class WallColumn
    {
        /// <summary>
        /// All walls in this column, ordered from bottom to top.
        /// </summary>
        public List<Wall> Walls { get; private set; }

        public Chunk Chunk { get; private set; }
        public Vector2Int WorldCoordinates => Walls[0].WorldCoordinates;
        public Direction Side => Walls[0].Side;
        public int MinAltitude => Walls[0].MinAltitude;
        public int MaxAltitude => Walls[Walls.Count - 1].MaxAltitude;
        public bool BlocksVision => Walls[0].BlocksVision;

        /// <summary>
        /// All nodes that get explored when this column is seen. Only used for block walls, for the nodes next to them.
        /// </summary>
        public List<BlockmapNode> ExploredNodes { get; private set; }

        private List<GameObject> VisionColliderObjects = new List<GameObject>();

        #region Init

        public WallColumn(Chunk chunk, List<Wall> walls)
        {
            Chunk = chunk;
            Walls = walls;
            ExploredNodes = walls.SelectMany(x => x.RevealingNodes).Distinct().Where(n => n != walls[0].BlockNode || !HasWallOnTop()).ToList();

            foreach (Wall wall in Walls) wall.SetColumn(this);
            if (Walls[0].IsBlockWall) CreateBlockVisionColliders();
            else CreateVisionCollider();
        }

        /// <summary>
        /// Creates all wall columns for the given walls, which all need to be on the same coordinate.
        /// </summary>
        public static List<WallColumn> CreateColumns(Chunk chunk, List<Wall> walls, List<DynamicNode> nodes)
        {
            List<WallColumn> columns = new List<WallColumn>();

            foreach (IGrouping<(Direction Side, DynamicNode BlockNode), Wall> wallsOnSide in walls.GroupBy(x => (x.Side, x.BlockNode)))
            {
                HashSet<int> floorAltitudes = new HashSet<int>();
                if (wallsOnSide.Key.BlockNode == null) floorAltitudes = nodes.Select(x => x.GetMinAltitude(wallsOnSide.Key.Side)).ToHashSet();

                List<Wall> currentStack = new List<Wall>();
                foreach (Wall wall in wallsOnSide.OrderBy(x => x.MinAltitude))
                {
                    // Check if a new column starts with this wall
                    if (currentStack.Count > 0)
                    {
                        Wall wallBelow = currentStack[currentStack.Count - 1];
                        bool isConnected = wall.MinAltitude == wallBelow.MaxAltitude + 1 && wall.BlocksVision == wallBelow.BlocksVision && !floorAltitudes.Contains(wall.MinAltitude);
                        if (!isConnected)
                        {
                            columns.Add(new WallColumn(chunk, currentStack));
                            currentStack = new List<Wall>();
                        }
                    }

                    currentStack.Add(wall);
                }
                columns.Add(new WallColumn(chunk, currentStack));
            }

            return columns;
        }

        /// <summary>
        /// Returns if another wall stands on top of the block that this block wall belongs to, on the same side, like the wall of a house on its foundation.
        /// </summary>
        private bool HasWallOnTop()
        {
            DynamicNode node = Walls[0].BlockNode;
            return Chunk.World.GetWalls(WorldCoordinates).Any(w => w.Side == Side && w.MinAltitude <= node.GetMaxAltitude(Side) && w.MaxAltitude >= node.GetMinAltitude(Side));
        }

        private void CreateVisionCollider()
        {
            GameObject colliderObject = CreateVisionColliderObject();

            BoxCollider collider = colliderObject.AddComponent<BoxCollider>();
            collider.size = GetVisionColliderSize();
            collider.center = ((Walls[0].GetCenterWorldPosition() + Walls[Walls.Count - 1].GetCenterWorldPosition()) / 2) - Chunk.WorldPosition;
        }

        /// <summary>
        /// Creates the colliders for block walls, which exactly match the visible faces and can only be hit from outside.
        /// </summary>
        private void CreateBlockVisionColliders()
        {
            List<Wall> solidWalls = Walls.Where(x => x.Shape == WallShapeDefOf.Solid).ToList();
            if (solidWalls.Count > 0) CreateBlockVisionCollider(solidWalls[0], solidWalls.Count);

            foreach (Wall slopeWall in Walls.Where(x => x.Shape == WallShapeDefOf.Slope)) CreateBlockVisionCollider(slopeWall, slopeWall.Height);
        }
        private void CreateBlockVisionCollider(Wall bottomWall, int height)
        {
            Vector2Int outwards = HelperFunctions.GetDirectionVectorInt(Side);
            Vector3 position = new Vector3(WorldCoordinates.x + 0.5f + (outwards.x * 0.5f), bottomWall.MinAltitude * World.NodeHeight, WorldCoordinates.y + 0.5f + (outwards.y * 0.5f));

            GameObject colliderObject = CreateVisionColliderObject();
            colliderObject.transform.localPosition = position - Chunk.WorldPosition;
            colliderObject.transform.localRotation = Quaternion.Euler(0f, HelperFunctions.GetDirectionAngle(Side) - 180f, 0f);
            colliderObject.transform.localScale = new Vector3(1f, height * World.NodeHeight, 1f);

            MeshCollider collider = colliderObject.AddComponent<MeshCollider>();
            collider.sharedMesh = BlockWallColliderMeshes.GetMesh(bottomWall);
        }

        private GameObject CreateVisionColliderObject()
        {
            GameObject colliderObject = new GameObject("wallVisionCollider_" + WorldCoordinates + "_" + Side + "_" + MinAltitude);
            colliderObject.layer = Chunk.World.Layer_WallVisionCollider;
            colliderObject.transform.SetParent(Chunk.ChunkObject.transform, worldPositionStays: false);

            WorldObjectCollider evc = colliderObject.AddComponent<WorldObjectCollider>();
            evc.Object = Walls[0];

            VisionColliderObjects.Add(colliderObject);
            return colliderObject;
        }

        private Vector3 GetVisionColliderSize()
        {
            float width = Walls[0].Width;
            float height = Walls.Count * World.NodeHeight;

            if (Side == Direction.E || Side == Direction.W) return new Vector3(width, height, 1f);
            else if (Side == Direction.S || Side == Direction.N) return new Vector3(1f, height, width);
            else return new Vector3(width, height, width);
        }

        #endregion

        #region Actions

        /// <summary>
        /// Gets called when this column is replaced.
        /// </summary>
        public void DestroyVisionColliders()
        {
            foreach (GameObject colliderObject in VisionColliderObjects)
            {
                colliderObject.SetActive(false); // Destroy only takes effect at the end of the frame, but the collider must not be hit anymore from now on
                GameObject.Destroy(colliderObject);
            }
        }

        public void AddVisionBy(Entity e)
        {
            foreach (Wall wall in Walls) wall.AddVisionBy(e);
        }
        public void RemoveVisionBy(Entity e)
        {
            foreach (Wall wall in Walls) wall.RemoveVisionBy(e);
        }

        #endregion

        #region Getters

        /// <summary>
        /// Returns if this column is facing the given position. Always true for everything except block walls, since those can only be seen from outside.
        /// </summary>
        public bool IsFacing(Vector3 worldPosition)
        {
            if (!Walls[0].IsBlockWall) return true;

            Vector2Int outwards = HelperFunctions.GetDirectionVectorInt(Side);
            Vector3 toPosition = worldPosition - Walls[0].GetCenterWorldPosition();
            return (toPosition.x * outwards.x) + (toPosition.z * outwards.y) > 0f;
        }

        #endregion
    }
}
