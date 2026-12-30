using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Ability_DropItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            if (character.ItemsOnNode.Count > 0) return new List<Entity>(); // Items never lie on top of each other

            return character.Inventory.Where(i => i != character.Owner.Flag).ToList(); // The own flag can only be placed
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Drop {target.LabelCapWord}";

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            character.DropItem((CtfItem)target, character.OriginNode);
            callback();
        }
    }
}
