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
}
