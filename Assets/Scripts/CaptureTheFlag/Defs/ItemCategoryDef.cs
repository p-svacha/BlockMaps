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
        /// The color of the item background in the UI and of the item frame in the world.
        /// </summary>
        public Color Color { get; init; } = Color.white;

        /// <summary>
        /// The level of the interaction skill (0-3) a character needs to make use of items of this category.
        /// </summary>
        public int RequiredInteraction { get; init; } = 1;
    }
}
