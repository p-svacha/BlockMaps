using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A change of the navmesh that an actor hasn't noticed yet.
    /// </summary>
    public class UnseenNavmeshChange
    {
        /// <summary>
        /// The entity that caused the change, or null if it was something else. Can also be one that doesn't exist anymore.
        /// </summary>
        public Entity Entity { get; private set; }

        /// <summary>
        /// The nodes where something has changed.
        /// </summary>
        private HashSet<BlockmapNode> ChangedNodes;

        /// <summary>
        /// All nodes whose transitions can be different because of it.
        /// </summary>
        public HashSet<BlockmapNode> AffectedNodes { get; private set; }

        public UnseenNavmeshChange(HashSet<BlockmapNode> changedNodes, Entity entity, HashSet<BlockmapNode> affectedNodes)
        {
            ChangedNodes = changedNodes;
            Entity = entity;
            AffectedNodes = affectedNodes;
        }

        /// <summary>
        /// Returns if the given actor knows about the change by now. For entities, that's at the same time as they know about the entity itself.
        /// </summary>
        public bool IsNoticedBy(Actor actor)
        {
            if (Entity == null) return ChangedNodes.Any(n => n.IsVisibleBy(actor));
            if (Entity.IsRemoved) return !actor.Memory.Remembers(Entity);
            return Entity.IsVisibleBy(actor);
        }
    }
}
