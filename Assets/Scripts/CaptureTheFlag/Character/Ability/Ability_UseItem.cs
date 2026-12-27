using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Triggers the effect of the held item, which is gone afterwards. Passive items can't be used.
    /// </summary>
    public class Ability_UseItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            if (character.HeldItem == null || character.HeldItem.Category == ItemCategoryDefOf.Passive) return new List<Entity>();

            return new List<Entity>() { character.HeldItem };
        }

        public override string GetLabel(CtfCharacter character, Entity target) => IsConsumable(target) ? $"Consume {target.Label}" : $"Use {target.Label}";
        public override Sprite GetIcon(CtfCharacter character, Entity target) => IsConsumable(target) ? Def.UiSprite : target.UiSprite;
        public override float GetCost(CtfCharacter character, Entity target) => ((CtfItem)target).ItemComp.UseCost;
        public override int GetRequiredInteraction(CtfCharacter character, Entity target) => ((CtfItem)target).Category.RequiredInteraction;

        private bool IsConsumable(Entity item) => ((CtfItem)item).Category == ItemCategoryDefOf.Consumable;

        public override void Perform(CtfCharacter character, Entity target, System.Action callback)
        {
            ((CtfItem)target).TriggerUseEffect();
            character.World.RemoveEntity(target, updateWorld: false);
            callback();
        }
    }
}
