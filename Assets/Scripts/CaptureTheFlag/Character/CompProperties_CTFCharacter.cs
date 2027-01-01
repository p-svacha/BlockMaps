using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CompProperties_CtfCharacter : CompProperties
    {
        public CompProperties_CtfCharacter()
        {
            CompClass = typeof(Comp_CtfCharacter);
        }

        public CharacterTypeDef Type { get; init; } = null;
        public Sprite Avatar { get; init; } = null;
        public float MaxActionPoints { get; init; } = 10;
        public float MaxEnergy { get; init; } = 60;

        /// <summary>
        /// The base level (0-3) of each skill.
        /// </summary>
        public Dictionary<SkillDef, int> SkillLevels { get; init; } = new();

        /// <summary>
        /// The abilities of the group Special that this character can use.
        /// </summary>
        public List<AbilityDef> SpecialAbilities { get; init; } = new();

        public override bool Validate(EntityDef parent)
        {
            if (Type == null) parent.ThrowValidationError("Characters must have a Type.");
            foreach (SkillDef skill in DefDatabase<SkillDef>.AllDefs)
            {
                if (!SkillLevels.TryGetValue(skill, out int level)) parent.ThrowValidationError($"SkillLevels does not contain a value for {skill.DefName}.");
                if (level < 0 || level > SkillDef.MAX_LEVEL) parent.ThrowValidationError($"Level of skill {skill.DefName} must be between 0 and {SkillDef.MAX_LEVEL} but is {level}.");
            }

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_CtfCharacter()
            {
                CompClass = this.CompClass,
                Type = this.Type,
                Avatar = this.Avatar,
                MaxActionPoints = this.MaxActionPoints,
                MaxEnergy = this.MaxEnergy,
                SkillLevels = this.SkillLevels.ToDictionary(x => x.Key, x => x.Value),
                SpecialAbilities = this.SpecialAbilities.ToList(),
            };
        }
    }
}
