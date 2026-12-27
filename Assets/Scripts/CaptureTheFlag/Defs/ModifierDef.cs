using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines a temporary or permanent effect on a character.
    /// </summary>
    public class ModifierDef : Def
    {
        /// <summary>
        /// If this is something good for the character. Only used for display.
        /// </summary>
        public bool IsGood { get; init; } = true;

        /// <summary>
        /// How many stars get added to or removed from skills.
        /// </summary>
        public Dictionary<SkillDef, int> SkillChanges { get; init; } = new();

        /// <summary>
        /// If true, the character has no action points and can't use any abilities.
        /// </summary>
        public bool PreventsActing { get; init; } = false;

        public int GetSkillChange(SkillDef skill) => SkillChanges.TryGetValue(skill, out int change) ? change : 0;
    }

    public static class ModifierDefs
    {
        private const string ItemTexturePath = "CaptureTheFlag/Items/";

        public static List<ModifierDef> GetDefs()
        {
            return new List<ModifierDef>()
            {
                new ModifierDef()
                {
                    DefName = "Jailed",
                    Label = "jailed",
                    Description = "Unable to do anything.",
                    UiSprite = ResourceManager.LoadSprite("CaptureTheFlag/ActionIcons/Jail"),
                    IsGood = false,
                    PreventsActing = true,
                },

                new ModifierDef()
                {
                    DefName = "Carrot",
                    Label = "carrot",
                    Description = "Sees further after eating a carrot.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Carrot"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Vision, 1 } },
                },

                new ModifierDef()
                {
                    DefName = "RunningShoes",
                    Label = "running shoes",
                    Description = "Moves faster while holding running shoes.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "RunningShoes"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Speed, 1 } },
                },
            };
        }
    }

    [DefOf]
    public static class ModifierDefOf
    {
        public static ModifierDef Jailed;
        public static ModifierDef Carrot;
        public static ModifierDef RunningShoes;
    }
}
