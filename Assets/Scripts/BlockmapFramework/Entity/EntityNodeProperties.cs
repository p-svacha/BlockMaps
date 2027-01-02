using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Describes a node that belongs to an entity. Either relative to an unmirrored entity with rotation N (within an EntityShape) or where it is in the world.
    /// </summary>
    public class EntityNodeProperties
    {
        public Vector2Int Coordinates { get; private set; }

        /// <summary>
        /// Altitude of the 4 corners.
        /// </summary>
        public Dictionary<Direction, int> Altitude { get; private set; }

        public SurfaceDef SurfaceDef { get; private set; }

        public EntityNodeProperties(Vector2Int coordinates, Dictionary<Direction, int> altitude, SurfaceDef surfaceDef)
        {
            Coordinates = coordinates;
            Altitude = altitude;
            SurfaceDef = surfaceDef;
        }

        /// <summary>
        /// Creates a deep copy of other EntityNodeProperties.
        /// </summary>
        public EntityNodeProperties(EntityNodeProperties orig)
        {
            Coordinates = orig.Coordinates;
            Altitude = orig.Altitude.ToDictionary(x => x.Key, x => x.Value);
            SurfaceDef = orig.SurfaceDef;
        }
    }
}
