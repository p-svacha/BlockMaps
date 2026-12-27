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
        /// The amount of stamina the holder gets when consuming this item.
        /// </summary>
        public float StaminaRestored { get; init; } = 0f;

        /// <summary>
        /// The modifier this item gives to its holder. Passive items give it while being held, consumables when they get consumed.
        /// </summary>
        public ModifierDef GivenModifier { get; init; } = null;

        /// <summary>
        /// For how many turns a consumable gives its modifier.
        /// </summary>
        public int ModifierTurns { get; init; } = Modifier.NO_LIMIT;

        public override bool Validate(EntityDef parent)
        {
            if (Category == null) parent.ThrowValidationError("Items must have a Category.");
            if (Rarity == null) parent.ThrowValidationError("Items must have a Rarity.");
            if (Category == ItemCategoryDefOf.Consumable && GivenModifier != null && ModifierTurns <= 0) parent.ThrowValidationError("Consumables with a GivenModifier must have ModifierTurns.");
            if (Category == ItemCategoryDefOf.Passive && ModifierTurns != Modifier.NO_LIMIT) parent.ThrowValidationError("Passive items can't have ModifierTurns because their modifier lasts as long as they are held.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_CtfItem()
            {
                CompClass = this.CompClass,
                Category = this.Category,
                Rarity = this.Rarity,
                StaminaRestored = this.StaminaRestored,
                GivenModifier = this.GivenModifier,
                ModifierTurns = this.ModifierTurns,
            };
        }
    }
}
