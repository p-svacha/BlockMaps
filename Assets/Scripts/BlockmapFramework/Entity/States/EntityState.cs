using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// One of the states an entity can be in, like an open door.
    /// </summary>
    public class EntityState
    {
        /// <summary>
        /// The name of the state, like "open".
        /// </summary>
        public string Label { get; init; } = "";

        /// <summary>
        /// How much the model is turned around its position in this state, in degrees and relative to the normal rotation of the entity. The axes are the same as for the offset, so y turns it clockwise and x and z tip it over.
        /// <br/>Doesn't affect what the entity blocks, that is only defined by the shape.
        /// </summary>
        public Vector3 Rotation { get; init; } = Vector3.zero;

        /// <summary>
        /// How far the model is moved from its normal position in this state. Like in the EntityShape, x goes east and z goes north for an unmirrored entity with rotation N.
        /// <br/>Like the rotation this only affects the model. The entity counts as being on all nodes within its dimensions in every state, so they need to include the space for all states.
        /// </summary>
        public Vector3 Offset { get; init; } = Vector3.zero;

        /// <summary>
        /// How the altitude of the model is chosen in this state, if it is not the PositionType from the EntityRenderProperties. The offset is added to it.
        /// </summary>
        public PositionType? PositionType { get; init; } = null;

        /// <summary>
        /// The shape the entity has in this state, if it is not the one from the EntityDef. Only the blocked parts can be different.
        /// </summary>
        public EntityShape Shape { get; init; } = null;

        /// <summary>
        /// Creates a new EntityState.
        /// </summary>
        public EntityState() { }

        /// <summary>
        /// Creates a deep copy of another EntityState.
        /// </summary>
        public EntityState(EntityState orig)
        {
            Label = orig.Label;
            Rotation = orig.Rotation;
            Offset = orig.Offset;
            PositionType = orig.PositionType;
            Shape = orig.Shape == null ? null : new EntityShape(orig.Shape);
        }
    }
}
