using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    public class MovingEntity : Entity
    {
        private const int MAX_NODES_TO_MOVE_AWAY = 200; // How many nodes are searched for a free one

        // Component cache
        public Comp_Movement MovementComp { get; private set; }

        #region Init

        protected override void OnCompInitialized(EntityComp comp)
        {
            if (comp is Comp_Movement mComp) MovementComp = mComp;
        }

        protected override void OnInitialized()
        {
            if (Dimensions.x != 1 || Dimensions.z != 1) throw new System.Exception("Moving entities must be 1x1 big.");
            if (MovementComp == null) throw new System.Exception($"Moving entities must have a Comp_Movement. {LabelCap} does not.");
        }

        #endregion

        #region Hooks

        /// <summary>
        /// Gets called after this entity has fallen down because the node it stood on doesn't exist anymore.
        /// </summary>
        public virtual void OnLanded() { }

        #endregion

        #region Actions

        /// <summary>
        /// Teleports this entity to the closest node where it can stay, except for the given one. That's the first one that it could walk to, or else just the closest.
        /// </summary>
        public void TeleportToClosestNode(BlockmapNode excludedNode)
        {
            PathSearch search = new PathSearch(OriginNode, this, useRealWorld: true);
            search.Continue(maxNodes: MAX_NODES_TO_MOVE_AWAY);
            BlockmapNode closestNode = search.FoundNodes.FirstOrDefault(n => n != excludedNode && CanStopOn(n));
            if (closestNode == null) closestNode = World.GetAllNodes().OrderBy(n => Vector3.Distance(n.MeshCenterWorldPosition, WorldPosition)).First(n => n != excludedNode && CanBePutOn(n)); // Can't walk anywhere
            Teleport(closestNode);
        }

        #endregion

        #region Render

        public override void Render(float alpha)
        {
            if (IsVisibleBy(World.ActiveVisionActor))
            {
                // Interpolate position
                Vector3 interpolatedPosition = Vector3.Lerp(
                    WorldPositionPrev,
                    WorldPosition,
                    alpha
                );

                // Interpolate rotation
                Quaternion interpolatedRotation = Quaternion.Slerp(
                    WorldRotationPrev,
                    WorldRotation,
                    alpha
                );

                if (Flight != null) interpolatedPosition = UpdateFlight(interpolatedPosition);

                // Apply to the MeshObject for rendering
                MeshObject.transform.position = interpolatedPosition;
                MeshObject.transform.rotation = interpolatedRotation;
            }
            else base.Render(alpha);
        }

        #endregion

        #region Getters

        // Movement attributes (decide which transitions can be used)
        // These are the only values that movement and pathfinding read. Projects can override them to calculate them in their own way.
        public virtual bool CanMove => MovementComp.Props.CanMove;
        public virtual float MovementSpeed => MovementComp.Props.MovementSpeed; // in nodes/second when movement cost is 1
        public virtual bool CanSwim => MovementComp.Props.CanSwim;
        public virtual ClimbingCategory ClimbingSkill => MovementComp.Props.ClimbingSkill;
        public virtual int MaxHopUpDistance => MovementComp.Props.MaxHopUpDistance;
        public virtual int MaxHopDownDistance => MovementComp.Props.MaxHopDownDistance;
        public virtual int MaxSlope => MovementComp.Props.MaxSlope;
        public virtual int MaxStairSlope => MovementComp.Props.MaxStairSlope;
        public virtual InteractionCategory InteractionSkill => MovementComp.Props.InteractionSkill;

        // Aptitudes (affect the cost of using transitions)
        public virtual float WalkingAptitude => MovementComp.Props.WalkingAptitude;
        public virtual float RoughGroundAptitude => MovementComp.Props.RoughGroundAptitude;
        public virtual float SwimmingAptitude => MovementComp.Props.SwimmingAptitude;
        public virtual float ClimbingAptitude => MovementComp.Props.ClimbingAptitude;
        public virtual float HoppingAptitude => MovementComp.Props.HoppingAptitude;
        public virtual float InteractionAptitude => MovementComp.Props.InteractionAptitude;

        /// <summary>
        /// Returns if this entity can end a movement early on the given node, or if it can only pass through.
        /// </summary>
        public virtual bool CanStopOn(BlockmapNode node) => true;

        /// <summary>
        /// Returns if this entity can be placed on a node without walking there.
        /// </summary>
        public virtual bool CanBePutOn(BlockmapNode node) => node.IsPassable(this) && CanStopOn(node);

        /// <summary>
        /// Returns how well this entity moves on the given surface. The higher the value, the lower the cost.
        /// </summary>
        public float GetSurfaceAptitude(SurfaceDef def) => def == SurfaceDefOf.Water ? SwimmingAptitude : WalkingAptitude;

        /// <summary>
        /// Returns how steep the given node can be so that this entity is still able to walk on it.
        /// </summary>
        public int GetMaxSteepness(BlockmapNode node) => node.IsStairs() ? MaxStairSlope : MaxSlope;

        /// <summary>
        /// Returns if the target node is reachable with a path that costs less than the given limit, as far as the given actor knows (null = the actor of this entity).
        /// </summary>
        public bool IsInRange(BlockmapNode targetNode, float maxCost, out float totalCost, Actor knownBy = null) => MovementComp.IsInRange(targetNode, maxCost, out totalCost, knownBy);

        /// <summary>
        /// Returns the movement speed this entity has right now taking into account the surface its on.
        /// </summary>
        public float GetCurrentWalkingSpeed(Direction from, Direction to)
        {
            float value = MovementSpeed * GameLoop.TickDeltaTime;
            value *= (1f / OriginNode.GetMovementCost(this, from, to));

            return value;
        }

        #endregion
    }
}
