using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A place on the model of an entity where other models can be attached.
    /// <br/>Position and rotation refer to the origin of the attached model and are relative to the model of the entity, which looks towards -z.
    /// </summary>
    public class AttachmentPoint
    {
        public Vector3 Position { get; init; } = Vector3.zero;
        public Vector3 Rotation { get; init; } = Vector3.zero;
        public Vector3 Scale { get; init; } = Vector3.one;

        /// <summary>
        /// Creates a new attachment point.
        /// </summary>
        public AttachmentPoint() { }

        /// <summary>
        /// Creates a deep copy of an existing attachment point.
        /// </summary>
        public AttachmentPoint(AttachmentPoint orig)
        {
            Position = orig.Position;
            Rotation = orig.Rotation;
            Scale = orig.Scale;
        }
    }

    public enum AttachmentPointType
    {
        /// <summary>
        /// For big things that are carried around, wherever the entity does that (back, mouth, ...).
        /// </summary>
        Carry,

        /// <summary>
        /// For things around the feet, at ground level.
        /// </summary>
        Feet,

        /// <summary>
        /// For things worn on the head. The point is the middle of the head.
        /// </summary>
        Head,

        /// <summary>
        /// For things that grow on the entity, like berries.
        /// </summary>
        Fruit,
    }
}
