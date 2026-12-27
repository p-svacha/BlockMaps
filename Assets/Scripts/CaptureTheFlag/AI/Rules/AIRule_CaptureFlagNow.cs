using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Capturing the flag wins the game, so always do that if it is possible this turn.
    /// </summary>
    public class AIRule_CaptureFlagNow : AIRule
    {
        public override string Label => "Capture flag now";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            Action_Movement move = c.GetCaptureFlagMove();
            reason = move == null ? "the flag can't be reached this turn" : "the flag can be reached this turn";
            return move == null ? null : new AIJob_SingleAction(c, move, "Capturing flag now");
        }
    }
}
