using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Patrol mostly between the own flag and neutral (or along the border while an opponent has the flag), or sometimes explore the own territory.
    /// </summary>
    public class AIRule_GuardTerritory : AIRule
    {
        private const float EXPLORE_CHANCE = 0.15f;
        private const float FRONT_CHANCE = 0.8f; // Of all patrols
        private const float CLOSE_RANGE = 30; // Path cost
        private const int MIN_CLOSE_NODES = 30; // With less, we are stuck

        public override string Label => "Guard territory";
        public override AICharacterRole? Role => AICharacterRole.Defender;

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "there is nothing more important";

            // Explore
            if (Random.value < EXPLORE_CHANCE)
            {
                NavigationPath explorePath = c.GetPathToRandomNode(c.Player.Territory.Nodes.Where(n => !n.IsExploredBy(c.Player.Actor) && n.IsPassable(c.Character)).ToList());
                if (explorePath != null) return new AIJob_MoveToNode(c, explorePath, "Exploring own territory");
            }

            // Patrol
            if (Random.value < FRONT_CHANCE)
            {
                NavigationPath frontPath = c.GetPathToRandomNode(c.Player.FrontNodes);
                if (frontPath != null) return new AIJob_MoveToNode(c, frontPath, "Patrolling front");
            }
            NavigationPath patrolPath = c.GetPathToRandomNode(c.Player.DefendPerimeterNodes);
            if (patrolPath != null) return new AIJob_MoveToNode(c, patrolPath, "Patrolling");

            // Patrol close by
            List<BlockmapNode> closeNodes = c.Character.OriginNode.GetNodesInRange(CLOSE_RANGE, c.Character).Where(n => n != c.Character.OriginNode).ToList();
            NavigationPath closePath = closeNodes.Count < MIN_CLOSE_NODES ? null : c.GetPathToRandomNode(closeNodes);
            reason = closePath == null ? "no node to guard can be reached" : "the nodes to guard can't be reached";
            return closePath == null ? null : new AIJob_MoveToNode(c, closePath, "Patrolling close by");
        }
    }
}
