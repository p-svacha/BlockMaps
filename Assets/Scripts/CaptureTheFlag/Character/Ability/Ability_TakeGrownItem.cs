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

        /// <summary>
        /// Returns all nodes from which the character could take something from an entity that is on the given nodes.
        /// </summary>
        public static HashSet<BlockmapNode> GetNodesInReach(CtfCharacter character, HashSet<BlockmapNode> entityNodes)
        {
            HashSet<BlockmapNode> nodes = new HashSet<BlockmapNode>();
            foreach (BlockmapNode entityNode in entityNodes)
            {
                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        nodes.UnionWith(character.World.GetNodes(entityNode.WorldCoordinates + new Vector2Int(x, y)).Where(n => Vector3.Distance(character.GetWorldPosition(n, character.Rotation, character.Height, character.IsMirrored), entityNode.MeshCenterWorldPosition) <= MAX_DISTANCE));
                    }
                }
            }
            return nodes;
        }

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            return GetPlant(target).NextItem == null ? "Nothing has grown yet" : null;
        }

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            Comp_GrowsItems plant = GetPlant(target);
            Vector3 position = target.GetAttachmentPosition(plant.NextItem.Attachment);
            OnItemTaken(character, plant.Item, plant.TakeNextItem(), position, callback);
        }

        /// <summary>
        /// Gets called when the item is no longer on the entity. The callback must be called when everything is done.
        /// </summary>
        /// <param name="position">Where the item has been until now.</param>
        protected abstract void OnItemTaken(CtfCharacter character, EntityDef itemDef, GrownItem item, Vector3 position, System.Action callback);

        protected Comp_GrowsItems GetPlant(Entity target) => target.GetComponent<Comp_GrowsItems>();
    }
}
