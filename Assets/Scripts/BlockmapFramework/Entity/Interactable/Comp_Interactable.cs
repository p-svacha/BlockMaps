using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// EntityComponent for entities that moving entities can use to change their state, like doors. What the states do is defined in Comp_States.
    /// </summary>
    public class Comp_Interactable : EntityComp
    {
        public Entity Entity => entity;
        public Comp_States States => entity.States;
        public CompProperties_Interactable Props => (CompProperties_Interactable)props;

        /// <summary>
        /// The index of the state that follows when interacting with the entity.
        /// </summary>
        public int NextStateIndex => (States.StateIndex + 1) % States.Props.States.Count;

        /// <summary>
        /// What someone does when interacting with the entity right now, like "open".
        /// </summary>
        public string InteractionLabel => Props.InteractionLabels[NextStateIndex];

        /// <summary>
        /// Starts changing the entity to its next state. Does nothing if it is still changing.
        /// </summary>
        public void Interact(System.Action callback = null) => States.ChangeState(NextStateIndex, callback);

        /// <summary>
        /// Returns if the given entity is skilled enough to change the state.
        /// </summary>
        public bool CanBeUsedBy(MovingEntity user) => user.InteractionSkill >= Props.RequiredSkill;

        /// <summary>
        /// Returns what it costs the given entity to change the state.
        /// </summary>
        public float GetCost(MovingEntity user) => user == null ? Props.Cost : Props.Cost / user.InteractionAptitude;
    }
}
