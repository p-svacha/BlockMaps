using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// One step of a path that an entity is going to walk: the next node and what it should cost to get there. How exactly the entity gets there is decided when it starts the step.
    /// </summary>
    public class PathStep
    {
        public BlockmapNode Node { get; private set; }

        /// <summary>
        /// The cost according to what was known when the path was planned.
        /// </summary>
        public float Cost { get; private set; }

        public PathStep(BlockmapNode node, float cost)
        {
            Node = node;
            Cost = cost;
        }
    }
}
