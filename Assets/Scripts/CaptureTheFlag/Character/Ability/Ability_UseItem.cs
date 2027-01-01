using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Triggers the effect of the carried item, or of a consumable on the ground. The item is gone afterwards.
    /// <br/>If the item places an entity, the player has to choose where.
    /// </summary>
    public class Ability_UseItem : Ability
    {
        private const int PLACE_RANGE = 4; // Amount of tiles in all directions, also diagonally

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

        public override string GetLabel(CtfCharacter character, Entity target)
        {
            if (IsConsumable(target)) return $"Consume {target.LabelCapWord}{(target.IsInInventory ? "" : " from Ground")}";
            if (GetPlacedEntity(target) != null) return $"Place {target.LabelCapWord}";
            return $"Use {target.LabelCapWord}";
        }
        public override Sprite GetIcon(CtfCharacter character, Entity target) => IsConsumable(target) ? Def.UiSprite : target.UiSprite;
        public override float GetCost(CtfCharacter character, Entity target, IVisionTarget choice) => ((CtfItem)target).ItemComp.UseCost / character.InteractionAptitude;
        public override InteractionCategory GetRequiredInteraction(CtfCharacter character, Entity target) => ((CtfItem)target).Category.RequiredInteraction;

        private bool IsConsumable(Entity item) => ((CtfItem)item).Category == ItemCategoryDefOf.Consumable;
        private EntityDef GetPlacedEntity(Entity item) => ((CtfItem)item).ItemComp.PlacedEntity;

        public override HashSet<IVisionTarget> GetChoices(CtfCharacter character, Entity target, bool onlyVisible)
        {
            return GetPlacedEntity(target) == null ? null : GetNodesInPlaceRange(character, onlyVisible).ToHashSet<IVisionTarget>();
        }

        /// <summary>
        /// Returns all nodes close to the character.
        /// </summary>
        private HashSet<BlockmapNode> GetNodesInPlaceRange(CtfCharacter character, bool onlyVisible)
        {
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
                AllowedNodes = GetNodesInPlaceRange(character, onlyVisible),
            };
        }

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            ((CtfItem)target).TriggerUseEffect(character);
            character.World.RemoveEntity(target, updateWorld: true);

            if (GetPlacedEntity(target) != null) PlaceEntity(character, target, (BlockmapNode)choice);
            callback();
        }

        private void PlaceEntity(CtfCharacter character, Entity item, BlockmapNode originNode)
        {
            // Invisible characters don't prevent placing, because that would give them away. But they would get stuck in something that blocks the node
            if (GetPlacedEntity(item).Impassable)
            {
                foreach (CtfCharacter c in character.Match.GetCharacters(originNode)) c.MoveAwayFrom(originNode);
            }

            Entity entity = EntitySpawner.TrySpawnEntity(GetPlacement(character, item, new EntitySpawnPositionProperties_ExactlyOnNode(originNode), onlyVisible: false), inWorldGen: false, updateWorld: true);
            if (entity == null) throw new System.Exception($"{item.LabelCap} can't be placed on {originNode}.");
        }
    }
}
