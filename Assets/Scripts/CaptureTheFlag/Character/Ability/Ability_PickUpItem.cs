using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Ability_PickUpItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            return character.ItemsToPickUp.Where(i => character.GetItem(i.Slot) == null).ToList<Entity>();
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Pick up {target.LabelCapWord}";
        public override InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => SkillValues.INTERACTION_ITEM_SLOT[((CtfItem)target).Slot];

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            character.World.AddToInventory(target, character, updateWorld: false);
            callback();
        }
    }
}
