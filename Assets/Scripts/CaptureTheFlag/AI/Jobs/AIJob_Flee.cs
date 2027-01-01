using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to get away from opponents in their territory. Lasts at least until the end of the turn.
    /// </summary>
    public class AIJob_Flee : AICharacterJob
    {
        private List<CtfCharacter> FleeingFrom;
        private BlockmapNode FleeingTo;
        private bool IsSafe;

        public override string DevmodeDisplayText => $"Fleeing from {FleeingFrom.Count}{(FleeingTo == null ? "" : $" --> {FleeingTo}")}";

        public AIJob_Flee(AICharacter c, List<CtfCharacter> fleeingFrom) : base(c)
        {
            FleeingFrom = fleeingFrom;
        }

        public override void OnCharacterStartsTurn()
        {
            // We decide only at the start of the turn if we should stop fleeing. Never stop fleeing during a turn
            IsSafe = !Character.IsInOpponentTerritory || AICharacter.GetThreats().Count == 0;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "we are safe";
            return IsSafe || AICharacter.IsInvisible;
        }

        public override CharacterAction GetNextAction()
        {
            // Stop moving further if no longer in opponent territory
            if (!Character.IsInOpponentTerritory) return null;

            UpdateNodeToFleeTo();
            if (FleeingTo == null || FleeingTo == Character.OriginNode) return null;
            return AICharacter.GetStepTowards(FleeingTo);
        }

        private void UpdateNodeToFleeTo()
        {
            // Keep going to the same node outside of the opponent territory as long as we can reach it this turn
            if (FleeingTo != null && !Opponent.Territory.ContainsNode(FleeingTo) && Character.PossibleMoves.ContainsKey(FleeingTo)) return;

            // If there are nodes that are outside of the opponent territory, go to random one of those
            List<BlockmapNode> safeNodes = Character.PossibleMoves.Keys.Where(n => !Opponent.Territory.ContainsNode(n)).ToList();
            if (safeNodes.Count > 0)
            {
                FleeingTo = safeNodes.RandomElement();
                return;
            }

            // Else go to the node that is the furthest away from all opponents we are fleeing from. Can also be the current one
            List<CtfCharacter> threats = AICharacter.GetThreats();
            if (threats.Count > 0) FleeingFrom = threats;
            else if (FleeingTo != null) return;

            FleeingTo = Character.OriginNode;
            float highestCost = GetCostForOpponents(Character.OriginNode);
            foreach (BlockmapNode node in Character.PossibleMoves.Keys)
            {
                if (Player.VisibleOpponentCharacters.Any(c => c.Node == node)) continue; // We will never want to flee onto an opponent

                float cost = GetCostForOpponents(node);
                if (cost > highestCost)
                {
                    highestCost = cost;
                    FleeingTo = node;
                }
            }
        }

        /// <summary>
        /// Returns the cost of the fastest way any opponent we are fleeing from could get to the given node.
        /// </summary>
        private float GetCostForOpponents(BlockmapNode node) => FleeingFrom.Min(c => Pathfinder.GetPathCost(c, c.Node, node, knownBy: Player.Actor));
    }
}
