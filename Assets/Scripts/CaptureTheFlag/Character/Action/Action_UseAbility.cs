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

        /// <summary>
        /// The node the player chose for this ability. Needs to be set before performing it if NeedsChosenNode is true. The cost can depend on it.
        /// </summary>
        public BlockmapNode ChosenNode
        {
            get => chosenNode;
            set
            {
                chosenNode = value;
                UpdateCost();
            }
        }
        private BlockmapNode chosenNode;
        public bool NeedsChosenNode => Def.Ability.GetChoosableNodes(Character, Target, onlyVisible: true) != null;

        public string Label { get; private set; }
        public string Description { get; private set; }
        public Sprite Icon { get; private set; }

        private float energyCost;
        public override float EnergyCost => energyCost;

        private BlockmapNode targetNode;
        public override BlockmapNode TargetNode => targetNode;

        public Action_UseAbility(CtfCharacter c, AbilityDef def, Entity target) : base(c, def.Ability.GetCost(c, target, chosenNode: null))
        {
            Def = def;
            Target = target;
            Label = def.Ability.GetLabel(c, target);
            Description = def.Ability.GetDescription(c, target);
            Icon = def.Ability.GetIcon(c, target);
            targetNode = def.Ability.GetTargetNode(c, target);
            UpdateCost();
        }

        private void UpdateCost()
        {
            Cost = Def.Ability.GetCost(Character, Target, ChosenNode);
            energyCost = Def.Ability.GetEnergyCost(Character, Target, ChosenNode);
        }

        public override string GetUnavailableReason()
        {
            if (!Character.IsInAction)
            {
                // Interaction skill
                InteractionCategory requiredInteraction = Def.Ability.GetRequiredInteraction(Character, Target);
                if (Character.InteractionSkill < requiredInteraction) return $"Needs {SkillDefOf.Interaction.LabelCap} {(int)requiredInteraction}";

                // Cooldown
                if (Def.CooldownModifier != null && Character.HasModifier(Def.CooldownModifier))
                {
                    int turnsLeft = Character.GetModifier(Def.CooldownModifier).TurnsLeft;
                    return $"Can be used again in {turnsLeft} {(turnsLeft == 1 ? "turn" : "turns")}";
                }

                // Ability-specific
                string reason = Def.Ability.GetUnavailableReason(Character, Target);
                if (reason != null) return reason;
            }

            return base.GetUnavailableReason();
        }

        protected override void OnStartPerform()
        {
            if (Def.CooldownModifier != null) Character.AddModifier(Def.CooldownModifier, Def.CooldownTurns);
            Def.Ability.Perform(Character, Target, ChosenNode, callback: EndAction);
        }

        public override void DoPause() => Def.Ability.Pause(Character);
        public override void DoUnpause() => Def.Ability.Unpause(Character);

        public override NetworkMessage_CharacterAction GetNetworkAction()
        {
            return new NetworkMessage_UseAbility(this);
        }
    }
}
