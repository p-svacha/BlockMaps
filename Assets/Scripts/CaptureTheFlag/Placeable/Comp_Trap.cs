using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Makes an entity a trap that goes off as soon as a character of another actor walks onto it.
    /// </summary>
    public class Comp_Trap : EntityComp
    {
        private CompProperties_Trap Props => (CompProperties_Trap)props;

        public override void OnEntityEntered(MovingEntity enteringEntity)
        {
            if (enteringEntity is CtfCharacter character && character.Actor != entity.Actor) Trigger(character);
        }

        private void Trigger(CtfCharacter victim)
        {
            // Stop first, so that the effect doesn't change the cost of the distance already walked
            victim.MovementComp.Stop();

            // Stopping on the same node as an opponent can already have sent the victim to jail
            if (!victim.IsInJail)
            {
                // The owner of the trap now knows where the victim is, even if they can't see them. If they go to jail, this is forgotten again.
                victim.UpdateLastSeenInformationFor(entity.Actor, evenIfHidden: true);
                victim.UpdateVisibility();
                victim.Match.OnTrapTriggered(entity, victim);

                foreach (KeyValuePair<ModifierDef, int> modifier in Props.GivenModifiers) victim.AddModifier(modifier.Key, modifier.Value);
            }

            entity.RemoveLastSeenInformationFor(victim.Actor); // If they knew about the trap, they know that it is gone now
            World.MarkEntityToBeRemovedThisTick(entity, updateWorld: false); // Nothing around it depends on a trap
        }
    }
}
