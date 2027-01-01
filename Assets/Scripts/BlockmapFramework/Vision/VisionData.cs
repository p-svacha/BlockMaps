using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Class used to group all information about what an entity sees and explores at once.
    /// </summary>
    public class VisionData
    {
        public HashSet<BlockmapNode> VisibleNodes { get; private set; } = new();
        public HashSet<Entity> VisibleEntities { get; private set; } = new();
        public HashSet<WallColumn> VisibleWallColumns { get; private set; } = new();

        /// <summary>
        /// Nodes that get explored without being visible.
        /// </summary>
        public HashSet<BlockmapNode> ExploredNodes { get; private set; } = new();

        /// <summary>
        /// Nodes below visible entities that block vision. They count as visible too.
        /// </summary>
        private HashSet<BlockmapNode> NodesBelowEntities = new();

        /// <summary>
        /// If the visible entities are also visible if they are invisible.
        /// </summary>
        public bool SeesInvisible { get; private set; }

        public VisionData(bool seesInvisible = false)
        {
            SeesInvisible = seesInvisible;
        }

        public bool IsEmpty => VisibleNodes.Count == 0 && VisibleEntities.Count == 0 && VisibleWallColumns.Count == 0 && ExploredNodes.Count == 0;

        /// <summary>
        /// Returns if the node is visible with only this vision, either itself or because of something on it. Same rules as BlockmapNode.IsVisibleBy().
        /// </summary>
        public bool IsNodeVisible(BlockmapNode node) => VisibleNodes.Contains(node) || NodesBelowEntities.Contains(node);

        /// <summary>
        /// Returns if the wall is visible with only this vision, either itself or because of a node next to it. Same rules as Wall.IsVisibleBy().
        /// </summary>
        public bool IsWallVisible(Wall wall)
        {
            if (VisibleWallColumns.Contains(wall.Column)) return true;
            foreach (BlockmapNode n in wall.RevealingNodes) if (IsNodeVisible(n)) return true;
            return false;
        }

        /// <summary>
        /// Returns all chunks that contain something visible.
        /// </summary>
        public HashSet<Chunk> GetVisibleChunks()
        {
            HashSet<Chunk> chunks = new HashSet<Chunk>();
            foreach (BlockmapNode n in VisibleNodes) chunks.Add(n.Chunk);
            foreach (BlockmapNode n in NodesBelowEntities) chunks.Add(n.Chunk);
            foreach (Entity e in VisibleEntities) if (e.IsInWorld) chunks.Add(e.Chunk);
            foreach (WallColumn c in VisibleWallColumns) chunks.Add(c.Chunk);
            return chunks;
        }

        public void AddVisibleNode(BlockmapNode n)
        {
            VisibleNodes.Add(n);
            ExploredNodes.Remove(n);
        }
        /// <param name="occupiedNodes">The nodes where the entity is seen.</param>
        public void AddVisibleEntity(Entity e, HashSet<BlockmapNode> occupiedNodes)
        {
            VisibleEntities.Add(e);
            if (e.BlocksVision()) NodesBelowEntities.UnionWith(occupiedNodes);
        }
        public void AddVisibleWallColumn(WallColumn c) => VisibleWallColumns.Add(c);

        public void AddExploredNode(BlockmapNode n)
        {
            if (n == null) return;
            if (!VisibleNodes.Contains(n)) ExploredNodes.Add(n);
        }

        public override string ToString()
        {
            return $"{VisibleNodes.Count} nodes are visible.\n{ExploredNodes.Count} nodes are explored.\n{VisibleEntities.Count} entities are visible.\n{VisibleWallColumns.Count} wall columns are visible.";
        }
    }
}
