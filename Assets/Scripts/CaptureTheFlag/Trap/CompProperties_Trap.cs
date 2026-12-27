using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CompProperties_Trap : CompProperties
    {
        public CompProperties_Trap()
        {
            CompClass = typeof(Comp_Trap);
        }

        /// <summary>
        /// The modifiers that the victim gets, and for how many turns.
        /// </summary>
        public Dictionary<ModifierDef, int> GivenModifiers { get; init; } = new();

        /// <summary>
        /// Something else that happens to the victim, besides getting the modifiers.
        /// </summary>
        public System.Action<CtfCharacter> ImmediateEffect { get; init; } = null;

        public override bool Validate(EntityDef parent)
        {
            if (GivenModifiers.Any(m => m.Value <= 0)) parent.ThrowValidationError("GivenModifiers of traps must last for at least 1 turn.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_Trap()
            {
                CompClass = this.CompClass,
                GivenModifiers = new Dictionary<ModifierDef, int>(this.GivenModifiers),
                ImmediateEffect = this.ImmediateEffect,
            };
        }
    }
}
