using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// One of the states an interactable entity can be in, like an open door.
    /// </summary>
    public class InteractableState
    {
        /// <summary>
        /// What someone does to bring the entity into this state, like "open".
        /// </summary>
        public string InteractionLabel { get; init; } = "";

        /// <summary>
        /// How much the model is turned around its position in this state, in degrees clockwise and relative to the normal rotation of the entity.
        /// <br/>Doesn't affect what the entity blocks, that is only defined by the shape.
        /// </summary>
        public float Rotation { get; init; } = 0f;

        /// <summary>
        /// How far the model is moved from its normal position in this state. Like in the EntityShape, x goes east and z goes north for an unmirrored entity with rotation N.
        /// <br/>Like the rotation this only affects the model. The entity counts as being on all nodes within its dimensions in every state, so they need to include the space for all states.
        /// </summary>
        public Vector3 Offset { get; init; } = Vector3.zero;

        /// <summary>
        /// The shape the entity has in this state, if it is not the one from the EntityDef. Only the blocked parts can be different.
        /// </summary>
        public EntityShape Shape { get; init; } = null;

        /// <summary>
        /// Creates a new InteractableState.
        /// </summary>
        public InteractableState() { }

        /// <summary>
        /// Creates a deep copy of another InteractableState.
        /// </summary>
        public InteractableState(InteractableState orig)
        {
            InteractionLabel = orig.InteractionLabel;
            Rotation = orig.Rotation;
            Offset = orig.Offset;
            Shape = orig.Shape == null ? null : new EntityShape(orig.Shape);
        }
    }
}
