using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// A short-term, specific task an AI character will pursue or try to achieve.
    /// <br/>A job only knows how to do its task and when it is finished. Which job a character has gets decided by the AIRules.
    /// </summary>
    public abstract class AICharacterJob
    {
        public AICharacter AICharacter { get; private set; }
        public CtfCharacter Character => AICharacter.Character;
        public AIPlayer Player => AICharacter.Player;
        public Player Opponent => Player.Opponent;

        /// <summary>
        /// The rule that this job comes from.
        /// </summary>
        public AIRule Rule { get; set; }

        /// <summary>
        /// Why the rule gave this job, and what the character did before. Only used for display.
        /// </summary>
        public string Reason { get; set; }
        public string PreviousJobText { get; set; }

        public abstract string DevmodeDisplayText { get; }

        /// <summary>
        /// Where the character is going with this job, or null if that's not a specific node.
        /// </summary>
        public virtual BlockmapNode TargetNode => null;

        /// <summary>
        /// The opponent that the character is after with this job, or null if there is none.
        /// </summary>
        public virtual CtfCharacter TargetCharacter => null;

        public AICharacterJob(AICharacter c)
        {
            AICharacter = c;
        }

        /// <summary>
        /// Gets called before a character with this job decides for the first time in a turn.
        /// </summary>
        public virtual void OnCharacterStartsTurn() { }

        /// <summary>
        /// Gets called when the character continues this job after doing something else, because there can be a better way to the target now.
        /// </summary>
        public virtual void UpdatePath() { }

        /// <summary>
        /// Returns if this job is done or no longer possible. Gets checked before each action.
        /// </summary>
        public abstract bool IsFinished(out string reason);

        /// <summary>
        /// Returns the next action the character with this job will do this turn.
        /// <br/>Can return null if no further action should be taken by the character this turn.
        /// </summary>
        public abstract CharacterAction GetNextAction();
    }
}
