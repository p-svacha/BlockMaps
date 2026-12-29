using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Get the closest useful item we know about, if it's not far away.
    /// </summary>
    public class AIRule_PickUpItem : AIRule
    {
        public override string Label => "Pick up item";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we can't hold items";
            if (!c.Character.CanHoldItems) return null;

            reason = "we already hold an item";
            if (c.Character.HeldItem != null) return null;

            CtfItem closestItem = null;
            float closestDistance = c.ItemDistance;
            foreach (CtfItem item in c.Match.Items)
            {
                if (item is CtfFlag) continue; // Has its own rules
                if (!c.Character.CanUseItem(item)) continue;

                BlockmapNode node = c.GetItemNode(item);
                if (node == null) continue;
                if (!c.Character.IsInRange(node, closestDistance, out float distance)) continue;
                if (c.Player.GetTeammates(c).Any(t => t.Destination == node)) continue; // Someone else gets it
                if (c.Opponent.Territory.ContainsNode(node) && c.GetThreats(node, c.ThreatDistance).Count > 0) continue;

                closestItem = item;
                closestDistance = distance;
            }

            reason = $"there is no item we can safely get within {c.ItemDistance:0.#}";
            if (closestItem == null) return null;

            NavigationPath path = c.GetPath(c.GetItemNode(closestItem));
            reason = path == null ? $"there is no path to the {closestItem.Label}" : $"the {closestItem.Label} is close (distance = {closestDistance:0.#})";
            return path == null ? null : new AIJob_PickUpItem(c, path, closestItem);
        }
    }
}
