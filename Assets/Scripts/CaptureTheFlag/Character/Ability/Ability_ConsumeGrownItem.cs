using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Consumes an item directly from the entity it grows on, also while carrying something else.
    /// </summary>
    public class Ability_ConsumeGrownItem : Ability_TakeGrownItem
    {
        public override string GetLabel(CtfCharacter character, Entity target) => $"Consume {GetPlant(target).Item.LabelCapWord} from {target.LabelCapWord}";

        protected override void OnItemTaken(CtfCharacter character, EntityDef itemDef, GrownItem item, Vector3 position, System.Action callback)
        {
            character.ConsumeItem(itemDef, item.VariantIndex, position, isGrowing: true, callback);
        }
    }
}
