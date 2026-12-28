using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Go to the closest position in the own territory where an opponent disappeared.
    /// </summary>
    public class AIRule_SearchOpponent : AIRule
    {
        public override string Label => "Search opponent";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            // The one with our flag goes first, no matter how far away
            CtfCharacter flagCarrier = c.FlagCarrierToHunt;
            BlockmapNode carrierPosition = flagCarrier == null ? null : c.Player.OpponentPositionsToCheckForDefense[flagCarrier];
            if (carrierPosition != null && carrierPosition.IsPassable(c.Character))
            {
                NavigationPath carrierPath = c.GetPath(carrierPosition);
                reason = $"{flagCarrier.LabelCap} disappeared with our flag";
                if (carrierPath != null) return new AIJob_SearchOpponentInOwnTerritory(c, flagCarrier, carrierPath);
            }

            CtfCharacter closestOpponent = null;
            float closestDistance = c.ChaseDistance;
            foreach (CtfCharacter opponentCharacter in c.Opponent.Characters)
            {
                BlockmapNode position = c.Player.OpponentPositionsToCheckForDefense[opponentCharacter];
                if (position == null || !position.IsPassable(c.Character)) continue;

                if (c.Character.IsInRange(position, closestDistance, out float distance) && (closestOpponent == null || distance < closestDistance))
                {
                    closestOpponent = opponentCharacter;
                    closestDistance = distance;
                }
            }

            reason = $"no opponent disappeared in our territory within {c.ChaseDistance}";
            if (closestOpponent == null) return null;

            NavigationPath path = c.GetPath(c.Player.OpponentPositionsToCheckForDefense[closestOpponent]);
            reason = path == null ? $"there is no path to where {closestOpponent.LabelCap} disappeared" : $"{closestOpponent.LabelCap} disappeared in our territory (distance = {closestDistance})";
            return path == null ? null : new AIJob_SearchOpponentInOwnTerritory(c, closestOpponent, path);
        }
    }
}
