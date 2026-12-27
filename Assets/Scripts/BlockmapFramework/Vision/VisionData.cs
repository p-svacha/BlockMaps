using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Class used to group all information about what an entity sees and explores at once.
    /// </summary>
    public class VisionData
    {
        public Dictionary<BlockmapNode, VisibilityType> NodeVision;
        public Dictionary<Entity, VisibilityType> EntityVision;
        public Dictionary<WallColumn, VisibilityType> WallColumnVision;

        public bool IsEmpty => NodeVision.Count == 0 && EntityVision.Count == 0 && WallColumnVision.Count == 0;

        public VisionData()
        {
            NodeVision = new Dictionary<BlockmapNode, VisibilityType>();
            EntityVision = new Dictionary<Entity, VisibilityType>();
            WallColumnVision = new Dictionary<WallColumn, VisibilityType>();
        }

        public void AddVisionData(VisionData data)
        {
            foreach(var vis in data.NodeVision)
            {
                if (vis.Value == VisibilityType.Visible) AddVisibleNode(vis.Key);
                else if (vis.Value == VisibilityType.FogOfWar) AddExploredNode(vis.Key);
            }
            foreach (var vis in data.EntityVision)
            {
                if (vis.Value == VisibilityType.Visible) AddVisibleEntity(vis.Key);
            }
            foreach (var vis in data.WallColumnVision)
            {
                if (vis.Value == VisibilityType.Visible) AddVisibleWallColumn(vis.Key);
                else if (vis.Value == VisibilityType.FogOfWar) AddExploredWallColumn(vis.Key);
            }
        }

        public void AddVisibleNode(BlockmapNode n)
        {
            NodeVision[n] = VisibilityType.Visible;
        }
        public void AddVisibleEntity(Entity e)
        {
            EntityVision[e] = VisibilityType.Visible;
        }
        public void AddVisibleWallColumn(WallColumn c)
        {
            WallColumnVision[c] = VisibilityType.Visible;
        }

        public void AddExploredNode(BlockmapNode n)
        {
            if (n == null) return;
            if (!NodeVision.ContainsKey(n)) NodeVision[n] = VisibilityType.FogOfWar;
        }
        public void AddExploredWallColumn(WallColumn c)
        {
            if (!WallColumnVision.ContainsKey(c)) WallColumnVision[c] = VisibilityType.FogOfWar;
        }

        public HashSet<BlockmapNode> VisibleNodes => GetVisibleObjects(NodeVision);
        public HashSet<Entity> VisibleEntities => GetVisibleObjects(EntityVision);
        public HashSet<WallColumn> VisibleWallColumns => GetVisibleObjects(WallColumnVision);
        private HashSet<T> GetVisibleObjects<T>(Dictionary<T, VisibilityType> dictionary) => dictionary.Where(x => x.Value == VisibilityType.Visible).Select(x => x.Key).ToHashSet();

        public HashSet<BlockmapNode> ExploredNodes => GetExploredObjects(NodeVision);
        public HashSet<WallColumn> ExploredWallColumns => GetExploredObjects(WallColumnVision);
        private HashSet<T> GetExploredObjects<T>(Dictionary<T, VisibilityType> dictionary) => dictionary.Where(x => x.Value == VisibilityType.FogOfWar).Select(x => x.Key).ToHashSet();

        public override string ToString()
        {
            return $"{NodeVision.Where(x => x.Value == VisibilityType.Visible).Count()} nodes are visible. \n{NodeVision.Where(x => x.Value == VisibilityType.FogOfWar).Count()} nodes are explored.\n{EntityVision.Where(x => x.Value == VisibilityType.Visible).Count()} entities are visible. \n{EntityVision.Where(x => x.Value == VisibilityType.FogOfWar).Count()} entities are explored.\n{WallColumnVision.Where(x => x.Value == VisibilityType.Visible).Count()} wall columns are visible. \n{WallColumnVision.Where(x => x.Value == VisibilityType.FogOfWar).Count()} wall columns are explored.";
        }
    }
}
