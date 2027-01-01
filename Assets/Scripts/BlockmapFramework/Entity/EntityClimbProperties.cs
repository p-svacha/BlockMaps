using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Property within an EntityDef that makes an entity climbable on every side that it blocks (see EntityShape).
    /// </summary>
    public class EntityClimbProperties
    {
        /// <summary>
        /// The minimum climbing skill needed to climb the entity.
        /// </summary>
        public ClimbingCategory SkillRequirement { get; init; } = ClimbingCategory.Advanced;

        /// <summary>
        /// The cost of climbing up one altitude level.
        /// </summary>
        public float CostUp { get; init; } = 2.5f;

        /// <summary>
        /// The cost of climbing down one altitude level.
        /// </summary>
        public float CostDown { get; init; } = 1.5f;

        /// <summary>
        /// How much space of the node the entity takes up on the climbed side (both in meters and %).
        /// </summary>
        public float Width { get; init; } = 0.1f;

        /// <summary>
        /// If true, the entity can also be climbed from the node on the other side of it.
        /// <br/>If false, only from the node it is on.
        /// </summary>
        public bool IsClimbableFromOutside { get; init; } = true;

        /// <summary>
        /// Creates new EntityClimbProperties.
        /// </summary>
        public EntityClimbProperties() { }

        /// <summary>
        /// Creates a deep copy of existing EntityClimbProperties.
        /// </summary>
        public EntityClimbProperties(EntityClimbProperties orig)
        {
            SkillRequirement = orig.SkillRequirement;
            CostUp = orig.CostUp;
            CostDown = orig.CostDown;
            Width = orig.Width;
            IsClimbableFromOutside = orig.IsClimbableFromOutside;
        }
    }
}
