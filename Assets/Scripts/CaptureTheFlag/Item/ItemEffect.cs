using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// What using an item does in the world, like placing or destroying something. Only for items that do more than changing the character who uses them.
    /// <br/>Defines what the player has to choose and what happens then. Is part of the def of the item, so it doesn't store anything about characters.
    /// </summary>
    public abstract class ItemEffect
    {
        /// <summary>
        /// What the item does in one word, for the label of the button.
        /// </summary>
        public abstract string Verb { get; }

        public virtual void Validate(EntityDef itemDef) { }

        /// <summary>
        /// See Ability.GetUnavailableReasonForPlayer().
        /// </summary>
        public virtual string GetUnavailableReasonForPlayer(CtfCharacter character) => null;

        /// <summary>
        /// See Ability.GetChoices().
        /// </summary>
        public virtual HashSet<IVisionTarget> GetChoices(CtfCharacter character, bool onlyVisible) => null;

        /// <summary>
        /// See Ability.GetPlacement().
        /// </summary>
        public virtual EntitySpawnProperties GetPlacement(CtfCharacter character, EntitySpawnPositionProperties position) => null;

        /// <summary>
        /// Starts the effect. The item is already gone. The callback must be called when it is done.
        /// </summary>
        public abstract void Perform(CtfCharacter character, IVisionTarget choice, System.Action callback);
    }
}
