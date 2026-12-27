using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Explore the opponent territory until the flag is found.
    /// </summary>
    public class AIRule_SearchFlag : AIRule
    {
        public override string Label => "Search flag";
        public override AICharacterRole? Role => AICharacterRole.Attacker;

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "the flag is already explored";
            if (c.Opponent.Flag.IsExploredBy(c.Player.Actor)) return null;

            NavigationPath path = c.GetPathToRandomNode(c.Opponent.Territory.Nodes.Where(n => !n.IsExploredBy(c.Player.Actor) && n.IsPassable(c.Character)).ToList());
            reason = path == null ? "there is nothing left to explore that we can reach" : "the flag is not explored";
            return path == null ? null : new AIJob_MoveToNode(c, path, "Searching flag");
        }
    }
}
