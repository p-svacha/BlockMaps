using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to carry the opponent flag to neutral. The way gets chosen anew every turn, because opponents move too.
    /// </summary>
    public class AIJob_BringFlagHome : AIJob_MoveToNode
    {
        private bool IsTurnOver;

        public AIJob_BringFlagHome(AICharacter c, NavigationPath path) : base(c, path, "Bringing flag home") { }

        public override void OnCharacterStartsTurn()
        {
            IsTurnOver = true;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "the turn is over";
            if (IsTurnOver) return true;

            reason = "we don't carry the flag anymore";
            if (!Character.IsCarryingOpponentFlag) return true;

            reason = "the path is blocked";
            return !Path.CanPass(Character);
        }

        public override CharacterAction GetNextAction()
        {
            // Directly go to neutral if we can reach it this turn
            Action_Movement winningMove = Character.PossibleMoves.Values.Where(m => !Opponent.Territory.ContainsNode(m.Target)).OrderBy(m => m.Cost).FirstOrDefault(m => m.CanPerformNow());
            return winningMove ?? base.GetNextAction();
        }
    }
}
