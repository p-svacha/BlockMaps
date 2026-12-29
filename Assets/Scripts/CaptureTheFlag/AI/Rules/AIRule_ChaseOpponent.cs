using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Go after the closest visible opponent that can be tagged: in the own territory, or in neutral if they have our flag.
    /// </summary>
    public class AIRule_ChaseOpponent : AIRule
    {
        public override string Label => "Chase opponent";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            CtfCharacter target = c.GetClosestOpponentToChase(out float distance);
            reason = target == null ? $"no opponent can be tagged within {c.ChaseDistance}" : $"{target.LabelCap} can be tagged (distance = {distance})";
            return target == null ? null : new AIJob_ChaseToTagOpponent(c, target);
        }
    }
}
