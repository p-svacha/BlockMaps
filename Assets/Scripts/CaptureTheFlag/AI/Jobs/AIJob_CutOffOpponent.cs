using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to go to a node on the guessed way of an opponent and wait for them there. The node gets chosen anew every turn, because the opponent moves too.
    /// </summary>
    public class AIJob_CutOffOpponent : AIJob_MoveToNode
    {
        private CtfCharacter Target;
        private bool WasTargetVisible; // When the node was chosen
        private bool IsTurnOver;

        public override CtfCharacter TargetCharacter => Target;

        public AIJob_CutOffOpponent(AICharacter c, NavigationPath path, CtfCharacter target) : base(c, path, $"Cutting off {target.LabelCap}")
        {
            Target = target;
            WasTargetVisible = target.IsVisibleByOpponent;
        }

        public override void OnCharacterStartsTurn()
        {
            IsTurnOver = true;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "the turn is over";
            if (IsTurnOver) return true;

            reason = "they are in jail";
            if (!Target.IsInWorld) return true;

            reason = "we see them again";
            if (!WasTargetVisible && Target.IsVisibleByOpponent) return true;

            reason = "the path is blocked";
            return Character.OriginNode != TargetNode && !Path.CanPass(Character);
        }

        public override CharacterAction GetNextAction()
        {
            if (Character.OriginNode == TargetNode) return AICharacter.GetRestAction(); // Wait
            return base.GetNextAction();
        }
    }
}
