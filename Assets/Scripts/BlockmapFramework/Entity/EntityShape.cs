using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Defines exactly which parts of the nodes it stands on an entity blocks for movement. Used for entities that don't simply block everything or nothing.
    /// <br/>Every part of a node is identified by a direction: its center (None), a side or a corner. Blocking the center means that nobody can stand there.
    /// <br/>A blocked side always includes its two corners.
    /// </summary>
    public class EntityShape
    {
        /// <summary>
        /// The parts that are blocked on each node, from the bottom to the top of the entity.
        /// <br/>The key refers to the local coordinate within the entity. Everything is defined for an unmirrored entity with rotation N.
        /// </summary>
        public Dictionary<Vector2Int, List<Direction>> BlockedParts { get; init; } = new();

        /// <summary>
        /// Creates a new EntityShape.
        /// </summary>
        public EntityShape() { }

        /// <summary>
        /// Creates a deep copy of another EntityShape.
        /// </summary>
        public EntityShape(EntityShape orig)
        {
            BlockedParts = orig.BlockedParts.ToDictionary(x => x.Key, x => new List<Direction>(x.Value));
        }

        public bool Blocks(Vector2Int localCoordinates, Direction localPart) => BlockedParts.TryGetValue(localCoordinates, out List<Direction> parts) && parts.Contains(localPart);
    }
}
