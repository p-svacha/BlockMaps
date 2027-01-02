using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// EntityComponent that contains all rules of how an entity can move around in the world.
    /// </summary>
    public class Comp_Movement : EntityComp
    {
        public const int MaxEntityHeight = 5;

        public MovingEntity Entity => (MovingEntity)entity;
        public CompProperties_Movement Props => (CompProperties_Movement)props;

        public override void Initialize(CompProperties props, Entity entity)
        {
            base.Initialize(props, entity);

            if (entity.Dimensions.x != 1 || entity.Dimensions.z != 1) throw new System.Exception("Moving entities can't be bigger than 1x1.");
            if (entity.Def.RenderProperties.RenderType != EntityRenderType.StandaloneModel && entity.Def.RenderProperties.RenderType != EntityRenderType.StandaloneGenerated) 
                throw new System.Exception("Moving entities must have standalone rendering.");

            IsMoving = false;
        }

        // Const movement rules
        public const int MAX_BASIC_CLIMB_HEIGHT = 2; // in tiles = 0.5m
        public const int MAX_INTERMEDIATE_CLIMB_HEIGHT = 6; // in tiles = 0.5m
        public const int MAX_ADVANCED_CLIMB_HEIGHT = 10; // in tiles = 0.5m

        private const int MAX_NODES_TO_STEP_ASIDE = 200;

        // Current movement
        public bool IsMoving { get; private set; }
        public bool IsMovementPaused { get; private set; }
        private bool IsStopRequested;
        public ClimbPhase ClimbPhase { get; set; }
        public int ClimbIndex { get; set; }
        public float HopDistance { get; set; } // How far along the arc of the current hop

        // Path
        private Queue<PathStep> RemainingSteps = new(); // Without the one that the entity is currently doing
        public BlockmapNode Target { get; private set; }
        public Transition CurrentTransition { get; private set; }
        private bool FindsNewWay; // If true, the entity takes another way to the target if something is in the way
        private bool IsSteppingAside; // True while walking to the closest free node because the way was blocked at a node where the entity can't stay

        /// <summary>
        /// What the steps of the last given path have really cost so far.
        /// </summary>
        public float WalkedCost { get; private set; }

        /// <summary>
        /// Costs with a lower difference than this are considered the same.
        /// </summary>
        private const float COST_EPSILON = 0.01f;

        // Events
        /// <summary>
        /// Gets fired when the entity starts moving along a new path.
        /// </summary>
        public event System.Action OnNewPath;
        /// <summary>
        /// Gets fired when the entity stops moving and a path is no longer set, no matter if it reached its target or not.
        /// </summary>
        public event System.Action OnStopMoving;

        public override void Tick()
        {
            // Movement
            if (IsMoving && !IsMovementPaused)
            {
                CurrentTransition.EntityMovementTick(Entity, out bool finishedTransition, out BlockmapNode currentOriginNode);

                if (entity.OriginNode != currentOriginNode)
                {
                    entity.SetOriginNode(currentOriginNode);

                    // Recalculate vision of all nearby entities (including this)
                    if (entity.BlocksVision()) World.UpdateVisionOfNearbyEntitiesDelayed(entity.OriginNode.MeshCenterWorldPosition, callback: entity.UpdateVisibility);
                    else // If this entity doesn't block vision, only update the vision of itself and of entities from other actors
                    {
                        World.UpdateVisionOfNearbyEntitiesDelayed(entity.OriginNode.MeshCenterWorldPosition, callback: entity.UpdateVisibility, excludeActor: entity.Actor);
                        entity.UpdateVision();
                    }
                }
                if (finishedTransition) ReachNextNode();
            }
        }

        /// <summary>
        /// Gets called when the entity doesn't exist anymore. Else it would stay on the node that it was moving to.
        /// </summary>
        public override void OnRemoved()
        {
            if (IsMoving) Stop();
        }

        public override void Validate()
        {
            if (entity.Height > MaxEntityHeight) throw new System.Exception($"Height cannot be greater than {MaxEntityHeight} for moving entities.");
        }

        #region Actions

        /// <summary>
        /// Finds a path and walks towards the target node. If the entity bumps into something it didn't know about, it takes another way.
        /// </summary>
        public void MoveTo(BlockmapNode target)
        {
            // Get node where to start from. If we are moving take the next node in our current path. Else just where we are standing now.
            BlockmapNode startNode = IsMoving ? CurrentTransition.To : entity.OriginNode;

            // Find path to target
            NavigationPath path = Pathfinder.GetPath(Entity, startNode, target);

            // Check if we found a valid path
            if (path == null)
            {
                Stop();
                return;
            }

            MoveAlong(path.GetSteps(Entity), findsNewWay: true);
        }

        /// <summary>
        /// Starts walking exactly the given steps. If something is in the way that wasn't known, the entity stops in front of it.
        /// </summary>
        public void MoveAlong(List<PathStep> steps) => MoveAlong(steps, findsNewWay: false);
        private void MoveAlong(List<PathStep> steps, bool findsNewWay)
        {
            SetSteps(steps);
            FindsNewWay = findsNewWay;
            IsSteppingAside = false;
            WalkedCost = 0f;
            OnNewPath?.Invoke();

            if (!IsMoving) StartNextStep(); // Else the current step gets finished first
        }

        private void SetSteps(List<PathStep> steps)
        {
            RemainingSteps = new Queue<PathStep>(steps);
            Target = steps.Last().Node;
        }

        /// <summary>
        /// Pauses the current movement. Doesn't trigger any hooks or logic. Movement will continue normally with UnpauseMovement().
        /// </summary>
        public void PauseMovement()
        {
            IsMovementPaused = true;
        }
        /// <summary>
        /// Unpause the entity so it will move normally again.
        /// </summary>
        public void UnpauseMovement()
        {
            IsMovementPaused = false;
        }

        /// <summary>
        /// Gets triggered when the center of a node of the path is reached.
        /// </summary>
        private void ReachNextNode()
        {
            BlockmapNode reachedNode = CurrentTransition.To;
            if (!IsSteppingAside) WalkedCost += CurrentTransition.GetMovementCost(Entity);

            // Update the last known position of this entity for all actors that can currently see it
            foreach (Entity e in entity.SeenBy) e.Actor.Memory.Remember(entity);

            InformEntitiesOn(reachedNode);
            if (!IsMoving) return; // One of them stopped the movement

            // Target reached or stopping early
            if (RemainingSteps.Count == 0 || (IsStopRequested && Entity.CanStopOn(reachedNode))) Stop();
            else StartNextStep();
        }

        /// <summary>
        /// Gets called when the entity has fallen down and everything in the world is up to date again. Any movement is over.
        /// </summary>
        public void Land()
        {
            // Can't stay here
            if (!entity.OriginNode.IsPassable(Entity) || !Entity.CanStopOn(entity.OriginNode)) Entity.TeleportToClosestNode(excludedNode: entity.OriginNode);

            InformEntitiesOn(entity.OriginNode);
            if (IsMoving) Stop();
            Entity.OnLanded();
        }

        /// <summary>
        /// Informs all other entities on the given node that the entity has arrived there.
        /// </summary>
        private void InformEntitiesOn(BlockmapNode node)
        {
            foreach (Entity e in node.Entities.Where(e => e != entity).ToList()) e.OnEntityEntered(Entity);
        }

        /// <summary>
        /// Starts to walk to the next node of the path, if that is really possible.
        /// </summary>
        private void StartNextStep()
        {
            Transition transition = GetNextTransition();
            if (transition == null)
            {
                OnWayBlocked();
                return;
            }

            RemainingSteps.Dequeue();
            IsMoving = true;
            transition.To.AddEntity(entity);
            CurrentTransition = transition;
            CurrentTransition.OnTransitionStart(Entity);
        }

        /// <summary>
        /// Returns how the entity really gets to the next node of the path. Null if that's not possible or costs more than planned.
        /// </summary>
        private Transition GetNextTransition()
        {
            PathStep step = RemainingSteps.Peek();
            if (!entity.OriginNode.TransitionsByTarget.TryGetValue(step.Node, out List<Transition> transitions)) return null;

            // Take the planned one if it still exists, else the cheapest
            return transitions.Where(t => t.CanPass(Entity) && t.GetMovementCost(Entity) <= step.Cost + COST_EPSILON)
                .OrderByDescending(t => t.GetMovementCost(Entity) >= step.Cost - COST_EPSILON).ThenBy(t => t.GetMovementCost(Entity)).FirstOrDefault();
        }

        /// <summary>
        /// Gets triggered when the next step of the path is not possible, because something is there that wasn't known when the path was planned.
        /// </summary>
        private void OnWayBlocked()
        {
            entity.Actor.Memory.OnWayBlocked(entity.OriginNode);

            // Find another way with what we know now
            if (FindsNewWay && !IsStopRequested)
            {
                NavigationPath path = Pathfinder.GetPath(Entity, entity.OriginNode, Target);
                if (path == null)
                {
                    Stop();
                    return;
                }

                SetSteps(path.GetSteps(Entity));
                OnNewPath?.Invoke();
                StartNextStep();
                return;
            }

            // Stop here
            if (!IsMoving || Entity.CanStopOn(entity.OriginNode))
            {
                Stop();
                return;
            }

            // Can't stay here, so go to the closest node where that's possible. Has to be the same for everyone in a multiplayer game, so what the actor knows doesn't matter
            PathSearch search = new PathSearch(entity.OriginNode, Entity, useRealWorld: true);
            search.Continue(maxNodes: MAX_NODES_TO_STEP_ASIDE);
            BlockmapNode freeNode = search.FoundNodes.FirstOrDefault(n => n != entity.OriginNode && Entity.CanStopOn(n));
            if (freeNode == null)
            {
                Stop();
                return;
            }

            IsSteppingAside = true;
            SetSteps(search.GetPath(freeNode).GetSteps(Entity));
            StartNextStep();
        }

        /// <summary>
        /// Stops all movement instantly.
        /// </summary>
        public void Stop()
        {
            if (CurrentTransition != null && entity.OriginNode != CurrentTransition.To) CurrentTransition.To.RemoveEntity(entity); // Was already added there when starting to move towards it

            IsMoving = false;
            IsStopRequested = false;
            CurrentTransition = null;
            RemainingSteps.Clear();
            OnStopMoving?.Invoke();
        }

        /// <summary>
        /// Stops the current movement as soon as the entity reaches a node it can stay on.
        /// </summary>
        public void StopAtNextNode()
        {
            if (IsMoving) IsStopRequested = true;
        }

        #endregion

        #region Getters

        /// <summary>
        /// Returns if the target node is reachable with a path that doesn't cost more than the given limit, as far as the given actor knows (null = the actor of this entity). The total cost is only set if it is.
        /// </summary>
        public bool IsInRange(BlockmapNode targetNode, float maxCost, out float totalCost, Actor knownBy = null)
        {
            totalCost = 0f;

            // First check if the target node is even close. If not: skip detailed check
            if (Pathfinder.GetMinCost(Entity, entity.OriginNode, targetNode) > maxCost) return false;

            PathSearch search = new PathSearch(entity.OriginNode, Entity, knownBy: knownBy);
            search.Continue(maxCost, target: targetNode);
            if (!search.HasPathTo(targetNode)) return false;

            totalCost = search.GetCost(targetNode);
            return true;
        }

        #endregion
    }
}