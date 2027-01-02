using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A node that is part of an entity, like the top of a crate. Defined in the EntityShape of its Def.
    /// <br/>It exists as long as the entity stays where it is and gets seen and remembered together with it. It is not drawn, because the model of the entity has the same shape.
    /// </summary>
    public class EntityNode : BlockmapNode
    {
        public override NodeType Type => NodeType.Entity;
        public override bool SupportsEntities => true;

        private int entityId;
        /// <summary>
        /// The entity that this node is part of. Not one that stands on it.
        /// </summary>
        public Entity Entity { get; private set; }

        public EntityNode() { }
        public EntityNode(World world, Chunk chunk, int id, Vector2Int localCoordinates, Dictionary<Direction, int> altitude, SurfaceDef surfaceDef, Entity entity) : base(world, chunk, id, localCoordinates, altitude, surfaceDef)
        {
            Entity = entity;
            entityId = entity.Id;
            RecalculateMeshCenter();
        }

        public override void PostLoad()
        {
            Entity = World.GetEntity(entityId);
            Entity.EntityNodes.Add(this);

            base.PostLoad();
            RecalculateMeshCenter();
        }

        #region Vision Target

        public override bool IsVisibleBy(Actor actor) => !IsRemoved && Entity.IsVisibleBy(actor);

        /// <summary>
        /// Also true for a node that doesn't exist anymore, as long as the actor doesn't know that yet.
        /// </summary>
        public override bool IsExploredBy(Actor actor)
        {
            if (Entity.IsVisibleBy(actor)) return !IsRemoved;
            if (World.SeesEverything(actor)) return false;

            LastSeenInfo lastSeenInfo = actor.Memory.GetLastSeenInfo(Entity);
            return lastSeenInfo != null && lastSeenInfo.EntityNodes.Contains(this);
        }
        public override void AddExploredBy(Actor actor)
        {
            if (!IsRemoved) actor.Memory.Remember(Entity);
        }

        public override VisibilityType GetVisibility(Actor activeVisionActor)
        {
            VisibilityType visibility = base.GetVisibility(activeVisionActor);
            if (visibility != VisibilityType.Unrevealed && Entity.IsHiddenByVisionCutoff(activeVisionActor)) return VisibilityType.Unrevealed;
            return visibility;
        }

        #endregion

        #region Getters

        protected override Vector3 GetMeshCenter() => ShapeCenterWorldPosition;

        #endregion

        #region Save / Load

        public override void ExposeDataForSaveAndLoad()
        {
            base.ExposeDataForSaveAndLoad();

            SaveLoadManager.SaveOrLoadPrimitive(ref entityId, "entityId");
        }

        #endregion
    }
}
