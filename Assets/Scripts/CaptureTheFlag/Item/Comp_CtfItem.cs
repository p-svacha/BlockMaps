using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Comp_CtfItem : EntityComp
    {
        private CompProperties_CtfItem Props => (CompProperties_CtfItem)props;

        public ItemCategoryDef Category => Props.Category;
    }
}
