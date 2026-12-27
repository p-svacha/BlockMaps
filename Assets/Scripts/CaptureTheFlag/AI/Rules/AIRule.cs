using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// A reason for an AI character to start a job. There is only one instance of each rule for all characters, so it can't store anything about them.
    /// <br/>What the character then exactly does is up to the job.
    /// </summary>
    public abstract class AIRule
    {
        public abstract string Label { get; }

        /// <summary>
        /// The role that this rule is for, or null if it's for all characters.
        /// </summary>
        public virtual AICharacterRole? Role => null;

        /// <summary>
        /// Returns a new job if this rule fits for the given character right now, else null.
        /// <br/>The reason explains in both cases why, continuing the sentence "... because ...".
        /// </summary>
        public abstract AICharacterJob GetJob(AICharacter c, out string reason);
    }
}
