using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Defines the exact shape of an entity within its dimensions: how high it is on each node and which parts of the nodes it blocks for movement.
    /// <br/>Only needs to define what differs from a simple box. All local coordinates and directions refer to an unmirrored entity with rotation N.
    /// </summary>
    public class EntityShape
    {
        /// <summary>
        /// If the height on some nodes differs from the default height (EntityDef.Dimensions.y), it can be overwritten here.
        /// <br/>If a node within the dimensions shouldn't be affected at all by the entity, overwrite that coordinate with a height of 0.
        /// </summary>
        public Dictionary<Vector2Int, int> OverrideHeights { get; init; } = new();

        /// <summary>
        /// If the entity is not impassable but still blocks some parts of its nodes, they are defined here. They are blocked for the full height of the entity.
        /// <br/>Every part of a node is identified by a direction: its center (None), a side or a corner. Blocking the center means that nobody can stand there. A blocked side always includes its two corners.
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
            OverrideHeights = orig.OverrideHeights.ToDictionary(x => x.Key, x => x.Value);
            BlockedParts = orig.BlockedParts.ToDictionary(x => x.Key, x => new List<Direction>(x.Value));
        }

        public int GetHeight(Vector2Int localCoordinates, int defaultHeight) => OverrideHeights.TryGetValue(localCoordinates, out int height) ? height : defaultHeight;
        public bool Blocks(Vector2Int localCoordinates, Direction localPart) => BlockedParts.TryGetValue(localCoordinates, out List<Direction> parts) && parts.Contains(localPart);

        /// <summary>
        /// Returns if everything that is defined here is within the given dimensions.
        /// </summary>
        public bool FitsInto(Vector3Int dimensions) => OverrideHeights.Keys.Concat(BlockedParts.Keys).All(c => c.x >= 0 && c.y >= 0 && c.x < dimensions.x && c.y < dimensions.z);
    }
}
