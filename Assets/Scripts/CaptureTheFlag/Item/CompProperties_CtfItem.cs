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
        /// <br/>If there are several, one of them is chosen randomly each time the item gets used.
        /// </summary>
        public List<ModifierDef> GivenModifiers { get; init; } = new();

        /// <summary>
        /// For how many turns the modifier lasts, no matter which one it is. Not needed for items that work while held.
        /// </summary>
        public int ModifierTurns { get; init; } = Modifier.NO_LIMIT;

        /// <summary>
        /// What using this item does in the world, or null if it only changes the character.
        /// </summary>
        public ItemEffect Effect { get; init; } = null;

        /// <summary>
        /// If false, this item can't be found on the map or by scavenging, because there is another way to get it.
        /// </summary>
        public bool SpawnsRandomly { get; init; } = true;

        /// <summary>
        /// The effect that gets triggered when the given character uses an item with these properties. The item itself is not needed, so it can also come directly from somewhere else.
        /// </summary>
        public void TriggerUseEffect(CtfCharacter character)
        {
            if (GivenModifiers.Count > 0) character.AddModifier(character.Match.ChooseRandomly(() => GivenModifiers.RandomElement()), ModifierTurns); // First, because it can raise the maximum
            character.AddEnergy(EnergyRestored);
            character.AddActionPoints(ActionPointsRestored);
        }

        public override bool Validate(EntityDef parent)
        {
            if (Category == null) parent.ThrowValidationError("Items must have a Category.");
            if (Rarity == null) parent.ThrowValidationError("Items must have a Rarity.");
            if (!Category.WorksWhileHeld && GivenModifiers.Count > 0 && ModifierTurns <= 0) parent.ThrowValidationError("Items with GivenModifiers must have ModifierTurns, unless they work while held.");
            if (Category.WorksWhileHeld && ModifierTurns != Modifier.NO_LIMIT) parent.ThrowValidationError("Items that work while held can't have ModifierTurns because their modifier lasts as long as they are held.");
            if (Category.WorksWhileHeld && GivenModifiers.Count > 1) parent.ThrowValidationError("Items that work while held can't have several GivenModifiers because nothing random happens when picking them up.");
            if (Category.WorksWhileHeld && UsableBy != null) parent.ThrowValidationError("Items that work while held can't have UsableBy because they work for everyone who holds them.");
            if (Category.WorksWhileHeld && Effect != null) parent.ThrowValidationError("Items that work while held can't have an Effect because they can't be used.");
            if (Effect != null && (GivenModifiers.Count > 0 || EnergyRestored > 0f || ActionPointsRestored > 0f)) parent.ThrowValidationError("Items with an Effect can't change the character too.");
            if (Effect != null) Effect.Validate(parent);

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
                GivenModifiers = new List<ModifierDef>(this.GivenModifiers),
                ModifierTurns = this.ModifierTurns,
                Effect = this.Effect,
                SpawnsRandomly = this.SpawnsRandomly,
            };
        }
    }
}
