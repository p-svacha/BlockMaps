using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// One side of an entity on one node that can be climbed, according to the ClimbProperties of its Def.
    /// </summary>
    public class ClimbableEntitySide : IClimbable
    {
        private Entity Entity;
        private BlockmapNode Node;
        private Direction Side;

        private EntityClimbProperties Properties => Entity.Def.ClimbProperties;

        // IClimbable
        public ClimbingCategory ClimbSkillRequirement => Properties.SkillRequirement;
        public float ClimbCostUp => Properties.CostUp;
        public float ClimbCostDown => Properties.CostDown;
        public float ClimbTransformOffset => Properties.Width;
        public Direction ClimbSide => Side;
        public bool IsClimbable => ClimbSkillRequirement != ClimbingCategory.Unclimbable && (!Entity.Def.FollowsGround || Node.IsFlat(Side));

        public ClimbableEntitySide(Entity entity, BlockmapNode node, Direction side)
        {
            Entity = entity;
            Node = node;
            Side = side;
        }
    }
}
