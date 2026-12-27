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

        public override bool Validate(EntityDef parent)
        {
            if (Category == null) parent.ThrowValidationError("Items must have a Category.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_CtfItem()
            {
                CompClass = this.CompClass,
                Category = this.Category,
            };
        }
    }
}
