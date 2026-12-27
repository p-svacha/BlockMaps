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
        /// Something that happens once, every time a character gets this modifier.
        /// </summary>
        public System.Action<CtfCharacter> ImmediateEffect { get; init; } = null;

        /// <summary>
        /// If true, the character gets no action points at the start of the turn.
        /// </summary>
        public bool PreventsActionPoints { get; init; } = false;

        /// <summary>
        /// If true, the character can't use any abilities, not even free ones.
        /// </summary>
        public bool PreventsAbilities { get; init; } = false;

        /// <summary>
        /// How the opponent can see the character. Invisible characters can still be tagged when an opponent ends up on the same tile.
        /// </summary>
        public VisibilityMode VisibilityMode { get; init; } = VisibilityMode.Normal;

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
                    ImmediateEffect = character => character.SetActionPointsToZero(),
                    PreventsActionPoints = true,
                    PreventsAbilities = true,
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

                new ModifierDef()
                {
                    DefName = "Invisible",
                    Label = "invisible",
                    Description = "Can't be seen by the opponent, but still gets tagged when they end up on the same tile.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "CamouflageCloak"),
                    VisibilityMode = VisibilityMode.Invisible,
                },

                new ModifierDef()
                {
                    DefName = "Visible",
                    Label = "visible",
                    Description = "Covered in color. Can be seen by the opponent everywhere, even when invisible.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "ColorTrap"),
                    IsGood = false,
                    VisibilityMode = VisibilityMode.Revealed,
                },

                new ModifierDef()
                {
                    DefName = "Trapped",
                    Label = "trapped",
                    Description = "Lost all action points and gets no new ones. Can be seen by the opponent everywhere, even when invisible.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "BearTrap"),
                    IsGood = false,
                    ImmediateEffect = character => character.SetActionPointsToZero(),
                    PreventsActionPoints = true,
                    VisibilityMode = VisibilityMode.Revealed,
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
        public static ModifierDef Invisible;
        public static ModifierDef Visible;
        public static ModifierDef Trapped;
    }
}
