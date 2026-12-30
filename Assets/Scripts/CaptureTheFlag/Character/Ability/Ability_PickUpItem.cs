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
            if (character.HeldItem != null) return new List<Entity>();

            return character.ItemsToPickUp.ToList<Entity>();
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Pick up {target.LabelCapWord}";

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            character.World.AddToInventory(target, character, updateWorld: false);
            callback();
        }
    }
}
