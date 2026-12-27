using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Tag an opponent that can be reached this turn. The AIPlayer lets characters with this rule act first.
    /// </summary>
    public class AIRule_TagNow : AIRule
    {
        public override string Label => "Tag now";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            Action_Movement move = c.GetTagMove(out CtfCharacter target);
            reason = move == null ? "no opponent can be tagged this turn" : $"{target.LabelCap} can be tagged this turn";
            return move == null ? null : new AIJob_SingleAction(c, move, $"Tagging {target.LabelCap}");
        }
    }
}
