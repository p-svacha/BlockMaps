using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Stay around the teammate who carries the opponent flag, to spot and distract opponents.
    /// </summary>
    public class AIRule_EscortFlag : AIRule
    {
        private const float MAX_DISTANCE = 12; // Tiles

        public override string Label => "Escort flag";
        public override AICharacterRole? Role => AICharacterRole.Attacker;

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            CtfCharacter carrier = c.Player.Characters.FirstOrDefault(t => t.IsCarryingOpponentFlag);
            reason = "no teammate carries the flag";
            if (carrier == null || carrier == c.Character) return null;

            NavigationPath path = c.GetPathToRandomNode(c.Opponent.Territory.Nodes.Concat(c.Match.NeutralZone.Nodes).Where(n => Vector2Int.Distance(n.WorldCoordinates, carrier.WorldCoordinates) <= MAX_DISTANCE && n.IsPassable(c.Character)).ToList());
            reason = path == null ? $"there is no path to {carrier.LabelCap}" : $"{carrier.LabelCap} carries the flag";
            return path == null ? null : new AIJob_MoveToNode(c, path, $"Escorting {carrier.LabelCap}");
        }
    }
}
