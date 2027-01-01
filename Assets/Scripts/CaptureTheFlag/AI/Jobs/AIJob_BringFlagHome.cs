using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to carry the opponent flag to the own territory. The way gets chosen anew every turn, because opponents move too.
    /// <br/>If it takes more than this turn, what matters is where to end it: close to home, but where no opponent can easily get to.
    /// </summary>
    public class AIJob_BringFlagHome : AIJob_MoveToNode
    {
        private const int NUM_CANDIDATES_FORWARD = 10; // Few, so that the chosen node is not always the best one
        private const int NUM_CANDIDATES_ANYWHERE = 10;
        private const int NUM_FORWARD_NODES = 40;
        private const float DANGER_DISTANCE = 15; // Path cost for opponents
        private const float DANGER_COST = 25; // Path cost that a detour is worth to not get tagged in the next turn
        private const float DANGER_COST_PER_DISTANCE = 1.5f; // The closer the opponent, the worse

        private const float MAX_DANGER_FACTOR = 1.5f; // Without any courage
        private const float MIN_DANGER_FACTOR = 0.25f; // With full courage
        private const float COURAGE_GAIN_PER_TURN = 0.25f; // So that nobody can keep us from going home just by standing in the way

        private bool IsTurnOver;
        private BlockmapNode EndNode; // Where we want to be at the end of the turn
        private int NumVisibleOpponents; // When the end node was chosen

        public AIJob_BringFlagHome(AICharacter c, NavigationPath path) : base(c, path, "Bringing flag home") { }

        public override void OnCharacterStartsTurn()
        {
            IsTurnOver = true;
            AICharacter.GainCourage(COURAGE_GAIN_PER_TURN);
        }

        public override bool IsFinished(out string reason)
        {
            reason = "the turn is over";
            if (IsTurnOver) return true;

            reason = "we don't carry the flag anymore";
            if (!Character.IsCarryingOpponentFlag) return true;

            reason = "the path is blocked";
            return !Path.CanPass(Character);
        }

        public override CharacterAction GetNextAction()
        {
            // Directly go home if we can reach it this turn
            Action_Movement winningMove = Character.PossibleMoves.Values.Where(m => Player.Territory.ContainsNode(m.Target)).OrderBy(m => m.Cost).FirstOrDefault(m => m.CanPerformNow());
            if (winningMove != null) return winningMove;

            // Choose again if we see someone new on the way
            int numVisibleOpponents = Player.VisibleOpponentCharacters.Count;
            if (EndNode == null || numVisibleOpponents > NumVisibleOpponents) EndNode = ChooseEndNode();
            NumVisibleOpponents = numVisibleOpponents;

            if (Character.OriginNode == EndNode) return null;
            return AICharacter.GetStepTowards(EndNode);
        }

        /// <summary>
        /// Returns the node that we can reach this turn with the best mix of being close to home and away from opponents. Can also be the current one.
        /// </summary>
        private BlockmapNode ChooseEndNode()
        {
            List<BlockmapNode> reachableNodes = Character.PossibleMoves.Values.Where(m => m.CanPerformNow() && !Player.VisibleOpponentCharacters.Any(o => o.Node == m.Target)).Select(m => m.Target).ToList();

            List<BlockmapNode> candidates = new List<BlockmapNode>() { Character.OriginNode };
            candidates.AddRange(Path.Nodes.Where(n => reachableNodes.Contains(n)).Reverse().Take(1));
            candidates.AddRange(reachableNodes.OrderBy(n => Vector2Int.Distance(n.WorldCoordinates, TargetNode.WorldCoordinates)).Take(NUM_FORWARD_NODES).ToList().GetShuffledList().Take(NUM_CANDIDATES_FORWARD));
            candidates.AddRange(reachableNodes.GetShuffledList().Take(NUM_CANDIDATES_ANYWHERE));

            return candidates.Distinct().OrderBy(n => GetRemainingCost(n) + GetDanger(n)).First();
        }

        private float GetRemainingCost(BlockmapNode node)
        {
            NavigationPath path = Pathfinder.GetPath(Character, node, TargetNode);
            return path == null ? float.MaxValue : path.GetCost(Character);
        }

        private float GetDanger(BlockmapNode node)
        {
            float danger = 0f;
            foreach (CtfCharacter opponent in AICharacter.GetThreats(node, DANGER_DISTANCE))
            {
                opponent.IsInRange(node, DANGER_DISTANCE, out float distance, knownBy: Player.Actor);
                float opponentDanger = (DANGER_DISTANCE - distance) * DANGER_COST_PER_DISTANCE;
                if (distance <= AICharacter.OPPONENT_TURN_DISTANCE) opponentDanger += DANGER_COST;
                danger = Mathf.Max(danger, opponentDanger);
            }
            return danger * Mathf.Lerp(MAX_DANGER_FACTOR, MIN_DANGER_FACTOR, AICharacter.Courage);
        }
    }
}
