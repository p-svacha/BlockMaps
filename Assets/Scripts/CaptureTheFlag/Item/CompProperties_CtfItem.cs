using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CompProperties_CtfItem : CompProperties
    {
        public CompProperties_CtfItem()
        {
            CompClass = typeof(Comp_CtfItem);
        }

        public ItemCategoryDef Category { get; init; } = null;
        public ItemRarityDef Rarity { get; init; } = null;

        /// <summary>
        /// The amount of action points and stamina it costs to use this item.
        /// </summary>
        public float UseCost { get; init; } = 0f;

        /// <summary>
        /// The amount of stamina the holder gets when using this item.
        /// </summary>
        public float StaminaRestored { get; init; } = 0f;

        /// <summary>
        /// The amount of action points the holder gets when using this item.
        /// </summary>
        public float ActionPointsRestored { get; init; } = 0f;

        /// <summary>
        /// The modifier this item gives to its holder. Passive items give it while being held, all others when they get used.
        /// </summary>
        public ModifierDef GivenModifier { get; init; } = null;

        /// <summary>
        /// For how many turns the modifier lasts. Not needed for passive items.
        /// </summary>
        public int ModifierTurns { get; init; } = Modifier.NO_LIMIT;

        /// <summary>
        /// The entity that gets placed in the world when using this item. It belongs to the actor of the holder.
        /// <br/>Must be passable and not block vision, because placing it doesn't update the world.
        /// </summary>
        public EntityDef PlacedEntity { get; init; } = null;

        public override bool Validate(EntityDef parent)
        {
            if (Category == null) parent.ThrowValidationError("Items must have a Category.");
            if (Rarity == null) parent.ThrowValidationError("Items must have a Rarity.");
            if (Category != ItemCategoryDefOf.Passive && GivenModifier != null && ModifierTurns <= 0) parent.ThrowValidationError("Items with a GivenModifier must have ModifierTurns, unless they are passive.");
            if (Category == ItemCategoryDefOf.Passive && ModifierTurns != Modifier.NO_LIMIT) parent.ThrowValidationError("Passive items can't have ModifierTurns because their modifier lasts as long as they are held.");
            if (PlacedEntity != null && (PlacedEntity.Impassable || PlacedEntity.BlocksVision)) parent.ThrowValidationError("The PlacedEntity of an item must be passable and not block vision.");
            if (Category == ItemCategoryDefOf.Passive && PlacedEntity != null) parent.ThrowValidationError("Passive items can't have a PlacedEntity because they can't be used.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_CtfItem()
            {
                CompClass = this.CompClass,
                Category = this.Category,
                Rarity = this.Rarity,
                UseCost = this.UseCost,
                StaminaRestored = this.StaminaRestored,
                ActionPointsRestored = this.ActionPointsRestored,
                GivenModifier = this.GivenModifier,
                ModifierTurns = this.ModifierTurns,
                PlacedEntity = this.PlacedEntity,
            };
        }
    }
}
