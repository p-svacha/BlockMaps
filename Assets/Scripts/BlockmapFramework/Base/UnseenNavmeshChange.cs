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
        /// The entity or wall that caused the change, or null if it was the terrain. Can also be one that doesn't exist anymore.
        /// </summary>
        public IVisionTarget Cause { get; private set; }

        /// <summary>
        /// The nodes where something has changed.
        /// </summary>
        private HashSet<BlockmapNode> ChangedNodes;

        /// <summary>
        /// All nodes whose transitions can be different because of it.
        /// </summary>
        public HashSet<BlockmapNode> AffectedNodes { get; private set; }

        public UnseenNavmeshChange(HashSet<BlockmapNode> changedNodes, IVisionTarget cause, HashSet<BlockmapNode> affectedNodes)
        {
            ChangedNodes = changedNodes;
            Cause = cause;
            AffectedNodes = affectedNodes;
        }

        /// <summary>
        /// Returns if the given actor knows about the change by now. That's at the same time as they know about what caused it.
        /// </summary>
        public bool IsNoticedBy(Actor actor)
        {
            if (Cause == null) return ChangedNodes.Any(n => n.IsVisibleBy(actor));
            if (Cause.IsRemoved) return !Cause.IsExploredBy(actor);
            return Cause.IsVisibleBy(actor);
        }
    }
}
