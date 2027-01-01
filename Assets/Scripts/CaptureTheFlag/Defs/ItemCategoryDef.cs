using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A character can hold one item in each slot.
    /// </summary>
    public enum ItemSlot
    {
        Carry,
        Equipment
    }

    /// <summary>
    /// Defines in which slot an item is held, how it is used and how much interaction skill is needed for it.
    /// <br/>The UiSprite is the icon for using a held item.
    /// </summary>
    public class ItemCategoryDef : Def
    {
        /// <summary>
        /// The interaction skill a character needs to make use of items of this category.
        /// </summary>
        public InteractionCategory RequiredInteraction { get; init; } = InteractionCategory.Basic;

        public ItemSlot Slot { get; init; } = ItemSlot.Carry;

        /// <summary>
        /// If true, items of this category have their effect for as long as they are held and can't be used.
        /// </summary>
        public bool WorksWhileHeld { get; init; } = false;
    }

    public static class ItemCategoryDefs
    {
        private const string IconPath = "CaptureTheFlag/ActionIcons/";

        public static List<ItemCategoryDef> GetDefs()
        {
            return new List<ItemCategoryDef>()
            {
                new ItemCategoryDef()
                {
                    DefName = "Passive",
                    Label = "passive",
                    Description = "Has an effect while being held.",
                    RequiredInteraction = InteractionCategory.Basic,
                    WorksWhileHeld = true,
                },

                new ItemCategoryDef()
                {
                    DefName = "Equipment",
                    Label = "equipment",
                    Description = "Has an effect while being worn.",
                    RequiredInteraction = InteractionCategory.Intermediate,
                    Slot = ItemSlot.Equipment,
                    WorksWhileHeld = true,
                },

                new ItemCategoryDef()
                {
                    DefName = "Consumable",
                    Label = "consumable",
                    Description = "Can be consumed once, also from the ground.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Consume"),
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new ItemCategoryDef()
                {
                    DefName = "Placeable",
                    Label = "placeable",
                    Description = "Can be placed in the world once.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Place"),
                    RequiredInteraction = InteractionCategory.Intermediate,
                },

                new ItemCategoryDef()
                {
                    DefName = "SingleUse",
                    Label = "single-use",
                    Description = "Can be used once for a unique effect.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Use"),
                    RequiredInteraction = InteractionCategory.Intermediate,
                },
            };
        }
    }

    [DefOf]
    public static class ItemCategoryDefOf
    {
        public static ItemCategoryDef Passive;
        public static ItemCategoryDef Equipment;
        public static ItemCategoryDef Consumable;
        public static ItemCategoryDef Placeable;
        public static ItemCategoryDef SingleUse;
    }
}
