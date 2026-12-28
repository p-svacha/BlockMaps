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
        /// The amount of action points and stamina this ability costs, unless the ability class calculates them.
        /// </summary>
        public float Cost { get; init; } = 0f;

        /// <summary>
        /// The level of the interaction skill (0-3) a character needs to use this ability, unless the ability class calculates it.
        /// </summary>
        public int RequiredInteraction { get; init; } = 0;

        /// <summary>
        /// If true, the player has to confirm after clicking the button, so that this ability doesn't get used by accident.
        /// </summary>
        public bool NeedsConfirmation { get; init; } = false;

        /// <summary>
        /// If true, this ability is for characters that are not on the map right now (after jail), instead of for the ones that are.
        /// </summary>
        public bool IsForOutsideWorld { get; init; } = false;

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
            if (RequiredInteraction < 0 || RequiredInteraction > SkillDef.MAX_LEVEL) ThrowValidationError($"RequiredInteraction must be between 0 and {SkillDef.MAX_LEVEL} but is {RequiredInteraction}.");

            return base.Validate();
        }
    }
}
