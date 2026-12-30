using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Drops the held item and picks up another one in its place.
    /// </summary>
    public class Ability_SwapItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            if (character.HeldItem == null || character.IsHoldingOwnFlag) return new List<Entity>();

            return character.ItemsToPickUp.ToList<Entity>();
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Swap {character.HeldItem.LabelCapWord} for {target.LabelCapWord}";

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            character.DropHeldItem(character.OriginNode);
            character.World.AddToInventory(target, character, updateWorld: false);
            callback();
        }
    }
}
