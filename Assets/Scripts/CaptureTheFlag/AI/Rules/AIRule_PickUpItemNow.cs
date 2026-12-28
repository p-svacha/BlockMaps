using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Pick up an item we are standing on, no matter why we came here. It's free, so there is no reason not to.
    /// </summary>
    public class AIRule_PickUpItemNow : AIRule
    {
        public override string Label => "Pick up item now";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            Action_UseAbility action = c.GetPickUpAction();
            reason = action == null ? "there is no item here that we can pick up" : $"we are standing on the {action.Target.Label}";
            return action == null ? null : new AIJob_SingleAction(c, action, action.Label);
        }
    }
}
