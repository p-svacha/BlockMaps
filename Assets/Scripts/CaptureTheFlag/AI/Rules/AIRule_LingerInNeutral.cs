using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// While opponents are close, look for a gap along the border instead of going into the opponent territory.
    /// </summary>
    public class AIRule_LingerInNeutral : AIRule
    {
        private const int MAX_ATTEMPTS = 5;

        public override string Label => "Linger in neutral";
        public override AICharacterRole? Role => AICharacterRole.Attacker;

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we are already in opponent territory";
            if (c.Character.IsInOpponentTerritory) return null;

            List<CtfCharacter> threats = c.GetThreats();
            reason = threats.Count == 0 ? "no opponent is close" : $"{string.Join(", ", threats.Select(t => t.LabelCap))} is close";
            if (threats.Count == 0) return null;

            // Find a node close to the border that can be reached without going through opponent territory
            for (int i = 0; i < MAX_ATTEMPTS; i++)
            {
                NavigationPath path = c.GetPathToRandomNode(c.Player.OpponentBorderNodes);
                if (path != null && !path.Nodes.Any(n => c.Opponent.Territory.ContainsNode(n))) return new AIJob_LingerInNeutral(c, path);
            }

            reason = "no node in neutral can be reached safely";
            return null;
        }
    }
}
