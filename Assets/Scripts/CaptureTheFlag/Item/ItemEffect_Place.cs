using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Places an entity on a node close to the character. It belongs to their actor.
    /// </summary>
    public class ItemEffect_Place : ItemEffect
    {
        private const int RANGE = 4; // Amount of tiles in all directions, also diagonally
        private const float THROW_SPEED = 7f; // Tiles per second

        /// <summary>
        /// Must have CompProperties_Placeable, and can't block vision.
        /// </summary>
        public EntityDef PlacedEntity { get; init; } = null;

        public override string Verb => "Place";

        public override void Validate(EntityDef itemDef)
        {
            if (itemDef.GetCompProperties<CompProperties_CtfItem>().Category != ItemCategoryDefOf.Placeable) itemDef.ThrowValidationError("Items with an ItemEffect_Place must have the category Placeable.");
            if (PlacedEntity == null) itemDef.ThrowValidationError("An ItemEffect_Place must have a PlacedEntity.");
            if (!PlacedEntity.HasCompProperties<CompProperties_Placeable>()) itemDef.ThrowValidationError("The PlacedEntity of an item must have CompProperties_Placeable.");
            if (PlacedEntity.BlocksVision) itemDef.ThrowValidationError("The PlacedEntity of an item can't block vision.");
        }

        public override HashSet<IVisionTarget> GetChoices(CtfCharacter character, bool onlyVisible) => GetNodesInRange(character, onlyVisible).ToHashSet<IVisionTarget>();

        /// <summary>
        /// Returns all nodes close to the character.
        /// </summary>
        private HashSet<BlockmapNode> GetNodesInRange(CtfCharacter character, bool onlyVisible)
        {
            HashSet<BlockmapNode> nodes = new HashSet<BlockmapNode>();
            for (int x = -RANGE; x <= RANGE; x++)
            {
                for (int y = -RANGE; y <= RANGE; y++)
                {
                    foreach (BlockmapNode node in character.World.GetNodes(character.WorldCoordinates + new Vector2Int(x, y)))
                    {
                        if (!onlyVisible || node.IsVisibleBy(character.Actor)) nodes.Add(node);
                    }
                }
            }
            return nodes;
        }

        public override EntitySpawnProperties GetPlacement(CtfCharacter character, EntitySpawnPositionProperties position) => GetPlacement(character, position, onlyVisible: true);
        private EntitySpawnProperties GetPlacement(CtfCharacter character, EntitySpawnPositionProperties position, bool onlyVisible)
        {
            return new EntitySpawnProperties(character.World)
            {
                Def = PlacedEntity,
                Actor = character.Actor,
                PositionProperties = position,
                AllowedNodes = GetNodesInRange(character, onlyVisible),
            };
        }

        public override void Perform(CtfCharacter character, IVisionTarget choice, System.Action callback)
        {
            BlockmapNode originNode = (BlockmapNode)choice;

            // Invisible characters don't prevent placing, because that would give them away. But they would get stuck in something that blocks the node
            if (PlacedEntity.Impassable)
            {
                foreach (CtfCharacter c in character.Match.GetCharacters(originNode)) c.MoveAwayFrom(originNode);
            }

            Entity entity = EntitySpawner.TrySpawnEntity(GetPlacement(character, new EntitySpawnPositionProperties_ExactlyOnNode(originNode), onlyVisible: false), inWorldGen: false, updateWorld: true);
            if (entity == null) throw new System.Exception($"{PlacedEntity.LabelCap} can't be placed on {originNode}.");

            character.ShowThrow(entity, THROW_SPEED, isGrowing: true);
            callback();
        }
    }
}
