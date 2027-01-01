using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Contains the logic of an AbilityDef: when it is shown, when it is available, what it costs and what it does.
    /// <br/>Doesn't store anything about characters, since the same instance is used for all of them. A single use of an ability is an Action_UseAbility.
    /// </summary>
    public abstract class Ability
    {
        public AbilityDef Def { get; private set; }

        public void Init(AbilityDef def)
        {
            Def = def;
        }

        /// <summary>
        /// Returns everything the character could use this ability on right now. The ability is shown once for each target, even if it is not available.
        /// <br/>Abilities that don't need a target return a list with one null entry. Targets that the actor doesn't know are not shown, so that doesn't need to be checked here.
        /// </summary>
        public abstract List<Entity> GetTargets(CtfCharacter character);

        /// <summary>
        /// Returns the reason why the character can't use this ability on the target right now, or null if they can.
        /// <br/>The interaction level and the cost are already checked for all abilities.
        /// </summary>
        public virtual string GetUnavailableReason(CtfCharacter character, Entity target) => null;

        /// <summary>
        /// Returns the reason why there is no point in using this ability right now as far as the player knows, or null if there is none. For example if there is nothing to choose.
        /// <br/>In contrast to GetUnavailableReason(), this can depend on what the player sees. It only limits what they can start, never an action from the network.
        /// </summary>
        public virtual string GetUnavailableReasonForPlayer(CtfCharacter character, Entity target) => null;

        public virtual string GetLabel(CtfCharacter character, Entity target) => Def.LabelCap;
        public virtual string GetDescription(CtfCharacter character, Entity target) => Def.Description;
        public virtual Sprite GetIcon(CtfCharacter character, Entity target) => Def.UiSprite;

        /// <summary>
        /// Returns the entities that are shown small next to the icon, so that it is clear at first glance what the ability is about. By default the item for all item abilities.
        /// </summary>
        public virtual List<Entity> GetShownEntities(CtfCharacter character, Entity target) => Def.Group == AbilityGroup.Item ? new List<Entity>() { target } : new List<Entity>();

        /// <summary>
        /// Returns how many action points this ability costs. The choice is null if the ability doesn't need one or as long as nothing is chosen, then it's the lowest possible cost.
        /// </summary>
        public virtual float GetCost(CtfCharacter character, Entity target, IVisionTarget choice) => Def.Cost;

        /// <summary>
        /// Returns how much energy this ability costs, which is usually the same as the action points. Negative if it restores energy.
        /// </summary>
        public virtual float GetEnergyCost(CtfCharacter character, Entity target, IVisionTarget choice) => GetCost(character, target, choice);
        public virtual InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => Def.RequiredInteraction;

        /// <summary>
        /// Returns the node the character will be on after using this ability, or null if it doesn't move them.
        /// </summary>
        public virtual BlockmapNode GetTargetNode(CtfCharacter character, Entity target) => null;

        /// <summary>
        /// Returns everything in the world the player can choose from when using this ability (nodes, entities and walls), or null if nothing needs to be chosen.
        /// <br/>A wall always stands for its whole column, so one wall of each is enough.
        /// </summary>
        /// <param name="onlyVisible">If false, things that the player doesn't see are included too if the ability would only exclude them because of that. Needed to check an action from the network, because vision doesn't change at the same tick for all clients.</param>
        public virtual HashSet<IVisionTarget> GetChoices(CtfCharacter character, Entity target, bool onlyVisible) => null;

        /// <summary>
        /// Returns how the entity that this ability places in the world would be spawned at the given position, or null if it doesn't place anything.
        /// <br/>The choice is then the origin node of the placed entity.
        /// </summary>
        public virtual EntitySpawnProperties GetPlacement(CtfCharacter character, Entity target, EntitySpawnPositionProperties position) => null;

        /// <summary>
        /// Starts the effect of this ability. The callback must be called when it is done.
        /// <br/>The choice is null if the ability doesn't need one.
        /// </summary>
        public abstract void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback);

        // Only needed for abilities that are not instant
        public virtual void Pause(CtfCharacter character) { }
        public virtual void Unpause(CtfCharacter character) { }
    }
}
