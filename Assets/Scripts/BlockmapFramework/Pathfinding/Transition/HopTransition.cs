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
        private const float ARC_CLEARANCE = 0.1f; // How far above the highest point of the way the middle of the arc is
        private Arc HopArc;
        private const float HopSpeedModifier = 2.5f; // Hopping speed along the arc, relative to the movement speed of the entity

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

            // The arc is just high enough to get over everything between the nodes
            Vector3 start = from.MeshCenterWorldPosition;
            Vector3 end = to.MeshCenterWorldPosition;
            float topPosition = (from.GetMinAltitude(dir) + hopUpDistance) * World.NodeHeight;
            float arcHeight = Mathf.Max(topPosition - (start.y + end.y) / 2f, 0f) + ARC_CLEARANCE;
            HopArc = new Arc(start, end, arcHeight);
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
            return HopArc.GetPoints();
        }

        public override void OnTransitionStart(MovingEntity entity)
        {
            Comp_Movement moveComp = entity.GetComponent<Comp_Movement>();

            entity.SetRotation(Direction);
            moveComp.HopDistance = 0f;
        }

        public override void EntityMovementTick(MovingEntity entity, out bool finishedTransition, out BlockmapNode currentNode)
        {
            Comp_Movement moveComp = entity.GetComponent<Comp_Movement>();

            // Move the entity along the arc based on the current speed
            moveComp.HopDistance += entity.MovementSpeed * HopSpeedModifier * GameLoop.TickDeltaTime;
            float progress = HopArc.GetProgress(moveComp.HopDistance);
            finishedTransition = progress >= 1f;
            currentNode = progress > 0.5f ? To : From;

            // Entities that swim are lower than the arc at the start and end
            float waterDepth = Mathf.Lerp(entity.GetWaterDepth(From), entity.GetWaterDepth(To), progress);
            entity.SetWorldPosition(HopArc.GetPosition(progress) + Vector3.down * waterDepth);
        }
    }
}
