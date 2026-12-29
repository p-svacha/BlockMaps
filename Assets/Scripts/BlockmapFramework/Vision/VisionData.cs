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

        public bool IsEmpty => VisibleNodes.Count == 0 && VisibleEntities.Count == 0 && VisibleWallColumns.Count == 0 && ExploredNodes.Count == 0;

        public void AddVisibleNode(BlockmapNode n)
        {
            VisibleNodes.Add(n);
            ExploredNodes.Remove(n);
        }
        public void AddVisibleEntity(Entity e) => VisibleEntities.Add(e);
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
