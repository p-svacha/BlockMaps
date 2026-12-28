using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Explore the opponent territory until the flag is found. If everything is explored, but it's not there anymore, look again everywhere.
    /// </summary>
    public class AIRule_SearchFlag : AIRule
    {
        public override string Label => "Search flag";
        public override AICharacterRole? Role => AICharacterRole.Attacker;

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we know where the flag is";
            if (c.OpponentFlagNode != null || c.Player.Characters.Any(t => t.IsCarryingOpponentFlag)) return null;

            NavigationPath path = c.GetPathToRandomNode(c.Opponent.Territory.Nodes.Where(n => !n.IsExploredBy(c.Player.Actor) && n.IsPassable(c.Character)).ToList());
            if (path == null) path = c.GetPathToRandomNode(c.Opponent.Territory.Nodes.Where(n => !n.IsVisibleBy(c.Player.Actor) && n.IsPassable(c.Character)).ToList());
            reason = path == null ? "there is nothing left to search that we can reach" : "we don't know where the flag is";
            return path == null ? null : new AIJob_MoveToNode(c, path, "Searching flag");
        }
    }
}
