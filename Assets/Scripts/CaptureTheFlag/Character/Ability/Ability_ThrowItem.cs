using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Throws the carried item onto a node the player chooses. The farther and higher, the more it costs.
    /// </summary>
    public class Ability_ThrowItem : Ability
    {
        private const float COST_PER_TILE = 3f;
        private const float COST_PER_ALTITUDE_UP = 1.2f; // Gets added when throwing up
        private const float COST_PER_ALTITUDE_DOWN = 0.8f; // Gets subtracted when throwing down
        private const float MIN_COST_RATIO = 0.5f; // Throwing down never costs less than this part of what it would on flat ground

        public override List<Entity> GetTargets(CtfCharacter character)
        {
            if (character.CarriedItem == null || character.IsHoldingOwnFlag) return new List<Entity>(); // The own flag can only be placed

            return new List<Entity>() { character.CarriedItem };
        }

        public override string GetLabel(CtfCharacter character, Entity target) => $"Throw {target.LabelCapWord}";

        public override float GetCost(CtfCharacter character, Entity target, IVisionTarget choice)
        {
            if (choice == null) return COST_PER_TILE * MIN_COST_RATIO / character.ThrowingAptitude;

            Vector3 offset = ((BlockmapNode)choice).MeshCenterWorldPosition - character.OriginNode.MeshCenterWorldPosition;
            float flatCost = new Vector2(offset.x, offset.z).magnitude * COST_PER_TILE;
            float altitudeCost = offset.y / World.NodeHeight * (offset.y > 0f ? COST_PER_ALTITUDE_UP : COST_PER_ALTITUDE_DOWN);
            return Mathf.Max(flatCost + altitudeCost, flatCost * MIN_COST_RATIO) / character.ThrowingAptitude;
        }

        /// <summary>
        /// Returns all nodes that the character can throw to with what they have left, and where the item can be picked up again.
        /// </summary>
        public override HashSet<IVisionTarget> GetChoices(CtfCharacter character, Entity target, bool onlyVisible)
        {
            float maxCost = Mathf.Min(character.ActionPoints, character.Energy);
            int maxRange = Mathf.FloorToInt(maxCost * character.ThrowingAptitude / (COST_PER_TILE * MIN_COST_RATIO));

            HashSet<IVisionTarget> nodes = new HashSet<IVisionTarget>();
            for (int x = -maxRange; x <= maxRange; x++)
            {
                for (int y = -maxRange; y <= maxRange; y++)
                {
                    foreach (BlockmapNode node in character.World.GetNodes(character.WorldCoordinates + new Vector2Int(x, y)))
                    {
                        if (node == character.OriginNode || GetCost(character, target, node) > maxCost) continue;
                        if (onlyVisible && !node.IsVisibleBy(character.Actor)) continue;
                        if (character.Match.CanItemLandOn(node)) nodes.Add(node);
                    }
                }
            }
            return nodes;
        }

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            Vector3 startPosition = character.WorldPosition + new Vector3(0f, character.WorldHeight, 0f);
            character.DropItem((CtfItem)target, (BlockmapNode)choice);
            ((CtfItem)target).ShowThrow(startPosition);
            callback();
        }
    }
}
