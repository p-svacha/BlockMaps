using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to bring the own flag to a node and place it there. If the time runs out on the way, it gets placed automatically.
    /// </summary>
    public class AIJob_PlaceOwnFlag : AIJob_MoveToNode
    {
        public AIJob_PlaceOwnFlag(AICharacter c, NavigationPath path) : base(c, path, "Placing own flag") { }

        public override bool IsFinished(out string reason)
        {
            reason = "we don't hold the flag anymore";
            if (!Character.IsHoldingOwnFlag) return true;

            reason = "the path is blocked";
            return !Path.CanPass(Character);
        }

        public override CharacterAction GetNextAction()
        {
            if (Character.OriginNode != TargetNode) return base.GetNextAction();
            return Character.ShownAbilities.FirstOrDefault(a => a.Def == AbilityDefOf.PlaceFlag && a.CanPerformNow());
        }
    }
}
