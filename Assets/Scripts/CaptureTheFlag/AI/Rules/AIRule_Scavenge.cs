using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Search for an item in opponent territory as long as nobody is close.
    /// </summary>
    public class AIRule_Scavenge : AIRule
    {
        public override string Label => "Scavenge";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we can't scavenge";
            Action_UseAbility action = c.Character.ShownAbilities.FirstOrDefault(a => a.Def == AbilityDefOf.Scavenge);
            if (action == null) return null;

            reason = action.GetUnavailableReason();
            if (reason != null) return null;

            reason = "we don't want to scavenge this turn";
            if (!c.WantsToScavenge) return null;

            reason = "an opponent is close";
            if (c.GetThreats().Count > 0) return null;

            reason = "nobody is close";
            return new AIJob_SingleAction(c, action, action.Label);
        }
    }
}
