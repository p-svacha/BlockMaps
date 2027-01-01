using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A transition type used for hopping up and/or down to a straight-adjacent node.
    /// </summary>
    public class HopTransition : Transition
    {
        // Limits
        public const int MaxHopUpDistance = 6;
        public const int MaxHopDownDistance = 10;

        // Cost
        public const float BASE_COST = 1f; // Not affected by the entity
        private const float CostPerHopUpAltitude = 2f;
        private const float CostPerHopDownAltitude = 0.2f;

        // Hop path
        private List<Vector3> HopArc;
        private const float HopSpeedModifier = 3f; // Hopping speed along the arc, relative to the movement speed of the entity

        /// <summary>
        /// The required distance an entity must be able to hop up to use this transition.
        /// </summary>
        public int HopUpDistance { get; private set; }

        /// <summary>
        /// The required distance an entity must be able to hop down to use this transition.
        /// </summary>
        public int HopDownDistance { get; private set; }

        public HopTransition(BlockmapNode from, BlockmapNode to, Direction dir, int maxHeight, int hopUpDistance, int hopDownDistance) : base(from, to, dir, maxHeight)
        {
            HopUpDistance = hopUpDistance;
            HopDownDistance = hopDownDistance;

            float arcHeight = (Mathf.Max(hopUpDistance, hopDownDistance) * World.NodeHeight);
            HopArc = HelperFunctions.CreateArc(from.MeshCenterWorldPosition, to.MeshCenterWorldPosition, arcHeight, segments: 12);
        }

        public override bool CanPass(MovingEntity entity)
        {
            if (entity.MaxHopUpDistance < HopUpDistance) return false;
            if (entity.MaxHopDownDistance < HopDownDistance) return false;

            return base.CanPass(entity);
        }

        public override float GetMovementCost(MovingEntity entity, Actor knownBy = null)
        {
            float value = BASE_COST;
            float costFromDistance = (HopUpDistance * CostPerHopUpAltitude) + (HopDownDistance * CostPerHopDownAltitude);
            if (entity != null) costFromDistance *= (1f / entity.HoppingAptitude);
            value += costFromDistance;
            return value;
        }

        public override List<Vector3> GetPreviewPath()
        {
            return HopArc;
        }

        public override void OnTransitionStart(MovingEntity entity)
        {
            Comp_Movement moveComp = entity.GetComponent<Comp_Movement>();

            entity.SetRotation(Direction);
            moveComp.TransitionPathIndex = 0;
        }

        public override void EntityMovementTick(MovingEntity entity, out bool finishedTransition, out BlockmapNode currentNode)
        {
            finishedTransition = false;
            Comp_Movement moveComp = entity.GetComponent<Comp_Movement>();

            // Move the entity along the arc based on the current speed, which can be over several segments in one tick
            Vector3 newPosition = entity.WorldPosition;
            float remainingDistance = entity.MovementSpeed * HopSpeedModifier * GameLoop.TickDeltaTime;
            while (remainingDistance > 0f && !finishedTransition)
            {
                Vector3 segmentEnd = HopArc[moveComp.TransitionPathIndex + 1];
                if (moveComp.TransitionPathIndex + 1 == HopArc.Count - 1) segmentEnd = To.MeshCenterWorldPosition + Vector3.down * entity.GetWaterDepth(To);
                float segmentDistance = Vector3.Distance(newPosition, segmentEnd);

                if (segmentDistance > remainingDistance) newPosition = Vector3.MoveTowards(newPosition, segmentEnd, remainingDistance);
                else // reached segment end point
                {
                    newPosition = segmentEnd;
                    moveComp.TransitionPathIndex++;
                    if (moveComp.TransitionPathIndex == HopArc.Count - 1) finishedTransition = true;
                }
                remainingDistance -= segmentDistance;
            }
            currentNode = moveComp.TransitionPathIndex > HopArc.Count / 2 ? To : From;

            entity.SetWorldPosition(newPosition);
        }
    }
}
