using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// The base for everything a character can do with the items that grow on an entity next to them. Always takes the one that has grown first.
    /// </summary>
    public abstract class Ability_TakeGrownItem : Ability
    {
        private const float MAX_DISTANCE = 1.6f; // All tiles around the entity, also diagonally and one step up or down

        public override List<Entity> GetTargets(CtfCharacter character)
        {
            return character.World.GetNearbyEntities(character.WorldPosition, MAX_DISTANCE).Where(e => e.HasComponent<Comp_GrowsItems>()).ToList();
        }

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            return GetPlant(target).NextItem == null ? "Nothing has grown yet" : null;
        }

        public override List<Entity> GetShownEntities(CtfCharacter character, Entity target) => new List<Entity>() { target };

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            Comp_GrowsItems plant = GetPlant(target);
            OnItemTaken(character, plant.Item, plant.TakeNextItem());
            callback();
        }

        protected abstract void OnItemTaken(CtfCharacter character, EntityDef itemDef, GrownItem item);

        protected Comp_GrowsItems GetPlant(Entity target) => target.GetComponent<Comp_GrowsItems>();
    }
}
