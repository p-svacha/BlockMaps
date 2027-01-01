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
        public string ChoiceType; // Ids are only unique within a type
        public int ChoiceId;

        public NetworkMessage_UseAbility(Action_UseAbility action) : base(action.Character)
        {
            AbilityDefName = action.Def.DefName;
            TargetId = action.Target == null ? NONE : action.Target.Id;
            ChoiceType = GetChoiceType(action.Choice);
            ChoiceId = action.Choice == null ? NONE : action.Choice.Id;
        }

        public override CharacterAction CreateAction(CtfCharacter character)
        {
            AbilityDef def = DefDatabase<AbilityDef>.GetNamed(AbilityDefName);
            List<Entity> targets = character.GetAbilityTargets(def).Where(t => (t == null ? NONE : t.Id) == TargetId).ToList();
            if (targets.Count == 0) return null;

            Action_UseAbility action = new Action_UseAbility(character, def, targets[0]);
            if (ChoiceId != NONE)
            {
                action.Choice = action.GetChoices(onlyVisible: false)?.FirstOrDefault(c => c.Id == ChoiceId && GetChoiceType(c) == ChoiceType);
                if (action.Choice == null) return null;
            }
            return action;
        }

        private static string GetChoiceType(IVisionTarget choice)
        {
            if (choice == null) return "";
            if (choice is BlockmapNode) return "Node";
            if (choice is Entity) return "Entity";
            if (choice is Wall) return "Wall";
            throw new System.Exception($"{choice} can't be chosen for an ability.");
        }
    }
}
