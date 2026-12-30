using System.Collections;
using System.Collections.Generic;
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
        /// What someone does to bring the entity into each of its states, in the same order as in CompProperties_States. For example "close" for the state "closed".
        /// </summary>
        public List<string> InteractionLabels { get; init; } = new();

        /// <summary>
        /// The icon that shows players what they interact with.
        /// </summary>
        public Sprite Icon { get; init; } = null;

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
            if (!parent.HasCompProperties<CompProperties_States>()) parent.ThrowValidationError("Interactable entities need CompProperties_States.");
            if (InteractionLabels.Count != parent.GetCompProperties<CompProperties_States>().States.Count) parent.ThrowValidationError("Interactable entities need an interaction label for each state.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_Interactable()
            {
                CompClass = this.CompClass,
                InteractionLabels = new List<string>(this.InteractionLabels),
                Icon = this.Icon,
                Cost = this.Cost,
                RequiredSkill = this.RequiredSkill
            };
        }
    }
}
