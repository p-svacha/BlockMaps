using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A transition represents the path from one BlockmapNode to another.
    /// <br/> Transitions are 'temporary' as in they are recreated when the navmesh is recalculated.
    /// </summary>
    public abstract class Transition
    {
        /// <summary>
        /// If the distance to a target is lower than this value, it is considered as reached.
        /// </summary>
        protected const float REACH_EPSILON = 0.02f;

        protected World World => From.World;
        public BlockmapNode From { get; private set; }
        public BlockmapNode To { get; private set; }
        public Direction Direction { get; private set; }
        public Direction OppositeDirection { get; private set; }

        /// <summary>
        /// The maximum headspace a moving entity is allowed to need to use this transition.
        /// </summary>
        protected int MaxHeight { get; private set; }

        /// <summary>
        /// The maximum headspace a moving entity is allowed to need to stand on the target node.
        /// </summary>
        private int MaxHeightOnTarget;

        public Transition(BlockmapNode from, BlockmapNode to, Direction dir, int maxHeight)
        {
            From = from;
            To = to;
            Direction = dir;
            OppositeDirection = HelperFunctions.GetOppositeDirection(Direction);
            MaxHeight = maxHeight;
            MaxHeightOnTarget = to.MaxPassableHeight[Direction.None];
        }

        /// <summary>
        /// Returns if the given entity is capable and allowed to use this transition.
        /// <br/>Only checks the entity. What is in the way was already checked when the transition got created, and can be different by now if an actor remembers an old one.
        /// </summary>
        public virtual bool CanPass(MovingEntity entity)
        {
            if (!entity.CanMove) return false;
            if (Mathf.Max(entity.GetRequiredHeadspace(From), entity.GetRequiredHeadspace(To)) > MaxHeight) return false;
            if (entity.GetRequiredHeadspace(To) > MaxHeightOnTarget) return false;
            if (!To.CanEntityStandHere(entity)) return false;
            if (To.IsForbiddenFor(entity)) return false;
            if (To.IsForbiddenFor(entity.Actor) && !From.IsForbiddenFor(entity.Actor)) return false; // Entities inside of a forbidden zone can't leave and enter it again

            return true;
        }

        /// <summary>
        /// Returns if the given actor knows that this transition exists.
        /// </summary>
        public virtual bool IsExploredBy(Actor actor) => To.IsExploredBy(actor);

        /// <summary>
        /// Returns if using this transition changes the world so that the given one is not possible right afterwards.
        /// </summary>
        public virtual bool BlocksNext(Transition next) => false;

        /// <summary>
        /// Returns the amount of energy is required for the given entity to use this transition.
        /// <br/>Walking to one adjacent tile has a cost of about 1 - 4 depending on surface. (1.1 for tarmac, 2 for grass, 3.3 for sand).
        /// </summary>
        /// <param name="knownBy">The cost is only based on what this actor knows. If null, it's what it really costs.</param>
        public abstract float GetMovementCost(MovingEntity entity, Actor knownBy = null);

        /// <summary>
        /// Gets executed when the given entity starts using this transition.
        /// </summary>
        public abstract void OnTransitionStart(MovingEntity entity);
        /// <summary>
        /// Updates the position of an entity using this transition in 1 tick.
        /// <br/> Returns if the entity has finished this transition as an out param.
        /// <br/> Returns the node that the entity is currently on (its origin node) as an out param.
        /// </summary>
        public abstract void EntityMovementTick(MovingEntity entity, out bool finishedTransition, out BlockmapNode currentNode);

        /// <summary>
        /// Returns a list of points that approximately show the path within this transition.
        /// <br/> Used for navmesh preview.
        /// </summary>
        public abstract List<Vector3> GetPreviewPath();
    }
}
