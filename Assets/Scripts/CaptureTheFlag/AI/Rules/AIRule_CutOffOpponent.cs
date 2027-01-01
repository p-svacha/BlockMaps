using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Block the way of an opponent that is already being chased, or that disappeared just now. The one with our flag always goes first.
    /// </summary>
    public class AIRule_CutOffOpponent : AIRule
    {
        private const int MAX_CHARACTERS = 2; // Per opponent, except for the one with our flag
        private const int MIN_CHASERS = 1; // As long as there are fewer, we chase too
        private const int MIN_CHASERS_FLAG = 2;

        private const float MIN_LEAD = 2; // How much earlier than the opponent we have to be there. Path cost
        private const float MAX_DISTANCE = 40; // Path cost
        private const float MAX_DISTANCE_IN_OPPONENT_TERRITORY = 20;
        private const float MIN_DISTANCE_BETWEEN_SPOTS = 3; // Tiles

        public override string Label => "Cut off opponent";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we don't want to this turn";
            if (!c.WantsToBlock) return null;

            reason = "there is no opponent whose way we should block";
            List<CtfCharacter> opponents = c.Opponent.Characters.Where(o => ShouldCutOff(c, o)).ToList();
            if (opponents.Count == 0) return null;

            PathSearch search = new PathSearch(c.Character.OriginNode, c.Character);
            search.Continue(c.Character.IsInOpponentTerritory ? MAX_DISTANCE_IN_OPPONENT_TERRITORY : MAX_DISTANCE);

            foreach (CtfCharacter opponent in opponents.OrderByDescending(o => o.IsCarryingOpponentFlag).ThenBy(o => GetDistance(c, o)))
            {
                BlockmapNode spot = GetSpot(c, opponent, search);
                if (spot == null) continue;

                reason = $"{opponent.LabelCap} could come over {spot}";
                return new AIJob_WaitForOpponent(c, search.GetPath(spot), opponent, $"Cutting off {opponent.LabelCap}");
            }

            reason = $"we can't get ahead of {string.Join(", ", opponents.Select(o => o.LabelCap))}";
            return null;
        }

        private bool ShouldCutOff(AICharacter c, CtfCharacter opponent)
        {
            BlockmapNode position = c.Player.GetPositionToDefend(opponent);
            if (position == null || c.IsInOwnFlagZone(position)) return false; // While they are in there, we guard the whole zone instead

            bool hasFlag = opponent.IsCarryingOpponentFlag;
            if (!hasFlag)
            {
                if (c.Character.IsInOpponentTerritory || GetDistance(c, opponent) > c.ChaseDistance) return false;
                if (c.GetTeammatesAfter(opponent).Count(t => t.Job is AIJob_WaitForOpponent) >= MAX_CHARACTERS) return false;
            }

            // Someone has to go after them first, if that's possible
            if (c.Character.IsInOpponentTerritory || !position.IsPassable(c.Character)) return true;
            if (!opponent.IsVisibleByOpponent) return c.Player.OpponentPositionsToCheckForDefense[opponent] == null;
            return c.GetTeammatesAfter(opponent).Count(t => t.Job is AIJob_ChaseToTagOpponent) >= (hasFlag ? MIN_CHASERS_FLAG : MIN_CHASERS);
        }

        private float GetDistance(AICharacter c, CtfCharacter opponent) => Vector2Int.Distance(c.Character.WorldCoordinates, c.Player.GetPositionToDefend(opponent).WorldCoordinates);

        /// <summary>
        /// Returns the first node on the guessed way of an opponent where we are earlier than them, or null if there is none.
        /// </summary>
        private BlockmapNode GetSpot(AICharacter c, CtfCharacter opponent, PathSearch search)
        {
            NavigationPath path = c.Player.GuessPath(opponent, c.Player.GetPositionToDefend(opponent), c.ExpectsRetreat);
            if (path == null) return null;

            List<BlockmapNode> takenSpots = c.GetTeammatesAfter(opponent).Where(t => t.Job is AIJob_WaitForOpponent).Select(t => t.Job.TargetNode).ToList();

            float opponentCost = 0f;
            foreach (Transition transition in path.Transitions)
            {
                opponentCost += transition.GetMovementCost(opponent, path.KnownBy);
                BlockmapNode node = transition.To;

                if (!search.HasPathTo(node) || search.GetCost(node) + MIN_LEAD > opponentCost) continue;
                if (!opponent.CanBeTaggedOn(node) || !c.Character.CanStopOn(node)) continue;
                if (takenSpots.Any(s => Vector2Int.Distance(s.WorldCoordinates, node.WorldCoordinates) < MIN_DISTANCE_BETWEEN_SPOTS)) continue;
                return node;
            }

            return null;
        }
    }
}
