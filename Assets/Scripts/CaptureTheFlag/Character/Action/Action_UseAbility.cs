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
        /// The node, entity or wall the player chose for this ability. Needs to be set before performing it if NeedsChoice is true. The cost can depend on it.
        /// </summary>
        public IVisionTarget Choice
        {
            get => choice;
            set
            {
                choice = value;
                UpdateCost();
            }
        }
        private IVisionTarget choice;
        public bool NeedsChoice => GetChoices(onlyVisible: true) != null;

        public string Label { get; private set; }
        public string Description { get; private set; }
        public Sprite Icon { get; private set; }
        public List<Entity> ShownEntities { get; private set; }

        private float energyCost;
        public override float EnergyCost => energyCost;

        private BlockmapNode targetNode;
        public override BlockmapNode TargetNode => targetNode;

        public Action_UseAbility(CtfCharacter c, AbilityDef def, Entity target) : base(c, def.Ability.GetCost(c, target, choice: null))
        {
            Def = def;
            Target = target;
            Label = def.Ability.GetLabel(c, target);
            Description = def.Ability.GetDescription(c, target);
            Icon = def.Ability.GetIcon(c, target);
            ShownEntities = def.Ability.GetShownEntities(c, target);
            targetNode = def.Ability.GetTargetNode(c, target);
            UpdateCost();
        }

        private void UpdateCost()
        {
            Cost = Def.Ability.GetCost(Character, Target, Choice);
            energyCost = Def.Ability.GetEnergyCost(Character, Target, Choice);
        }

        /// <summary>
        /// Returns everything that can be chosen right now, see Ability.GetChoices().
        /// </summary>
        public HashSet<IVisionTarget> GetChoices(bool onlyVisible) => Def.Ability.GetChoices(Character, Target, onlyVisible);

        public override string GetUnavailableReason()
        {
            if (!Character.IsInAction)
            {
                // Interaction skill
                InteractionCategory requiredInteraction = Def.Ability.GetRequiredInteraction(Character, Target);
                if (Character.InteractionSkill < requiredInteraction) return SkillDefOf.Interaction.GetRequirementText((int)requiredInteraction);

                // Cooldown
                int cooldown = Character.GetCooldown(Def);
                if (cooldown > 0) return $"Can be used again in {cooldown} {(cooldown == 1 ? "turn" : "turns")}";

                // Ability-specific
                string reason = Def.Ability.GetUnavailableReason(Character, Target);
                if (reason != null) return reason;
            }

            return base.GetUnavailableReason();
        }

        /// <summary>
        /// Returns the reason why the player can't start this action, or null if they can. Includes what depends on what they see, see Ability.GetUnavailableReasonForPlayer().
        /// </summary>
        public string GetUnavailableReasonForPlayer() => GetUnavailableReason() ?? Def.Ability.GetUnavailableReasonForPlayer(Character, Target);
        public bool CanPlayerStartNow() => GetUnavailableReasonForPlayer() == null;

        protected override void OnStartPerform()
        {
            Character.StartCooldown(Def);
            PayCost(); // Before the effect, because that can give or take action points too
            Def.Ability.Perform(Character, Target, Choice, callback: EndAction);
        }

        public override void DoPause() => Def.Ability.Pause(Character);
        public override void DoUnpause() => Def.Ability.Unpause(Character);

        public override NetworkMessage_CharacterAction GetNetworkAction()
        {
            return new NetworkMessage_UseAbility(this);
        }
    }
}
