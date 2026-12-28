using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Message that a character should move along a path.
    /// </summary>
    [System.Serializable]
    public class NetworkMessage_MoveCharacter : NetworkMessage_CharacterAction
    {
        public int[] PathNodeIds; // Including the origin and target node

        public NetworkMessage_MoveCharacter(CtfCharacter character, NavigationPath path) : base(character)
        {
            PathNodeIds = path.Nodes.Select(n => n.Id).ToArray();
        }

        public override CharacterAction CreateAction(CtfCharacter character)
        {
            if (!character.IsInWorld || character.OriginNode.Id != PathNodeIds[0]) return null;

            NavigationPath path = new NavigationPath(character.OriginNode);
            float cost = 0f;
            for (int i = 1; i < PathNodeIds.Length; i++)
            {
                // Take the cheapest way to the next node
                Transition transition = path.Target.Transitions.Where(t => t.To.Id == PathNodeIds[i] && t.CanPass(character)).OrderBy(t => t.GetMovementCost(character)).FirstOrDefault();
                if (transition == null) return null;

                path.AddTransition(transition);
                cost += transition.GetMovementCost(character);
            }
            return new Action_Movement(character, path, cost);
        }
    }
}
