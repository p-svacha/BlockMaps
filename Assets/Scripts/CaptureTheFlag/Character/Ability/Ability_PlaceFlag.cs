using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Gives the own flag a new place after getting it back.
    /// </summary>
    public class Ability_PlaceFlag : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            return character.IsHoldingOwnFlag ? new List<Entity>() { character.CarriedItem } : new List<Entity>();
        }

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            if (!character.IsInOwnTerritory) return "Only in your own territory";
            if (!character.Match.HasSpaceForFlagZone(character.Owner, character.OriginNode)) return "Too close to the border of your territory";
            if (character.OriginNode is WaterNode) return "Not possible in water";
            if (character.ItemsOnNode.Count > 0) return "There is already an item here";
            return null;
        }

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            character.Match.PlaceOwnFlag(character.Owner);
            callback();
        }
    }
}
