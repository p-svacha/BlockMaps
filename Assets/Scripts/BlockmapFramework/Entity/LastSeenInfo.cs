using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Class to store information about where and in what state an entity has last been seen by an actor.
    /// </summary>
    public class LastSeenInfo
    {
        /// <summary>
        /// Exact world position at which the entity has last been seen.
        /// </summary>
        public Vector3 WorldPosition { get; private set; }
        /// <summary>
        /// Exact world rotation at which the entity has last been seen.
        /// </summary>
        public Quaternion WorldRotation { get; private set; }

        /// <summary>
        /// Direction the entity was facing when it has last been seen.
        /// </summary>
        public Direction Rotation { get; private set; }

        /// <summary>
        /// Origin node at which the entity has last been seen.
        /// </summary>
        public BlockmapNode OriginNode { get; private set; }

        /// <summary>
        /// All nodes that where occupied when the entity has last been seen.
        /// </summary>
        public HashSet<BlockmapNode> OccupiedNodes { get; private set; }

        /// <summary>
        /// All nodes that were part of the entity when it has last been seen. Can also be ones that don't exist anymore.
        /// </summary>
        public List<EntityNode> EntityNodes { get; private set; }

        /// <summary>
        /// Index of the state the entity was in when it has last been seen. Always 0 for entities without states.
        /// </summary>
        public int StateIndex { get; private set; }

        /// <summary>
        /// All models that were attached to the entity when it has last been seen.
        /// </summary>
        public List<Attachment> Attachments { get; private set; }

        /// <summary>
        /// World tick in which the entity has last been seen.
        /// </summary>
        public int Tick { get; private set; }

        /// <summary>
        /// Stores how the given entity is right now.
        /// </summary>
        public LastSeenInfo(Entity entity)
        {
            WorldPosition = entity.WorldPosition;
            WorldRotation = entity.WorldRotation;
            Rotation = entity.Rotation;
            OriginNode = entity.OriginNode;
            OccupiedNodes = new HashSet<BlockmapNode>(entity.OccupiedNodes);
            EntityNodes = new List<EntityNode>(entity.EntityNodes);
            StateIndex = entity.StateIndex;
            Attachments = new List<Attachment>(entity.Attachments);
            Tick = entity.World.CurrentTick;
        }

        /// <summary>
        /// Returns if the given entity is still at the same place and in the same state.
        /// </summary>
        public bool IsUpToDate(Entity entity) => entity.IsInWorld && entity.OriginNode == OriginNode && entity.Rotation == Rotation && entity.StateIndex == StateIndex;

        /// <summary>
        /// Sets when the entity has last been seen, without changing where and in what state.
        /// </summary>
        public void SetTick(int tick)
        {
            Tick = tick;
        }

        /// <summary>
        /// Changes where the entity has last been seen, because the node there doesn't exist anymore.
        /// </summary>
        public void SetNode(MovingEntity entity, BlockmapNode node)
        {
            WorldPosition = entity.GetWorldPosition(node, Rotation, entity.Height, entity.IsMirrored);
            WorldRotation = HelperFunctions.Get2dRotationByDirection(Rotation);
            OriginNode = node;
            OccupiedNodes = new HashSet<BlockmapNode>() { node };
        }
    }
}
