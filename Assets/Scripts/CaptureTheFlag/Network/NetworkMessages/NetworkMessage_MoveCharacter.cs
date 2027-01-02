using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Message that a character should walk a path. The clients can remember different things about the world, so it only contains what was planned.
    /// <br/>Everyone then checks each step with the real world while the character walks.
    /// </summary>
    [System.Serializable]
    public class NetworkMessage_MoveCharacter : NetworkMessage_CharacterAction
    {
        public int OriginNodeId;
        public int[] StepNodeIds;
        public float[] StepCosts;

        public NetworkMessage_MoveCharacter(CtfCharacter character, List<PathStep> steps) : base(character)
        {
            OriginNodeId = character.OriginNode.Id;
            StepNodeIds = steps.Select(s => s.Node.Id).ToArray();
            StepCosts = steps.Select(s => s.Cost).ToArray();
        }

        public override CharacterAction CreateAction(CtfCharacter character)
        {
            if (!character.IsInWorld || character.OriginNode.Id != OriginNodeId) return null;

            return new Action_Movement(character, StepNodeIds.Select((id, i) => new PathStep(character.World.GetNode(id, includeRemoved: true), StepCosts[i])).ToList());
        }
    }
}
