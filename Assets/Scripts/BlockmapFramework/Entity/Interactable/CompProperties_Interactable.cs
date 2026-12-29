using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    public class CompProperties_Interactable : CompProperties
    {
        public CompProperties_Interactable()
        {
            CompClass = typeof(Comp_Interactable);
        }

        /// <summary>
        /// All states the entity can be in. It starts in the first one.
        /// </summary>
        public List<InteractableState> States { get; init; } = new();

        /// <summary>
        /// The icon that shows players what they interact with.
        /// </summary>
        public Sprite Icon { get; init; } = null;

        /// <summary>
        /// How long it takes to change the state, in seconds.
        /// </summary>
        public float Duration { get; init; } = 0.5f;

        /// <summary>
        /// The cost of changing the state. If done while moving, it gets added to the movement cost.
        /// </summary>
        public float Cost { get; init; } = 1f;

        /// <summary>
        /// The interaction skill a moving entity needs to change the state.
        /// </summary>
        public InteractionCategory RequiredSkill { get; init; } = InteractionCategory.Basic;

        public override bool Validate(EntityDef parent)
        {
            if (Icon == null) parent.ThrowValidationError("Interactable entities need an icon.");
            if (States.Count < 2) parent.ThrowValidationError("Interactable entities need at least 2 states.");
            if (parent.Impassable) parent.ThrowValidationError("Interactable entities cannot be impassable. What they block is defined by the shape of their states.");
            if (parent.RenderProperties.RenderType != EntityRenderType.StandaloneModel && parent.RenderProperties.RenderType != EntityRenderType.StandaloneGenerated) parent.ThrowValidationError("Interactable entities must have standalone rendering.");
            foreach (InteractableState state in States.Where(s => s.Shape != null))
            {
                if (state.Shape.OverrideHeights.Count > 0) parent.ThrowValidationError("The heights of an interactable entity must be the same in all states.");
                if (!state.Shape.FitsInto(parent.Dimensions)) parent.ThrowValidationError("The shape of a state can not define anything outside of the dimensions of the entity.");
            }

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_Interactable()
            {
                CompClass = this.CompClass,
                States = this.States.Select(s => new InteractableState(s)).ToList(),
                Icon = this.Icon,
                Duration = this.Duration,
                Cost = this.Cost,
                RequiredSkill = this.RequiredSkill
            };
        }
    }
}
