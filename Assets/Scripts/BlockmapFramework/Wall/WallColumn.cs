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

        private GameObject VisionColliderObject;

        #region Init

        public WallColumn(Chunk chunk, List<Wall> walls)
        {
            Chunk = chunk;
            Walls = walls;

            foreach (Wall wall in Walls) wall.SetColumn(this);
            CreateVisionCollider();
        }

        /// <summary>
        /// Creates all wall columns for the given walls, which all need to be on the same coordinate.
        /// </summary>
        public static List<WallColumn> CreateColumns(Chunk chunk, List<Wall> walls, List<DynamicNode> nodes)
        {
            List<WallColumn> columns = new List<WallColumn>();

            foreach (IGrouping<Direction, Wall> wallsOnSide in walls.GroupBy(x => x.Side))
            {
                HashSet<int> floorAltitudes = nodes.Select(x => x.GetMinAltitude(wallsOnSide.Key)).ToHashSet();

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

        private void CreateVisionCollider()
        {
            VisionColliderObject = new GameObject("wallVisionCollider_" + WorldCoordinates + "_" + Side + "_" + MinAltitude);
            VisionColliderObject.isStatic = true;
            VisionColliderObject.layer = Chunk.World.Layer_WallVisionCollider;
            VisionColliderObject.transform.SetParent(Chunk.ChunkObject.transform, worldPositionStays: false);

            BoxCollider collider = VisionColliderObject.AddComponent<BoxCollider>();
            collider.size = GetVisionColliderSize();
            collider.center = ((Walls[0].GetCenterWorldPosition() + Walls[Walls.Count - 1].GetCenterWorldPosition()) / 2) - Chunk.WorldPosition;

            WorldObjectCollider evc = VisionColliderObject.AddComponent<WorldObjectCollider>();
            evc.Object = Walls[0];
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
        public void DestroyVisionCollider()
        {
            VisionColliderObject.SetActive(false); // Destroy only takes effect at the end of the frame, but the collider must not be hit anymore from now on
            GameObject.Destroy(VisionColliderObject);
        }

        public void AddVisionBy(Entity e)
        {
            foreach (Wall wall in Walls) wall.AddVisionBy(e);
        }
        public void RemoveVisionBy(Entity e)
        {
            foreach (Wall wall in Walls) wall.RemoveVisionBy(e);
        }
        public void AddExploredBy(Actor actor)
        {
            foreach (Wall wall in Walls) wall.AddExploredBy(actor);
        }

        #endregion
    }
}
