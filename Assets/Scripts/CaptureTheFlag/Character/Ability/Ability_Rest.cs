using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Gives the energy regeneration of a turn one more time, for all action points of the turn.
    /// </summary>
    public class Ability_Rest : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character) => new List<Entity>() { null };

        public override string GetUnavailableReason(CtfCharacter character, Entity target) => character.Energy >= character.MaxEnergy ? "Energy is already full" : null;

        public override float GetCost(CtfCharacter character, Entity target, BlockmapNode chosenNode) => character.MaxActionPoints;
        public override float GetEnergyCost(CtfCharacter character, Entity target, BlockmapNode chosenNode) => -Mathf.Min(character.EnergyRegeneration, character.MaxEnergy - character.Energy);

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            callback(); // Everything happens through the cost
        }
    }
}
