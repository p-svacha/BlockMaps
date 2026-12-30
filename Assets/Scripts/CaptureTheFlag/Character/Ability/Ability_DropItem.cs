using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Ability_DropItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            if (character.IsHoldingOwnFlag) return new List<Entity>(); // Can only be placed

            // When standing on another item, they can be swapped instead
            if (character.HeldItem == null || character.ItemsOnNode.Count > 0) return new List<Entity>();

            return new List<Entity>() { character.HeldItem };
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Drop {target.LabelCapWord}";

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            character.DropHeldItem(character.OriginNode);
            callback();
        }
    }
}
