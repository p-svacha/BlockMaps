using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to go to the position in the own territory where an opponent was last seen.
    /// </summary>
    public class AIJob_SearchOpponentInOwnTerritory : AIJob_MoveToNode
    {
        private CtfCharacter Target;

        public override CtfCharacter TargetCharacter => Target;

        public AIJob_SearchOpponentInOwnTerritory(AICharacter c, CtfCharacter targetCharacter, NavigationPath path) : base(c, path, $"Searching {targetCharacter.LabelCap}")
        {
            Target = targetCharacter;

            // Remove flag that this position should be checked because this job does it
            Player.UnmarkOpponentCharactersLastPositionToBeChecked(targetCharacter);
        }

        public override bool IsFinished(out string reason)
        {
            if (base.IsFinished(out reason)) return true;

            reason = "we see them";
            if (Target.IsVisibleByOpponent) return true;

            reason = "they are in jail";
            return !Target.IsInWorld;
        }
    }
}
