using BlockmapFramework;
using CaptureTheFlag.Network;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A single use of an ability by a character, on a specific target if the ability needs one.
    /// </summary>
    public class Action_UseAbility : CharacterAction
    {
        public AbilityDef Def { get; private set; }

        /// <summary>
        /// The entity this ability is used on. Null for abilities that don't need a target.
        /// </summary>
        public Entity Target { get; private set; }
        public int TargetId => Target == null ? -1 : Target.Id;

        /// <summary>
        /// The node the player chose for this ability. Needs to be set before performing it if NeedsChosenNode is true.
        /// </summary>
        public BlockmapNode ChosenNode { get; set; }
        public bool NeedsChosenNode => Def.Ability.GetChoosableNodes(Character, Target) != null;

        public string Label { get; private set; }
        public Sprite Icon { get; private set; }

        private float staminaCost;
        public override float StaminaCost => staminaCost;

        private BlockmapNode targetNode;
        public override BlockmapNode TargetNode => targetNode;

        public Action_UseAbility(CtfCharacter c, AbilityDef def, Entity target) : base(c, def.Ability.GetCost(c, target))
        {
            Def = def;
            Target = target;
            Label = def.Ability.GetLabel(c, target);
            Icon = def.Ability.GetIcon(c, target);
            staminaCost = def.Ability.GetStaminaCost(c, target);
            targetNode = def.Ability.GetTargetNode(c, target);
        }

        public override string GetUnavailableReason()
        {
            if (!Character.IsInAction)
            {
                // Interaction skill
                int requiredInteraction = Def.Ability.GetRequiredInteraction(Character, Target);
                if (Character.GetSkillLevel(SkillDefOf.Interaction) < requiredInteraction) return $"Needs {SkillDefOf.Interaction.LabelCap} {requiredInteraction}";

                // Ability-specific
                string reason = Def.Ability.GetUnavailableReason(Character, Target);
                if (reason != null) return reason;
            }

            return base.GetUnavailableReason();
        }

        protected override void OnStartPerform()
        {
            Def.Ability.Perform(Character, Target, ChosenNode, callback: EndAction);
        }

        public override void DoPause() => Def.Ability.Pause(Character);
        public override void DoUnpause() => Def.Ability.Unpause(Character);

        public override NetworkMessage_CharacterAction GetNetworkAction()
        {
            return new NetworkMessage_CharacterAction("CharacterAction_UseAbility", Character.Id, TargetId, Def.DefName);
        }
    }
}
