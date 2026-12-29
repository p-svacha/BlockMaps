using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Ability_UseDoor : Ability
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

        public override string GetLabel(CtfCharacter character, Entity target) => $"{target.Interactable.Props.States[target.Interactable.NextStateIndex].InteractionLabel} {target.Label}".CapitalizeFirst();
        public override float GetCost(CtfCharacter character, Entity target) => target.Interactable.Props.Cost;
        public override InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => target.Interactable.Props.RequiredSkill;

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            target.Interactable.ChangeState(target.Interactable.NextStateIndex, callback);
        }
    }
}
