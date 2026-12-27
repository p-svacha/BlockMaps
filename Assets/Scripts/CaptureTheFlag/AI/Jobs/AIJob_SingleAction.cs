using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to do one specific action that is possible right now.
    /// </summary>
    public class AIJob_SingleAction : AICharacterJob
    {
        private CharacterAction Action;
        private string Description;

        /// <summary>
        /// The unfinished job that the character continues with after this action, or null if there is none.
        /// </summary>
        public AICharacterJob InterruptedJob { get; set; }

        public override string DevmodeDisplayText => Description;

        public AIJob_SingleAction(AICharacter c, CharacterAction action, string description) : base(c)
        {
            Action = action;
            Description = description;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "the action is done";
            return true;
        }

        public override CharacterAction GetNextAction() => Action;
    }
}
