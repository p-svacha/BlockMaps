using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A transition to walk to an adjacent node through a closed door. The entity opens the door first and then walks through.
    /// <br/>For open doors, there is a normal AdjacentWalkTransition instead.
    /// </summary>
    public class DoorTransition : AdjacentWalkTransition
    {
        private Door Door;

        public DoorTransition(BlockmapNode from, BlockmapNode to, Direction dir, int maxHeight, Door door) : base(from, to, dir, maxHeight)
        {
            Door = door;
        }

        public override float GetMovementCost(MovingEntity entity)
        {
            float value = base.GetMovementCost(entity);
            if (entity != null && !Door.IsOpen) value += entity.DoorOpeningCost;
            return value;
        }

        protected override bool CanPassSides(MovingEntity entity) => Door.IsOpen ? base.CanPassSides(entity) : entity.CanOpenDoors;

        /// <summary>
        /// Nobody can see what is behind a closed door, but everyone who knows the door knows that it leads somewhere.
        /// </summary>
        public override bool IsExploredBy(Actor actor) => base.IsExploredBy(actor) || Door.IsExploredBy(actor);

        public override bool BlocksNext(Transition next)
        {
            if (Door.IsOpen || next.From != Door.OriginNode) return false;
            return next.Direction == Door.OpenBlockingDirection || HelperFunctions.GetAffectedCorners(Door.OpenBlockingDirection).Contains(next.Direction);
        }

        public override void EntityMovementTick(MovingEntity entity, out bool finishedTransition, out BlockmapNode originNode)
        {
            // Open the door and wait for it. Also if someone closes it again before we are through
            if (entity.OriginNode == From && Door.IsInWorld && (!Door.IsOpen || Door.IsRotating))
            {
                Door.Open();
                finishedTransition = false;
                originNode = From;
                return;
            }

            base.EntityMovementTick(entity, out finishedTransition, out originNode);
        }
    }
}
