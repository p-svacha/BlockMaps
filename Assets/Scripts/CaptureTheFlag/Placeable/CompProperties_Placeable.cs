using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CompProperties_Placeable : CompProperties
    {
        public CompProperties_Placeable()
        {
            CompClass = typeof(Comp_Placeable);
        }

        /// <summary>
        /// For how many turns the entity stays in the world, including the one in which it gets placed. Null if there is no limit.
        /// </summary>
        public int? Turns { get; init; } = null;

        public override bool Validate(EntityDef parent)
        {
            if (Turns <= 0) parent.ThrowValidationError("Placeables must stay for at least 1 turn.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_Placeable()
            {
                CompClass = this.CompClass,
                Turns = this.Turns,
            };
        }
    }
}
