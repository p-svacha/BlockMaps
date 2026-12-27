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
            if (!victim.IsInJail) ApplyEffect(victim);

            World.MarkEntityToBeRemovedThisTick(entity);
        }

        /// <summary>
        /// What happens to the character that walked onto the trap.
        /// </summary>
        private void ApplyEffect(CtfCharacter victim)
        {
            foreach (KeyValuePair<ModifierDef, int> modifier in Props.GivenModifiers) victim.AddModifier(modifier.Key, modifier.Value);
            Props.ImmediateEffect?.Invoke(victim);
        }
    }
}
