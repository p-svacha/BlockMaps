using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Regain stamina if there is nothing urgent.
    /// </summary>
    public class AIRule_Rest : AIRule
    {
        public override string Label => "Rest";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = c.WantsToRest ? "stamina is low" : "we don't want to rest this turn";
            return c.WantsToRest ? new AIJob_Rest(c) : null;
        }
    }
}
