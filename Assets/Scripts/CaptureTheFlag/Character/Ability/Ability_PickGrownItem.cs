using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Takes an item from the entity it grows on and carries it.
    /// </summary>
    public class Ability_PickGrownItem : Ability_TakeGrownItem
    {
        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            if (character.CarriedItem != null) return "Already carrying something";
            return base.GetUnavailableReason(character, target);
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Pick {GetPlant(target).Item.LabelCapWord}";

        protected override void OnItemTaken(CtfCharacter character, EntityDef itemDef, GrownItem item, ItemOrigin origin, System.Action callback)
        {
            character.TakeItem(character.Match.CreateItem(itemDef, character.OriginNode, item.VariantIndex), origin, callback);
        }
    }
}
