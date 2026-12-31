using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// An ability is something a character can do with the buttons at the bottom of the screen, like opening a door.
    /// <br/>The AbilityDef contains the constant data, the AbilityClass the logic.
    /// </summary>
    public class AbilityDef : Def
    {
        /// <summary>
        /// The class containing the logic of this ability.
        /// </summary>
        public System.Type AbilityClass { get; init; } = null;

        /// <summary>
        /// The amount of action points and energy this ability costs, unless the ability class calculates them.
        /// </summary>
        public float Cost { get; init; } = 0f;

        /// <summary>
        /// The interaction skill a character needs to use this ability, unless the ability class calculates it.
        /// </summary>
        public InteractionCategory RequiredInteraction { get; init; } = InteractionCategory.None;

        /// <summary>
        /// If true, the player has to confirm after clicking the button, so that this ability doesn't get used by accident.
        /// </summary>
        public bool NeedsConfirmation { get; init; } = false;

        /// <summary>
        /// If true, this ability is for characters that are not on the map right now (after jail), instead of for the ones that are.
        /// </summary>
        public bool IsForOutsideWorld { get; init; } = false;

        /// <summary>
        /// If true, only characters that have it in CompProperties_CtfCharacter.SpecialAbilities can use this ability, instead of everyone.
        /// </summary>
        public bool IsSpecial { get; init; } = false;

        /// <summary>
        /// The modifier a character gets after using this ability. They can't use it again until it ends. Null if there is no such limit.
        /// </summary>
        public ModifierDef CooldownModifier { get; init; } = null;

        /// <summary>
        /// How many turns the cooldown modifier lasts.
        /// </summary>
        public int CooldownTurns { get; init; } = 0;

        /// <summary>
        /// The logic of this ability. There is only one instance per def, shared by all characters.
        /// </summary>
        public Ability Ability { get; private set; }

        public override void ResolveReferences()
        {
            Ability = (Ability)System.Activator.CreateInstance(AbilityClass);
            Ability.Init(this);
        }

        public override bool Validate()
        {
            if (AbilityClass == null || !AbilityClass.IsSubclassOf(typeof(Ability))) ThrowValidationError("AbilityClass must be a subclass of Ability.");
            if ((CooldownModifier != null) != (CooldownTurns > 0)) ThrowValidationError("CooldownModifier and CooldownTurns must be set together.");

            return base.Validate();
        }
    }
}
