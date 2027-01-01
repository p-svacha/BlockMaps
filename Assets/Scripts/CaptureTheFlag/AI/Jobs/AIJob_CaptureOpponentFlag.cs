using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to go to the opponent flag, sometimes with a detour over a random node. As soon as we are there, AIRule_PickUpItemNow picks it up.
    /// </summary>
    public class AIJob_CaptureOpponentFlag : AICharacterJob
    {
        private const float CHANCE_TO_TAKE_DETOUR = 0.3f;
        private const float MIN_DISTANCE_TO_FLAG_FOR_DETOUR = 70; // If a character is closer to the flag than this distance, never take a detour

        private NavigationPath Path;
        private BlockmapNode ViaNode; // Null if there is no detour (anymore)
        private BlockmapNode FlagNode;
        public override BlockmapNode TargetNode => ViaNode != null ? ViaNode : FlagNode;

        public override string DevmodeDisplayText => "Capturing flag" + (ViaNode == null ? "" : $" via {ViaNode}");

        public AIJob_CaptureOpponentFlag(AICharacter c, NavigationPath pathToFlag) : base(c)
        {
            Path = pathToFlag;
            FlagNode = pathToFlag.Target;

            // Chance to take a detour
            if (pathToFlag.GetCost(Character) >= MIN_DISTANCE_TO_FLAG_FOR_DETOUR && Random.value < CHANCE_TO_TAKE_DETOUR)
            {
                NavigationPath pathToViaNode = AICharacter.GetPathToRandomNode(Player.World.GetAllNodes());
                if (pathToViaNode != null)
                {
                    Path = pathToViaNode;
                    ViaNode = pathToViaNode.Target;
                }
            }
        }

        public override bool IsFinished(out string reason)
        {
            reason = "the flag is not there anymore";
            if (AICharacter.OpponentFlagNode != FlagNode) return true;

            reason = "the path is blocked";
            return Path == null || !Path.CanPass(Character);
        }

        public override void UpdatePath() => Path = AICharacter.GetPath(TargetNode) ?? Path;

        public override CharacterAction GetNextAction()
        {
            // Detour is done => go to flag
            if (ViaNode != null && AICharacter.IsOnOrNear(ViaNode))
            {
                ViaNode = null;
                Path = AICharacter.GetPath(TargetNode);
            }

            return AICharacter.GetStepTowards(TargetNode, Path);
        }
    }
}
