using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Drops a held item and picks up another one for the same slot.
    /// </summary>
    public class Ability_SwapItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            return character.ItemsToPickUp.Where(i => GetHeldItem(character, i) != null && GetHeldItem(character, i) != character.Owner.Flag).ToList<Entity>(); // The own flag can only be placed
        }

        /// <summary>
        /// Returns the item that gets dropped for the target.
        /// </summary>
        private CtfItem GetHeldItem(CtfCharacter character, Entity target) => character.GetItem(((CtfItem)target).Slot);

        public override string GetLabel(CtfCharacter character, Entity target) => $"Swap {GetHeldItem(character, target).LabelCapWord} for {target.LabelCapWord}";
        public override List<Entity> GetShownEntities(CtfCharacter character, Entity target) => new List<Entity>() { GetHeldItem(character, target), target };
        public override InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => SkillValues.INTERACTION_ITEM_SLOT[((CtfItem)target).Slot];

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            character.DropItem(GetHeldItem(character, target), character.OriginNode);
            character.World.AddToInventory(target, character, updateWorld: false);
            callback();
        }
    }
}
