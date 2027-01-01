using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to go next to an entity that grows items, or to wait there for enough action points. As soon as we are there, AIRule_TakeGrownItem takes something.
    /// </summary>
    public class AIJob_GoToPlant : AICharacterJob
    {
        public Entity Plant { get; private set; }

        private NavigationPath Path; // Null if we are already there
        public override BlockmapNode TargetNode => Path == null ? Character.OriginNode : Path.Target;

        public override string DevmodeDisplayText => $"{(Path == null ? "Waiting at" : "Going to")} {Plant.Label} --> {TargetNode}";

        public AIJob_GoToPlant(AICharacter c, Entity plant, NavigationPath path) : base(c)
        {
            Plant = plant;
            Path = path;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "we are there";
            if (Character.OriginNode == TargetNode) return true;

            reason = "nothing is left there";
            if (Plant.GetComponent<Comp_GrowsItems>().GetKnownAmount(Player.Actor) == 0) return true;

            reason = "the path is blocked";
            return !Path.CanPass(Character);
        }

        public override void UpdatePath()
        {
            if (Path != null) Path = AICharacter.GetPath(TargetNode) ?? Path;
        }

        public override CharacterAction GetNextAction() => Path == null ? null : AICharacter.GetStepTowards(TargetNode, Path);
    }
}
