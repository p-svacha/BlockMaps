using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A model that is currently attached to an entity. Only a visual effect.
    /// </summary>
    public class Attachment
    {
        public AttachmentProperties Properties { get; private set; }

        /// <summary>
        /// The actor whose color the attached model has. Can be a different one than the actor of the entity it is attached to.
        /// </summary>
        public Actor Actor { get; private set; }

        public Attachment(AttachmentProperties properties, Actor actor)
        {
            Properties = properties;
            Actor = actor;
        }
    }

    /// <summary>
    /// Defines a model that can be attached to entities. Each entity decides itself where exactly its attachment points are.
    /// </summary>
    public class AttachmentProperties
    {
        public GameObject Model { get; init; } = null;

        /// <summary>
        /// The attachment point that the model is attached to.
        /// </summary>
        public AttachmentPointType Point { get; init; } = AttachmentPointType.Carry;

        /// <summary>
        /// The index of the material that is colored based on the player color.
        /// <br/> -1 means there is no material.
        /// </summary>
        public int PlayerColorMaterialIndex { get; init; } = -1;
    }
}
