using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines a temporary or permanent effect on a character.
    /// <br/>The description should be as short as possible, and empty if there are only skill changes (the UI already lists them).
    /// </summary>
    public class ModifierDef : Def
    {
        /// <summary>
        /// If this is something good or bad for the character. Only used for display.
        /// </summary>
        public Sentiment Sentiment { get; init; } = Sentiment.Good;

        /// <summary>
        /// How many stars get added to or removed from skills. Removing never lowers a skill below SkillDef.MIN_LEVEL_WHEN_LOWERED.
        /// </summary>
        public Dictionary<SkillDef, int> SkillChanges { get; init; } = new();

        /// <summary>
        /// How many action points the character has more or less each turn, which is also their maximum.
        /// </summary>
        public float ActionPointsPerTurnChange { get; init; } = 0f;

        /// <summary>
        /// Something that happens once, every time a character gets this modifier.
        /// </summary>
        public System.Action<CtfCharacter> ImmediateEffect { get; init; } = null;

        /// <summary>
        /// Something that happens when the turns of this modifier run out, but not when it gets removed before.
        /// </summary>
        public System.Action<CtfCharacter> EndEffect { get; init; } = null;

        /// <summary>
        /// If true, the character loses all action points, gets no new ones and can't use any abilities, not even free ones.
        /// </summary>
        public bool PreventsActing { get; init; } = false;

        /// <summary>
        /// If true, nothing happens when the character is on the same tile as an opponent that could be tagged.
        /// </summary>
        public bool PreventsTagging { get; init; } = false;

        /// <summary>
        /// If true, the character can also be tagged in neutral territory, not only in the one of the opponent.
        /// </summary>
        public bool IsTaggableInNeutral { get; init; } = false;

        /// <summary>
        /// How the opponent can see the character. Invisible characters can still be tagged when an opponent ends up on the same tile.
        /// </summary>
        public VisibilityMode VisibilityMode { get; init; } = VisibilityMode.Normal;

        /// <summary>
        /// How the character sees, if it's different from the rest of the world.
        /// </summary>
        public VisionMode? VisionModeOverride { get; init; } = null;

        /// <summary>
        /// If true, the character also sees invisible characters and traps.
        /// </summary>
        public bool SeesInvisible { get; init; } = false;

        /// <summary>
        /// What is attached to the character while having this modifier, either one model or many scattered over the body.
        /// </summary>
        public AttachmentProperties Attachment { get; init; } = null;

        /// <summary>
        /// If true, the attached model has the color of the opponent, for things that belong to them.
        /// </summary>
        public bool AttachmentHasOpponentColor { get; init; } = false;

        public int GetSkillChange(SkillDef skill) => SkillChanges.TryGetValue(skill, out int change) ? change : 0;
    }
}
