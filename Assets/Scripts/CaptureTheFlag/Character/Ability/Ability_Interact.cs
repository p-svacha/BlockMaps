using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Changes the state of a nearby interactable entity, like opening a door. What the player sees always comes from the entity, so that it is clear what they interact with.
    /// </summary>
    public class Ability_Interact : Ability
    {
        private const float MAX_DISTANCE = 2f;

        public override List<Entity> GetTargets(CtfCharacter character)
        {
            return character.World.GetNearbyEntities(character.WorldPosition, MAX_DISTANCE).Where(e => e.Interactable != null && e.IsExploredBy(character.Actor)).ToList();
        }

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            if (target.Interactable.IsChanging) return "Someone is already using it";

            return null;
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"{GetInteractionLabel(target)} {target.Label}".CapitalizeFirst();
        public override string GetDescription(CtfCharacter character, Entity target) => $"{GetInteractionLabel(target)} this {target.Label}.".CapitalizeFirst();
        public override Sprite GetIcon(CtfCharacter character, Entity target) => target.Interactable.Props.Icon;
        public override float GetCost(CtfCharacter character, Entity target, BlockmapNode chosenNode) => target.Interactable.Props.Cost;
        public override InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => target.Interactable.Props.RequiredSkill;

        private string GetInteractionLabel(Entity target) => target.Interactable.Props.States[target.Interactable.NextStateIndex].InteractionLabel;

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            target.Interactable.ChangeState(target.Interactable.NextStateIndex, callback);
        }
    }
}
