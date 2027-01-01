using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Something that is currently attached to an entity. Only a visual effect.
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
    /// Defines something that can be attached to entities, either one model at an attachment point or many models scattered over the surface of the entity (Scatter).
    /// <br/>Each entity decides itself where exactly its attachment points are.
    /// </summary>
    public class AttachmentProperties
    {
        public GameObject Model { get; init; } = null;

        /// <summary>
        /// The attachment point that the model is attached to.
        /// </summary>
        public AttachmentPointType Point { get; init; } = AttachmentPointType.Carry;

        /// <summary>
        /// If set, these models are scattered over the surface of the entity instead of attaching Model at Point.
        /// </summary>
        public ScatterProperties Scatter { get; init; } = null;

        /// <summary>
        /// The index of the material that is colored based on the player color.
        /// <br/> -1 means there is no material.
        /// </summary>
        public int PlayerColorMaterialIndex { get; init; } = -1;
    }

    /// <summary>
    /// Defines many small models that are spread over the whole surface of an entity, like splashes of paint. Works with every entity.
    /// <br/>The models lie in the x/z plane and their upper side (+y) looks away from the surface.
    /// </summary>
    public class ScatterProperties
    {
        /// <summary>
        /// The different models, chosen randomly for each one that is placed.
        /// </summary>
        public List<GameObject> Models { get; init; } = new();
        public int Amount { get; init; } = 10;

        /// <summary>
        /// The smallest and biggest possible scale of a model on an entity with a surface of 1 square meter. Bigger entities get bigger models.
        /// </summary>
        public float MinScale { get; init; } = 1f;
        public float MaxScale { get; init; } = 1f;

        /// <summary>
        /// If true, the back (-z) of the models always points towards the ground, for things that run down. Else they are rotated randomly.
        /// </summary>
        public bool HangsDown { get; init; } = false;
    }
}
