using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Get away from nearby opponents in their territory.
    /// </summary>
    public class AIRule_Flee : AIRule
    {
        public override string Label => "Flee";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we are not in opponent territory";
            if (!c.Character.IsInOpponentTerritory) return null;

            List<CtfCharacter> threats = c.GetThreats();
            reason = threats.Count == 0 ? "no opponent is close" : $"{string.Join(", ", threats.Select(t => t.LabelCap))} is close";
            return threats.Count == 0 ? null : new AIJob_Flee(c, threats);
        }
    }
}
