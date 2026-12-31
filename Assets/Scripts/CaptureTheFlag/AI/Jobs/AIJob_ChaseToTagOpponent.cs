using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to chase an opponent character in order to tag them.
    /// </summary>
    public class AIJob_ChaseToTagOpponent : AICharacterJob
    {
        private CtfCharacter Target;
        private bool HasLostTarget;

        public override CtfCharacter TargetCharacter => Target;
        public override string DevmodeDisplayText => $"Chasing {Target.LabelCap}";

        public AIJob_ChaseToTagOpponent(AICharacter c, CtfCharacter target) : base(c)
        {
            Target = target;
        }

        public override void OnCharacterStartsTurn()
        {
            // Only at the beginning of the turn, stop chasing if opponent is no longer visible
            if (!Target.IsVisibleByOpponent) HasLostTarget = true;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "they moved out of vision";
            if (HasLostTarget) return true;

            reason = "they are in jail";
            if (!Target.IsInWorld) return true;

            reason = "they can't be tagged there";
            if (!Target.CanBeTagged) return true;

            reason = "we can't go where they are";
            if (!Target.Node.IsPassable(Character)) return true;

            reason = "someone else is closer";
            CtfCharacter closestOpponent = AICharacter.GetClosestOpponentToChase(out _);
            return closestOpponent != null && closestOpponent != Target;
        }

        public override CharacterAction GetNextAction() => AICharacter.GetStepTowards(Target.OriginNode);
    }
}
