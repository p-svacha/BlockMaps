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
        /// Forgets all entities.
        /// </summary>
        public void Clear()
        {
            foreach (Entity entity in LastSeenInfos.Keys.ToList()) Forget(entity);
        }

        /// <summary>
        /// Gets called when the actor sees the given nodes. Forgets all entities that should be there but aren't anymore.
        /// </summary>
        public void OnNodesSeen(HashSet<BlockmapNode> nodes)
        {
            if (nodes.Count == 0) return;

            foreach (Entity entity in LastSeenInfos.Where(x => IsForgottenWhenSeen(x.Key, x.Value) && x.Value.OccupiedNodes.Any(n => nodes.Contains(n))).Select(x => x.Key).ToList()) Forget(entity);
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
