using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Ability_UseDoor : Ability
    {
        private const float MAX_DISTANCE = 2f;

        public override List<Entity> GetTargets(CtfCharacter character)
        {
            return character.World.GetNearbyEntities(character.WorldPosition, MAX_DISTANCE).Where(e => e is Door && e.IsExploredBy(character.Actor)).ToList();
        }

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            if (((Door)target).IsRotating) return "Someone is already using it";

            return null;
        }

        public override string GetLabel(CtfCharacter character, Entity target) => ((Door)target).IsOpen ? "Close door" : "Open door";

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            ((Door)target).Toggle(callback);
        }
    }
}
