using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Patrol around the own flag, or sometimes explore the own territory.
    /// </summary>
    public class AIRule_GuardTerritory : AIRule
    {
        private const float EXPLORE_CHANCE = 0.25f;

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
            NavigationPath patrolPath = c.GetPathToRandomNode(c.Player.DefendPerimeterNodes);
            if (patrolPath != null) return new AIJob_MoveToNode(c, patrolPath, "Patrolling flag");

            reason = "no node around the flag can be reached";
            return null;
        }
    }
}
