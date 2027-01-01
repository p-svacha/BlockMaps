using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Everything an actor remembers about things in the world, which can be different from how they really are right now.
    /// <br/>Things that the actor sees right now are always how they really are, so ask the things themselves (like Entity.GetLastSeenInfo()) to get what the actor knows.
    /// </summary>
    public class ActorMemory
    {
        private Actor Actor;
        private World World => Actor.World;

        /// <summary>
        /// Where and in what state each known entity has last been seen. Also contains entities that don't exist anymore, if the actor doesn't know that yet.
        /// </summary>
        private Dictionary<Entity, LastSeenInfo> LastSeenInfos = new();

        /// <summary>
        /// The transitions and the movement slowdown that the actor still knows for each node where the navmesh has changed unnoticed.
        /// </summary>
        private Dictionary<BlockmapNode, (List<Transition> Transitions, float MovementSlowdown)> OldNavmesh = new();

        /// <summary>
        /// The reasons for the old navmesh. If a node has several, it stays until the actor has noticed all of them.
        /// </summary>
        private List<UnseenNavmeshChange> UnseenNavmeshChanges = new();

        public ActorMemory(Actor actor)
        {
            Actor = actor;
        }

        #region Actions

        /// <summary>
        /// Remembers the given entity as it is right now.
        /// <br/>Does nothing if it is invisible for the actor, unless evenIfHidden is true.
        /// </summary>
        public void Remember(Entity entity, bool evenIfHidden = false)
        {
            if (World.VisionMode == VisionMode.Off) return; // Nothing gets remembered
            if (entity.ExploredBehaviour == ExploredBehaviour.None) return;
            if (entity.IsHiddenFrom(Actor) && !evenIfHidden) return;

            LastSeenInfos[entity] = new LastSeenInfo(entity);
        }

        /// <summary>
        /// Forgets everything about the given entity.
        /// </summary>
        public void Forget(Entity entity)
        {
            if (!LastSeenInfos.Remove(entity)) return;

            if (Actor == World.ActiveVisionActor) entity.UpdateVisibility(); // Was maybe drawn where it isn't
            if (entity.IsRemoved) World.OnRemovedEntityForgotten(entity);
        }

        /// <summary>
        /// Forgets everything.
        /// </summary>
        public void Clear()
        {
            foreach (Entity entity in LastSeenInfos.Keys.ToList()) Forget(entity);
            ForgetOldNavmesh();
        }

        /// <summary>
        /// Makes the actor know how the navmesh really is.
        /// </summary>
        public void ForgetOldNavmesh()
        {
            OldNavmesh.Clear();
            UnseenNavmeshChanges.Clear();
        }

        /// <summary>
        /// Gets called right before the navmesh changes on the given nodes. Remembers the current one if the actor doesn't notice it.
        /// </summary>
        /// <param name="changedNodes">The nodes where something has changed.</param>
        /// <param name="cause">The entity or wall that caused the change, or null if it was the terrain.</param>
        public void OnNavmeshChanging(List<BlockmapNode> affectedNodes, HashSet<BlockmapNode> changedNodes, IVisionTarget cause)
        {
            if (World.SeesEverything(Actor)) return;

            // Only where the actor knows something
            HashSet<BlockmapNode> knownNodes = affectedNodes.Where(n => n.IsExploredBy(Actor) || n.Transitions.Any(t => t.IsExploredBy(Actor))).ToHashSet();
            if (knownNodes.Count == 0) return;

            UnseenNavmeshChange change = new UnseenNavmeshChange(changedNodes, cause, knownNodes);
            if (change.IsNoticedBy(Actor)) return;

            foreach (BlockmapNode node in knownNodes)
            {
                if (OldNavmesh.ContainsKey(node)) continue; // Already changed before
                OldNavmesh.Add(node, (node.Transitions.Where(t => !t.To.IsRemoved).ToList(), node.MovementSlowdown));
            }

            if (cause != null) UnseenNavmeshChanges.RemoveAll(c => c.Cause == cause); // Only the last change of an entity or wall matters
            UnseenNavmeshChanges.Add(change);
        }

        /// <summary>
        /// Gets called when a node doesn't exist anymore.
        /// </summary>
        public void OnNodeRemoved(BlockmapNode node)
        {
            // Nobody can ever see that place again
            foreach (Entity entity in LastSeenInfos.Where(x => x.Key.IsRemoved && x.Value.OccupiedNodes.Contains(node)).Select(x => x.Key).ToList()) Forget(entity);

            if (OldNavmesh.Count == 0) return;

            OldNavmesh.Remove(node);
            foreach ((List<Transition> Transitions, float MovementSlowdown) old in OldNavmesh.Values) old.Transitions.RemoveAll(t => t.To == node);
        }

        /// <summary>
        /// Gets called when something that the actor didn't know about stops one of their entities on the given node. Now they know it.
        /// </summary>
        public void OnWayBlocked(BlockmapNode node) => ForgetUnseenNavmeshChanges(c => c.AffectedNodes.Contains(node));

        private void ForgetUnseenNavmeshChanges(System.Predicate<UnseenNavmeshChange> predicate)
        {
            if (UnseenNavmeshChanges.RemoveAll(predicate) == 0) return;

            HashSet<BlockmapNode> remainingNodes = UnseenNavmeshChanges.SelectMany(c => c.AffectedNodes).ToHashSet();
            foreach (BlockmapNode node in OldNavmesh.Keys.Where(n => !remainingNodes.Contains(n)).ToList()) OldNavmesh.Remove(node);
        }

        /// <summary>
        /// Gets called when the actor sees the given nodes. Forgets everything that should be there but isn't anymore.
        /// </summary>
        public void OnNodesSeen(HashSet<BlockmapNode> nodes)
        {
            if (nodes.Count == 0) return;

            foreach (Entity entity in LastSeenInfos.Where(x => IsForgottenWhenSeen(x.Key, x.Value) && x.Value.OccupiedNodes.Any(n => nodes.Contains(n))).Select(x => x.Key).ToList()) Forget(entity);
            ForgetUnseenNavmeshChanges(c => c.IsNoticedBy(Actor)); // After the entities, since it depends on them (walls are already forgotten when seen)
        }

        #endregion

        #region Getters

        /// <summary>
        /// Returns where and in what state the given entity has last been seen, or null if the actor doesn't remember it.
        /// </summary>
        public LastSeenInfo GetLastSeenInfo(Entity entity) => LastSeenInfos.TryGetValue(entity, out LastSeenInfo info) ? info : null;

        /// <summary>
        /// Returns if the actor remembers the given entity.
        /// </summary>
        public bool Remembers(Entity entity) => LastSeenInfos.ContainsKey(entity);

        /// <summary>
        /// Returns where and in what state the actor last saw each entity that is not like that anymore.
        /// </summary>
        public Dictionary<Entity, LastSeenInfo> GetOutdatedInfos() => LastSeenInfos.Where(x => !x.Value.IsUpToDate(x.Key) && !x.Key.IsVisibleBy(Actor)).ToDictionary(x => x.Key, x => x.Value);

        /// <summary>
        /// Returns all transitions starting on the given node as far as the actor knows.
        /// </summary>
        public List<Transition> GetTransitions(BlockmapNode node)
        {
            if (OldNavmesh.Count == 0 || World.SeesEverything(Actor)) return node.Transitions;
            return OldNavmesh.TryGetValue(node, out (List<Transition> Transitions, float MovementSlowdown) old) ? old.Transitions : node.Transitions;
        }

        /// <summary>
        /// Returns how much the entities on the given node slow down movement as far as the actor knows.
        /// </summary>
        public float GetMovementSlowdown(BlockmapNode node)
        {
            if (OldNavmesh.Count == 0 || World.SeesEverything(Actor)) return node.MovementSlowdown;
            return OldNavmesh.TryGetValue(node, out (List<Transition> Transitions, float MovementSlowdown) old) ? old.MovementSlowdown : node.MovementSlowdown;
        }

        /// <summary>
        /// Returns if the given node is completely impassable for any kind of moving entity as far as the actor knows.
        /// </summary>
        public bool IsImpassable(BlockmapNode node)
        {
            if (!OldNavmesh.ContainsKey(node)) return node.IsImpassable();
            return GetTransitions(node).Count == 0; // Impassable nodes never have any
        }

        /// <summary>
        /// Returns if the actor forgets the given entity as soon as they see the place where they last saw it.
        /// </summary>
        private bool IsForgottenWhenSeen(Entity entity, LastSeenInfo info)
        {
            if (entity.IsRemoved) return true;
            if (entity.ExploredBehaviour == ExploredBehaviour.KeepLastSeen) return false;
            if (entity.IsInWorld && entity.OriginNode == info.OriginNode) return false; // Still there
            return !entity.IsVisibleBy(Actor);
        }

        #endregion
    }
}
