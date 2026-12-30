using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Triggers the effect of the held item, which is gone afterwards. Passive items can't be used.
    /// <br/>If the item places an entity, the player has to choose where.
    /// </summary>
    public class Ability_UseItem : Ability
    {
        private const int PLACE_RANGE = 4; // Amount of tiles in all directions, also diagonally

        public override List<Entity> GetTargets(CtfCharacter character)
        {
            if (character.HeldItem == null || character.HeldItem.Category == ItemCategoryDefOf.Passive) return new List<Entity>();

            return new List<Entity>() { character.HeldItem };
        }

        public override string GetLabel(CtfCharacter character, Entity target)
        {
            if (IsConsumable(target)) return $"Consume {target.LabelCapWord}";
            if (GetPlacedEntity(target) != null) return $"Place {target.LabelCapWord}";
            return $"Use {target.LabelCapWord}";
        }
        public override Sprite GetIcon(CtfCharacter character, Entity target) => IsConsumable(target) ? Def.UiSprite : target.UiSprite;
        public override float GetCost(CtfCharacter character, Entity target, BlockmapNode chosenNode) => ((CtfItem)target).ItemComp.UseCost;
        public override InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => ((CtfItem)target).Category.RequiredInteraction;

        private bool IsConsumable(Entity item) => ((CtfItem)item).Category == ItemCategoryDefOf.Consumable;
        private EntityDef GetPlacedEntity(Entity item) => ((CtfItem)item).ItemComp.PlacedEntity;

        /// <summary>
        /// Returns all nodes close to the character.
        /// </summary>
        public override HashSet<BlockmapNode> GetChoosableNodes(CtfCharacter character, Entity target, bool onlyVisible)
        {
            if (GetPlacedEntity(target) == null) return null;

            HashSet<BlockmapNode> nodes = new HashSet<BlockmapNode>();
            for (int x = -PLACE_RANGE; x <= PLACE_RANGE; x++)
            {
                for (int y = -PLACE_RANGE; y <= PLACE_RANGE; y++)
                {
                    foreach (BlockmapNode node in character.World.GetNodes(character.WorldCoordinates + new Vector2Int(x, y)))
                    {
                        if (!onlyVisible || node.IsVisibleBy(character.Actor)) nodes.Add(node);
                    }
                }
            }
            return nodes;
        }

        public override EntitySpawnProperties GetPlacement(CtfCharacter character, Entity target, EntitySpawnPositionProperties position) => GetPlacement(character, target, position, onlyVisible: true);
        private EntitySpawnProperties GetPlacement(CtfCharacter character, Entity target, EntitySpawnPositionProperties position, bool onlyVisible)
        {
            if (GetPlacedEntity(target) == null) return null;

            return new EntitySpawnProperties(character.World)
            {
                Def = GetPlacedEntity(target),
                Actor = character.Actor,
                PositionProperties = position,
                AllowedNodes = GetChoosableNodes(character, target, onlyVisible),
            };
        }

        public override void Perform(CtfCharacter character, Entity target, BlockmapNode chosenNode, System.Action callback)
        {
            ((CtfItem)target).TriggerUseEffect();
            character.World.RemoveEntity(target, updateWorld: false);

            if (GetPlacedEntity(target) != null) PlaceEntity(character, target, chosenNode);
            callback();
        }

        private void PlaceEntity(CtfCharacter character, Entity item, BlockmapNode originNode)
        {
            Entity entity = EntitySpawner.TrySpawnEntity(GetPlacement(character, item, new EntitySpawnPositionProperties_ExactlyOnNode(originNode), onlyVisible: false), inWorldGen: false);
            if (entity == null) throw new System.Exception($"{item.LabelCap} can't be placed on {originNode}.");

            character.World.UpdateVisionOfNearbyEntitiesDelayed(originNode.MeshCenterWorldPosition, callback: () => { if (originNode.Entities.Contains(entity)) entity.UpdateVisibility(); }); // Someone can already have stepped on it
        }
    }
}
