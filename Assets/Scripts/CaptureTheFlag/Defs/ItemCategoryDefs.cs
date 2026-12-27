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
                    Color = new Color(0.12f, 0.29f, 0.30f),
                    RequiredInteraction = 1,
                },

                new ItemCategoryDef()
                {
                    DefName = "Consumable",
                    Label = "consumable",
                    Description = "Can be consumed once by the holder.",
                    Color = new Color(0.16f, 0.30f, 0.13f),
                    RequiredInteraction = 1,
                },

                new ItemCategoryDef()
                {
                    DefName = "Simple",
                    Label = "simple",
                    Description = "Can be used by most characters.",
                    Color = new Color(0.40f, 0.27f, 0.08f),
                    RequiredInteraction = 2,
                },

                new ItemCategoryDef()
                {
                    DefName = "Complex",
                    Label = "complex",
                    Description = "Can only be used by characters with full interaction.",
                    Color = new Color(0.35f, 0.12f, 0.17f),
                    RequiredInteraction = 3,
                },
            };
        }
    }
}
