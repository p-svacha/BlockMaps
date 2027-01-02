using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Gives the character a random new item for the carry slot.
    /// </summary>
    public class Ability_Scavenge : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character) => new List<Entity>() { null };

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            if (!character.IsInOpponentTerritory) return "Only in enemy territory";
            if (character.CarriedItem != null) return "Already carrying something";
            return null;
        }

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            EntityDef itemDef = character.Match.ChooseRandomly(() => ItemDefs.GetRandomItem(ItemSlot.Carry));
            character.TakeItem(character.Match.CreateItem(itemDef, character.OriginNode), ItemOrigin.Held(character), callback);
        }
    }
}
