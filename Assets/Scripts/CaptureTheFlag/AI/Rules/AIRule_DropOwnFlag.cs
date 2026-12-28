using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Don't keep the own flag after getting it back, else the opponent has no chance to get it.
    /// </summary>
    public class AIRule_DropOwnFlag : AIRule
    {
        public override string Label => "Drop own flag";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we don't hold it";
            if (!c.Character.IsHoldingOwnFlag) return null;

            Action_UseAbility action = c.Character.ShownAbilities.FirstOrDefault(a => a.Def == AbilityDefOf.DropItem && a.CanPerformNow());
            reason = action == null ? "there is already an item here" : "we hold it";
            return action == null ? null : new AIJob_SingleAction(c, action, action.Label);
        }
    }
}
