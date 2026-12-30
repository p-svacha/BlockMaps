using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    public class CompProperties_Movement : CompProperties
    {
        public CompProperties_Movement()
        {
            CompClass = typeof(Comp_Movement);
        }

        /// <summary>
        /// Flag if the entity can move at all.
        /// </summary>
        public bool CanMove { get; init; } = true;

        /// <summary>
        /// The speed at which the entity moves around in the world.
        /// </summary>
        public float MovementSpeed { get; init; } = 1f;

        /// <summary>
        /// How well the entity moves on all surfaces except water. The higher the value, the lower the cost.
        /// </summary>
        public float WalkingAptitude { get; init; } = 1f;

        /// <summary>
        /// How well the entity handles everything that slows it down while walking, like slow surfaces and shrubs. The higher the value, the lower the additional cost.
        /// </summary>
        public float RoughGroundAptitude { get; init; } = 1f;

        /// <summary>
        /// Flag if the entity can pass water nodes.
        /// </summary>
        public bool CanSwim { get; init; } = true;

        /// <summary>
        /// How well the entity moves in water. The higher the value, the lower the cost.
        /// </summary>
        public float SwimmingAptitude { get; init; } = 1f;

        /// <summary>
        /// Maximum climbability of climbables that the entity can climb.
        /// </summary>
        public ClimbingCategory ClimbingSkill { get; init; } = ClimbingCategory.None;

        /// <summary>
        /// How well the entity climbs. The higher the value, the lower the cost.
        /// </summary>
        public float ClimbingAptitude { get; init; } = 1f;

        /// <summary>
        /// The maximum height the entity can hop upwards to an adjacent node.
        /// </summary>
        public int MaxHopUpDistance { get; init; } = 0;

        /// <summary>
        /// The maximum height the entity can drop downwards to an adjacent node.
        /// </summary>
        public int MaxHopDownDistance { get; init; } = 0;

        /// <summary>
        /// The maximum steepness of nodes that the entity can walk on, except stairs. 0 means only flat nodes.
        /// </summary>
        public int MaxSlope { get; init; } = World.MAX_NODE_STEEPNESS;

        /// <summary>
        /// The maximum steepness of stairs that the entity can walk on.
        /// </summary>
        public int MaxStairSlope { get; init; } = World.MAX_NODE_STEEPNESS;

        /// <summary>
        /// How well the entity hops up and down. The higher the value, the lower the cost.
        /// </summary>
        public float HoppingAptitude { get; init; } = 1f;

        /// <summary>
        /// Decides which interactable entities (like doors) the entity can use, also to free its way. Each of them defines how much skill it requires.
        /// </summary>
        public InteractionCategory InteractionSkill { get; init; } = InteractionCategory.Advanced;

        /// <summary>
        /// How well the entity uses interactable entities. The higher the value, the lower the cost.
        /// </summary>
        public float InteractionAptitude { get; init; } = 1f;

        public override bool Validate(EntityDef parent)
        {
            if (parent.Impassable) parent.ThrowValidationError("Entities capable of movement cannot be impassable.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_Movement()
            {
                CompClass = this.CompClass,
                CanMove = this.CanMove,
                MovementSpeed = this.MovementSpeed,
                WalkingAptitude = this.WalkingAptitude,
                RoughGroundAptitude = this.RoughGroundAptitude,
                CanSwim = this.CanSwim,
                SwimmingAptitude = this.SwimmingAptitude,
                ClimbingSkill = this.ClimbingSkill,
                ClimbingAptitude = this.ClimbingAptitude,
                MaxHopUpDistance = this.MaxHopUpDistance,
                MaxHopDownDistance = this.MaxHopDownDistance,
                HoppingAptitude = this.HoppingAptitude,
                MaxSlope = this.MaxSlope,
                MaxStairSlope = this.MaxStairSlope,
                InteractionSkill = this.InteractionSkill,
                InteractionAptitude = this.InteractionAptitude,
            };
        }
    }
}
