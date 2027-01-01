using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A skill describes how good a character is at something, from 0 stars (unable) to 3 stars.
    /// <br/>What each level does is defined in SkillValues.
    /// </summary>
    public class SkillDef : Def
    {
        public const int MAX_LEVEL = 3;
        public const int MIN_LEVEL_WHEN_LOWERED = 1; // Modifiers can't lower a skill any further

        public SkillGroup Group { get; init; } = SkillGroup.General;

        /// <summary>
        /// What a character can do on each level, starting with level 0. Must be short enough for one line in the tooltip.
        /// </summary>
        public List<string> LevelDescriptions { get; init; } = new();

        public override bool Validate()
        {
            if (LevelDescriptions.Count != MAX_LEVEL + 1) ThrowValidationError($"LevelDescriptions must have exactly {MAX_LEVEL + 1} entries.");

            return base.Validate();
        }

        /// <summary>
        /// Returns the text that tells the player that a character needs at least the given level for something.
        /// </summary>
        public string GetRequirementText(int level) => $"Needs {LabelCap} {level}";

        /// <summary>
        /// Returns a text explaining the skill and all its levels, with the given level highlighted.
        /// </summary>
        public string GetDetailsText(int level)
        {
            string text = Description + "\n";
            for (int i = 0; i <= MAX_LEVEL; i++)
            {
                string line = $"{i}: {LevelDescriptions[i]}";
                text += i == level ? $"\n{UiColors.Highlight(line)}" : $"\n{line}";
            }
            return text;
        }
    }

    public enum SkillGroup
    {
        General,
        Movement
    }
}
