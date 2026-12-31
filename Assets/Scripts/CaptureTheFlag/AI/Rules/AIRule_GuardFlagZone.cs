using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Spread out around the own flag zone while an opponent is inside of it, where we can't go. They will have to come out again, probably with our flag.
    /// </summary>
    public class AIRule_GuardFlagZone : AIRule
    {
        private const float STAY_CHANCE = 0.5f; // Instead of going to another place each turn

        public override string Label => "Guard flag zone";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we don't want to this turn";
            if (!c.WantsToBlock) return null;

            reason = "no opponent is in our flag zone";
            CtfCharacter intruder = c.Opponent.Characters.FirstOrDefault(o => IsInZone(c, o));
            if (intruder == null) return null;

            reason = "attackers only help if they are close by in their own territory";
            if (c.Role == AICharacterRole.Attacker && !(c.Character.IsInOwnTerritory && Vector2Int.Distance(c.Character.WorldCoordinates, c.Player.OwnFlagNode.WorldCoordinates) <= c.ChaseDistance)) return null;

            // Someone has to go after each opponent outside of the zone
            CtfCharacter otherOpponent = c.GetClosestOpponentToChase(out _);
            reason = $"nobody else is after {(otherOpponent == null ? "" : otherOpponent.LabelCap)}";
            if (otherOpponent != null && c.GetTeammatesAfter(otherOpponent).Count == 0) return null;

            bool stays = c.Player.FlagZoneGuardNodes.Contains(c.Character.OriginNode) && Random.value < STAY_CHANCE;
            NavigationPath path = stays ? new NavigationPath(c.Character.OriginNode) : c.GetPathToRandomNode(c.Player.FlagZoneGuardNodes);
            reason = path == null ? "no node around the zone can be reached" : $"{intruder.LabelCap} is in our flag zone";
            return path == null ? null : new AIJob_WaitForOpponent(c, path, intruder, "Guarding flag zone");
        }

        private bool IsInZone(AICharacter c, CtfCharacter opponent)
        {
            BlockmapNode position = c.Player.GetPositionToDefend(opponent);
            return position != null && c.IsInOwnFlagZone(position);
        }
    }
}
