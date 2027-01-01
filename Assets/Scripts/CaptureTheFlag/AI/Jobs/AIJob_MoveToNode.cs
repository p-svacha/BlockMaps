using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to go to a specific node.
    /// </summary>
    public class AIJob_MoveToNode : AICharacterJob
    {
        protected NavigationPath Path;
        private string Description;

        public override BlockmapNode TargetNode => Path.Target;
        public override string DevmodeDisplayText => $"{Description} --> {TargetNode}";

        public AIJob_MoveToNode(AICharacter c, NavigationPath path, string description) : base(c)
        {
            Path = path;
            Description = description;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "the target is reached";
            if (AICharacter.IsOnOrNear(TargetNode)) return true;

            reason = "the path is blocked";
            return !Path.CanPass(Character);
        }

        public override void UpdatePath() => Path = AICharacter.GetPath(TargetNode) ?? Path;

        public override CharacterAction GetNextAction() => AICharacter.GetStepTowards(TargetNode, Path);
    }
}
