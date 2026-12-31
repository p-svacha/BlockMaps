using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Run past nearby opponents to a spot in their territory where none of them can get us next turn, instead of waiting or fleeing.
    /// <br/>Courage only decides how often characters dare to do this, not how safe the spot has to be.
    /// </summary>
    public class AIRule_MakeARun : AIRule
    {
        private const int MAX_ATTEMPTS = 20;
        private const int MAX_SPOTS = 3; // Few, so that the chosen spot is not always the best one

        public override string Label => "Make a run";
        public override AICharacterRole? Role => AICharacterRole.Attacker;

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we don't dare to this turn";
            if (!c.WantsToMakeARun) return null;

            CtfCharacter flagCarrier = c.FlagCarrierToHunt;
            reason = "we rather go after the opponent with our flag";
            if (flagCarrier != null && c.Player.GetPositionToDefend(flagCarrier) != null) return null;

            reason = "it's too late this turn";
            if (c.Character.ActionPoints < c.Character.MaxActionPoints) return null;

            List<CtfCharacter> threats = c.GetThreats();
            reason = "no opponent is close";
            if (threats.Count == 0) return null;

            // Find some random spots that no opponent we see can reach next turn
            List<BlockmapNode> candidates = c.Character.PossibleMoves.Values.Where(m => m.CanPerformNow() && c.Opponent.Territory.ContainsNode(m.Target)).Select(m => m.Target).ToList();
            List<BlockmapNode> spots = candidates.GetShuffledList().Take(MAX_ATTEMPTS).Where(n => c.GetThreats(n, AICharacter.OPPONENT_TURN_DISTANCE).Count == 0).Take(MAX_SPOTS).ToList();
            reason = "there is no safe spot in opponent territory that we can reach this turn";
            if (spots.Count == 0) return null;

            // Go closer to the flag if we know where it is
            BlockmapNode flagNode = c.OpponentFlagNode;
            BlockmapNode target = flagNode != null ? spots.OrderBy(n => Vector2Int.Distance(n.WorldCoordinates, flagNode.WorldCoordinates)).First() : c.GetNodeFurthestFromOthers(spots);

            NavigationPath path = c.GetPath(target);
            reason = path == null ? $"there is no path to {target}" : $"we can get away from {string.Join(", ", threats.Select(t => t.LabelCap))}";
            return path == null ? null : new AIJob_MakeARun(c, path);
        }
    }
}
