using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to run to a node that can be reached this turn, and stay there until the turn is over.
    /// </summary>
    public class AIJob_MakeARun : AIJob_MoveToNode
    {
        private bool IsTurnOver;

        public AIJob_MakeARun(AICharacter c, NavigationPath path) : base(c, path, "Making a run") { }

        public override void OnCharacterStartsTurn()
        {
            IsTurnOver = true;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "the turn is over";
            return IsTurnOver;
        }
    }
}
