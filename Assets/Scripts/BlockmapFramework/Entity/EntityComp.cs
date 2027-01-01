using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A component that can be attached to entities that adds custom behaviour to it.
    /// <br/>Acts as a modular plugin to extend entity functionality without modifying the base class.
    /// </summary>
    public abstract class EntityComp
    {
        /// <summary>
        /// The parent this component is attached to.
        /// </summary>
        protected Entity entity;
        public World World => entity.World;

        /// <summary>
        /// The properties defining the behaviour rules of this comp.
        /// <br/>Should not be used directly but rather overwritten with 'Props' of the subclass.
        /// </summary>
        protected CompProperties props;

        public virtual void Initialize(CompProperties props, Entity entity)
        {
            this.entity = entity;
            this.props = props;
        }

        /// <summary>
        /// Gets called when the parent entity is completely initialized, so that its position and its model exist.
        /// </summary>
        public virtual void OnEntityInitialized() { }

        /// <summary>
        /// Gets called every tick.
        /// </summary>
        public virtual void Tick() { }

        /// <summary>
        /// Gets called when a moving entity arrives on a node that the parent entity is on. Not called for teleporting or spawning.
        /// </summary>
        public virtual void OnEntityEntered(MovingEntity enteringEntity) { }

        /// <summary>
        /// Gets called when the parent entity was removed and doesn't exist anymore.
        /// </summary>
        public virtual void OnRemoved() { }

        /// <summary>
        /// Checks if this comp is valid on the parent entity and throws an exception if not.
        /// </summary>
        public virtual void Validate() { }

        #region Save / Load

        public virtual void ExposeDataForSaveAndLoad() { }

        #endregion
    }
}
