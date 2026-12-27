using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public static class ItemCategoryDefs
    {
        public static List<ItemCategoryDef> GetDefs()
        {
            return new List<ItemCategoryDef>()
            {
                new ItemCategoryDef()
                {
                    DefName = "Passive",
                    Label = "passive",
                    Description = "Has an effect while being held.",
                    Color = new Color(0.25f, 0.55f, 0.55f),
                    RequiredInteraction = 1,
                },

                new ItemCategoryDef()
                {
                    DefName = "Consumable",
                    Label = "consumable",
                    Description = "Can be consumed once by the holder.",
                    Color = new Color(0.35f, 0.58f, 0.30f),
                    RequiredInteraction = 1,
                },

                new ItemCategoryDef()
                {
                    DefName = "Simple",
                    Label = "simple",
                    Description = "Can be used by most characters.",
                    Color = new Color(0.75f, 0.55f, 0.20f),
                    RequiredInteraction = 2,
                },

                new ItemCategoryDef()
                {
                    DefName = "Complex",
                    Label = "complex",
                    Description = "Can only be used by characters with full interaction.",
                    Color = new Color(0.65f, 0.28f, 0.35f),
                    RequiredInteraction = 3,
                },
            };
        }
    }
}
