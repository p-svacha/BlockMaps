using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines how an item is used and how much interaction skill is needed for it.
    /// </summary>
    public class ItemCategoryDef : Def
    {
        /// <summary>
        /// The level of the interaction skill (0-3) a character needs to make use of items of this category.
        /// </summary>
        public int RequiredInteraction { get; init; } = 1;
    }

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
                    RequiredInteraction = 1,
                },

                new ItemCategoryDef()
                {
                    DefName = "Consumable",
                    Label = "consumable",
                    Description = "Can be consumed once by the holder.",
                    RequiredInteraction = 1,
                },

                new ItemCategoryDef()
                {
                    DefName = "Simple",
                    Label = "simple",
                    Description = "Can be used by most characters.",
                    RequiredInteraction = 2,
                },

                new ItemCategoryDef()
                {
                    DefName = "Complex",
                    Label = "complex",
                    Description = "Can only be used by characters with full interaction.",
                    RequiredInteraction = 3,
                },
            };
        }
    }

    [DefOf]
    public static class ItemCategoryDefOf
    {
        public static ItemCategoryDef Passive;
        public static ItemCategoryDef Consumable;
        public static ItemCategoryDef Simple;
        public static ItemCategoryDef Complex;
    }
}
