using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Triggers the effect of the carried item, or of a consumable on the ground. The item is gone afterwards.
    /// <br/>What it does in the world, and if the player has to choose something for it, depends on its ItemEffect.
    /// </summary>
    public class Ability_UseItem : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            List<Entity> targets = new List<Entity>();
            if (character.CarriedItem != null && !character.CarriedItem.Category.WorksWhileHeld) targets.Add(character.CarriedItem);
            targets.AddRange(character.ItemsOnNode.Where(i => IsConsumable(i)));
            return targets;
        }

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            CtfItem item = (CtfItem)target;
            return character.CanUseItem(item) ? null : item.UsableByText; // The interaction level is already checked
        }
        public override string GetUnavailableReasonForPlayer(CtfCharacter character, Entity target) => GetEffect(target)?.GetUnavailableReasonForPlayer(character);

        public override string GetLabel(CtfCharacter character, Entity target)
        {
            if (IsConsumable(target)) return $"Consume {target.LabelCapWord}{(target.IsInInventory ? "" : " from Ground")}";
            return $"{(GetEffect(target) == null ? "Use" : GetEffect(target).Verb)} {target.LabelCapWord}";
        }
        public override Sprite GetIcon(CtfCharacter character, Entity target) => target.IsInInventory ? ((CtfItem)target).Category.UiSprite : ResourceManager.LoadSprite("CaptureTheFlag/ActionIcons/ConsumeFromGround");
        public override float GetCost(CtfCharacter character, Entity target, IVisionTarget choice) => ((CtfItem)target).ItemComp.UseCost / character.InteractionAptitude;
        public override InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => ((CtfItem)target).Category.RequiredInteraction;

        private bool IsConsumable(Entity item) => ((CtfItem)item).Category == ItemCategoryDefOf.Consumable;
        private ItemEffect GetEffect(Entity item) => ((CtfItem)item).ItemComp.Effect;

        public override HashSet<IVisionTarget> GetChoices(CtfCharacter character, Entity target, bool onlyVisible) => GetEffect(target)?.GetChoices(character, onlyVisible);
        public override EntitySpawnProperties GetPlacement(CtfCharacter character, Entity target, EntitySpawnPositionProperties position) => GetEffect(target)?.GetPlacement(character, position);

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            bool isHeld = target.IsInInventory;
            Vector3 startPosition = isHeld ? character.HeadPosition : target.GetWorldCenter();
            character.World.RemoveEntity(target, updateWorld: true);

            if (GetEffect(target) != null) GetEffect(target).Perform(character, choice, callback);
            else character.ConsumeItem(target.Def, target.Variant, startPosition, isGrowing: isHeld, callback);
        }
    }
}
