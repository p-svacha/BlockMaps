using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Ability_ConsumeItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            if (character.HeldItem == null || character.HeldItem.Category != ItemCategoryDefOf.Consumable) return new List<Entity>();

            return new List<Entity>() { character.HeldItem };
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Consume {target.Label}";

        public override void Perform(CtfCharacter character, Entity target, System.Action callback)
        {
            ((CtfItem)target).TriggerConsumeEffect();
            character.World.RemoveEntity(target, updateWorld: false);
            callback();
        }
    }
}
