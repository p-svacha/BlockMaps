using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    public class CompProperties_States : CompProperties
    {
        public CompProperties_States()
        {
            CompClass = typeof(Comp_States);
        }

        /// <summary>
        /// All states the entity can be in. It starts in the first one.
        /// </summary>
        public List<EntityState> States { get; init; } = new();

        /// <summary>
        /// How long the animation takes when the state changes, in seconds.
        /// </summary>
        public float Duration { get; init; } = 0.5f;

        public override bool Validate(EntityDef parent)
        {
            if (States.Count < 2) parent.ThrowValidationError("Entities with states need at least 2 of them.");
            if (States.Any(s => s.Label == "")) parent.ThrowValidationError("All states of an entity need a label.");
            if (parent.RenderProperties.RenderType != EntityRenderType.StandaloneModel && parent.RenderProperties.RenderType != EntityRenderType.StandaloneGenerated) parent.ThrowValidationError("Entities with states must have standalone rendering.");
            if (States.Any(s => s.PositionType == PositionType.Custom)) parent.ThrowValidationError("The PositionType of a state can not be Custom.");
            foreach (EntityState state in States.Where(s => s.Shape != null))
            {
                if (parent.Impassable) parent.ThrowValidationError("The states of an impassable entity can not have an own shape, since it already blocks everything.");
                if (state.Shape.OverrideHeights.Count > 0) parent.ThrowValidationError("The heights of an entity must be the same in all states.");
                if (state.Shape.HasNodes) parent.ThrowValidationError("The shape of a state can not have nodes.");
                if (!state.Shape.FitsInto(parent.Dimensions)) parent.ThrowValidationError("The shape of a state can not define anything outside of the dimensions of the entity.");
            }

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_States()
            {
                CompClass = this.CompClass,
                States = this.States.Select(s => new EntityState(s)).ToList(),
                Duration = this.Duration
            };
        }
    }
}
