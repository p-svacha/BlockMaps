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
        /// The only type of characters that can use this item, or null if everyone can. Others can still carry it.
        /// </summary>
        public CharacterTypeDef UsableBy { get; init; } = null;

        /// <summary>
        /// The amount of action points and energy it costs to use this item.
        /// </summary>
        public float UseCost { get; init; } = 0f;

        /// <summary>
        /// The amount of energy the holder gets when using this item.
        /// </summary>
        public float EnergyRestored { get; init; } = 0f;

        /// <summary>
        /// The amount of action points the holder gets when using this item.
        /// </summary>
        public float ActionPointsRestored { get; init; } = 0f;

        /// <summary>
        /// The modifier this item gives to its holder. Passive items and equipment give it while being held, all others when they get used.
        /// </summary>
        public ModifierDef GivenModifier { get; init; } = null;

        /// <summary>
        /// For how many turns the modifier lasts. Not needed for items that work while held.
        /// </summary>
        public int ModifierTurns { get; init; } = Modifier.NO_LIMIT;

        /// <summary>
        /// The entity that gets placed in the world when using this item. It belongs to the actor of the holder.
        /// <br/>Must have CompProperties_Placeable, and can't block vision.
        /// </summary>
        public EntityDef PlacedEntity { get; init; } = null;

        public override bool Validate(EntityDef parent)
        {
            if (Category == null) parent.ThrowValidationError("Items must have a Category.");
            if (Rarity == null) parent.ThrowValidationError("Items must have a Rarity.");
            if (!Category.WorksWhileHeld && GivenModifier != null && ModifierTurns <= 0) parent.ThrowValidationError("Items with a GivenModifier must have ModifierTurns, unless they work while held.");
            if (Category.WorksWhileHeld && ModifierTurns != Modifier.NO_LIMIT) parent.ThrowValidationError("Items that work while held can't have ModifierTurns because their modifier lasts as long as they are held.");
            if (Category.WorksWhileHeld && UsableBy != null) parent.ThrowValidationError("Items that work while held can't have UsableBy because they work for everyone who holds them.");
            if (PlacedEntity != null && !PlacedEntity.HasCompProperties<CompProperties_Placeable>()) parent.ThrowValidationError("The PlacedEntity of an item must have CompProperties_Placeable.");
            if (PlacedEntity != null && PlacedEntity.BlocksVision) parent.ThrowValidationError("The PlacedEntity of an item can't block vision.");
            if (Category.WorksWhileHeld && PlacedEntity != null) parent.ThrowValidationError("Items that work while held can't have a PlacedEntity because they can't be used.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_CtfItem()
            {
                CompClass = this.CompClass,
                Category = this.Category,
                Rarity = this.Rarity,
                UsableBy = this.UsableBy,
                UseCost = this.UseCost,
                EnergyRestored = this.EnergyRestored,
                ActionPointsRestored = this.ActionPointsRestored,
                GivenModifier = this.GivenModifier,
                ModifierTurns = this.ModifierTurns,
                PlacedEntity = this.PlacedEntity,
            };
        }
    }
}
