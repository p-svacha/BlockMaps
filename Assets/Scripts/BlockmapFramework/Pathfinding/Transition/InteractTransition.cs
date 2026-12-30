using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A transition to walk to an adjacent node when an interactable entity (like a closed door) is in the way. The moving entity changes its state first and then walks through.
    /// <br/>As soon as the way is free, there is a normal AdjacentWalkTransition instead.
    /// </summary>
    public class InteractTransition : AdjacentWalkTransition
    {
        private Comp_Interactable Interactable;

        /// <summary>
        /// The state that the interactable needs to be in to get through.
        /// </summary>
        private int NeededState;

        private bool IsBlocked => Interactable.Entity.IsInWorld && Interactable.States.BlocksWay(From, To, Direction, Interactable.Entity.StateIndex);

        public InteractTransition(BlockmapNode from, BlockmapNode to, Direction dir, int maxHeight, Comp_Interactable interactable, int neededState) : base(from, to, dir, maxHeight)
        {
            Interactable = interactable;
            NeededState = neededState;
        }

        public override float GetMovementCost(MovingEntity entity)
        {
            float value = base.GetMovementCost(entity);
            if (IsBlocked) value += Interactable.GetCost(entity);
            return value;
        }

        protected override bool CanPassSides(MovingEntity entity) => IsBlocked ? Interactable.CanBeUsedBy(entity) : base.CanPassSides(entity);

        /// <summary>
        /// Nobody can see what is behind a closed door, but everyone who knows the door knows that it leads somewhere.
        /// </summary>
        public override bool IsExploredBy(Actor actor) => base.IsExploredBy(actor) || Interactable.Entity.IsExploredBy(actor);

        public override bool BlocksNext(Transition next) => IsBlocked && Interactable.States.BlocksWay(next.From, next.To, next.Direction, NeededState);

        public override void EntityMovementTick(MovingEntity entity, out bool finishedTransition, out BlockmapNode originNode)
        {
            // Change the state and wait for it. Also if someone changes it again before we are through
            if (entity.OriginNode == From && Interactable.Entity.IsInWorld && (IsBlocked || Interactable.States.IsChanging))
            {
                Interactable.States.ChangeState(NeededState);
                finishedTransition = false;
                originNode = From;
                return;
            }

            base.EntityMovementTick(entity, out finishedTransition, out originNode);
        }
    }
}
