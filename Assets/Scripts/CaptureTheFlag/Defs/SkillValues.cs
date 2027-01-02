using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines what each skill level does. The index in each list is the skill level (0-3).
    /// <br/>Aptitudes divide the action point cost, so 2 means half the cost. They don't matter on levels where the character is unable to do it.
    /// </summary>
    public static class SkillValues
    {
        // General
        public static readonly float[] VISION_RANGE = { 0f, 5f, 8f, 12f };
        public static readonly float[] ENERGY_REGENERATION = { 0f, 4f, 6f, 8f };

        // Movement
        public static readonly float[] WALKING_APTITUDE = { 1f, 1f, 1.5f, 2f };
        public static readonly ClimbingCategory[] CLIMBING_CATEGORY = { ClimbingCategory.None, ClimbingCategory.Basic, ClimbingCategory.Intermediate, ClimbingCategory.Advanced };
        public static readonly float[] CLIMBING_APTITUDE = { 1f, 1f, 1.5f, 3f };
        public static readonly float[] SWIMMING_APTITUDE = { 1f, 1f, 2.25f, 3.5f };
        public static readonly int[] MAX_SLOPE = { 0, 1, 2, 3 };
        public static readonly int[] MAX_STAIR_SLOPE = { 0, 2, 3, 4 };
        public static readonly float[] ROUGH_GROUND_APTITUDE = { 1f, 1f, 1.5f, 3f }; // Only divides what slow ground costs more than normal ground

        // Interaction (what abilities need is defined in AbilityDefs, what doors need in their EntityDef)
        public static readonly InteractionCategory[] INTERACTION_CATEGORY = { InteractionCategory.None, InteractionCategory.Basic, InteractionCategory.Intermediate, InteractionCategory.Advanced };
        public static readonly Dictionary<ItemSlot, InteractionCategory> INTERACTION_ITEM_SLOT = new() { { ItemSlot.Carry, InteractionCategory.Basic }, { ItemSlot.Equipment, InteractionCategory.Intermediate } };
        public static readonly float[] THROWING_APTITUDE = { 1f, 1f, 2f, 3f };
        public static readonly float[] INTERACTION_APTITUDE = { 1f, 1f, 1f, 2f };
    }
}
