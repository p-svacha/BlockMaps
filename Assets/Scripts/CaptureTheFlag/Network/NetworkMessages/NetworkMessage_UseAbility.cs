using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Message that a character should use an ability.
    /// </summary>
    [System.Serializable]
    public class NetworkMessage_UseAbility : NetworkMessage_CharacterAction
    {
        private const int NONE = -1;

        public string AbilityDefName;
        public int TargetId;
        public int ChosenNodeId;

        public NetworkMessage_UseAbility(Action_UseAbility action) : base(action.Character)
        {
            AbilityDefName = action.Def.DefName;
            TargetId = action.Target == null ? NONE : action.Target.Id;
            ChosenNodeId = action.ChosenNode == null ? NONE : action.ChosenNode.Id;
        }

        public override CharacterAction CreateAction(CtfCharacter character)
        {
            AbilityDef def = DefDatabase<AbilityDef>.GetNamed(AbilityDefName);
            List<Entity> targets = character.GetAbilityTargets(def).Where(t => (t == null ? NONE : t.Id) == TargetId).ToList();
            if (targets.Count == 0) return null;

            BlockmapNode chosenNode = ChosenNodeId == NONE ? null : character.World.GetNode(ChosenNodeId);
            if (chosenNode != null && !def.Ability.GetChoosableNodes(character, targets[0], onlyVisible: false).Contains(chosenNode)) return null;

            return new Action_UseAbility(character, def, targets[0]) { ChosenNode = chosenNode };
        }
    }
}
